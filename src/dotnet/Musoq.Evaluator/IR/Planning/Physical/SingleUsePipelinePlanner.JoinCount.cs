using System.Linq;
using Musoq.Evaluator.IR.Expressions;
using Musoq.Evaluator.IR.Logical.Nodes;
using Musoq.Evaluator.IR.Physical.Nodes;
using Musoq.Schema;

namespace Musoq.Evaluator.IR.Planning;

internal static partial class SingleUsePipelinePlanner
{
    // Elide the joined table only when every stored field is a stable key and
    // the table has no consumer other than the built-in row counter.
    private static PhysicalProjectNode? FuseJoinCount(
        PhysicalMultiStatementNode plan,
        int index,
        PhysicalProjectNode producer,
        PhysicalProjectNode consumer
    )
    {
        if (
            producer.Input
                is not PhysicalHashJoinNode
                {
                    Left: PhysicalSchemaScanNode left,
                    Right: PhysicalSchemaScanNode right,
                    BuildKeys: [ColumnRef { Stability: ColumnStability.Stable } build],
                    ProbeKeys: [ColumnRef { Stability: ColumnStability.Stable } probe],
                    Residual: null,
                    GroupMaximum: null,
                    Kind: JoinKind.Inner or JoinKind.LeftOuter
                } join
            || build.ReturnType != probe.ReturnType
            || build.ColumnName.Contains('.')
            || probe.ColumnName.Contains('.')
            || !IsIntegralKey(build.ReturnType)
            || !producer.Fields.All(field =>
                field.Expression is ColumnRef { Stability: ColumnStability.Stable } key
                && (SameKey(key, build) || SameKey(key, probe))
            )
            || consumer.Input
                is not PhysicalSingleKeyAggregateNode { GroupKey: Literal, Bindings: [var binding] } aggregate
            || !IsUnfilteredRowCount(binding)
            || consumer.Fields is not [{ Expression: AggregateRef }]
        )
            return null;

        var filter = aggregate.Input as PhysicalFilterNode;
        if (
            (filter?.Input ?? aggregate.Input) is not PhysicalCteRefNode rows
            || !SingleConsumer.IsOnlyConsumer(plan, index, rows)
        )
            return null;

        var kind = join.Kind;
        if (kind == JoinKind.LeftOuter)
        {
            // An equality match cannot have a null build key. Testing a different
            // nullable field could also accept matched rows, so keep that barrier.
            var rewrite = new ForwardedColumns(producer.Fields, rows.Alias, null);
            if (
                build.Alias != right.Alias
                || probe.Alias != left.Alias
                || filter?.Predicate is not IsNullCheck { IsNegated: false, Expression: ColumnRef field }
                || rewrite.Visit(field) is not ColumnRef key
                || !rewrite.Valid
                || !SameKey(key, build)
            )
                return null;
            kind = JoinKind.LeftAntiSemi;
        }
        else if (filter != null)
            return null;

        var source = new PhysicalHashJoinNode(kind, join.BuildKeys, join.ProbeKeys, null, Local(left), Local(right))
        {
            CountOnly = true,
        };
        var grouped = new PhysicalSingleKeyAggregateNode(
            aggregate.GroupKey,
            aggregate.GroupKeyName,
            aggregate.GroupKeyType,
            aggregate.Bindings,
            source
        )
        {
            InitializeConstantGroup = aggregate.InitializeConstantGroup,
        };
        return new PhysicalProjectNode(consumer.Fields, grouped) { IsDistinct = consumer.IsDistinct };

        static bool SameKey(ColumnRef a, ColumnRef b) => a.Alias == b.Alias && a.ColumnName == b.ColumnName;

        static PhysicalSchemaScanNode Local(PhysicalSchemaScanNode scan)
        {
            if (
                scan.SourceTransferStrategy
                    is not { Mode: SourceTransferMode.QueryScopedRows, Shape: { } shape } transfer
                || SourceRowPayload.Estimate(shape, default) > SourceRowPayload.StructCarrierLimit
            )
                return scan;

            return scan with
            {
                SourceTransferStrategy = transfer with
                {
                    Lifetime = SourceQueryRowLifetime.ScanLocal,
                    Carrier = SourceQueryRowCarrier.ReadonlyStruct,
                    Reason = "The count retains only scalar keys. A scan-local readonly struct supplies each row.",
                },
            };
        }

        static bool IsIntegralKey(Type type)
        {
            var underlying = Nullable.GetUnderlyingType(type) ?? type;
            return underlying == typeof(int) || underlying == typeof(long);
        }
    }
}
