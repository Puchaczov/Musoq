using System.Linq;
using Musoq.Evaluator.IR.Bindings;
using Musoq.Evaluator.IR.Expressions;
using Musoq.Evaluator.IR.Logical.Nodes;
using Musoq.Evaluator.IR.Physical;
using Musoq.Evaluator.IR.Physical.Nodes;
using Musoq.Plugins;
using Musoq.Runtime;

namespace Musoq.Evaluator.IR.Planning;

internal static partial class SingleUsePipelinePlanner
{
    private static bool IsUnfilteredRowCount(AggregateBinding binding) =>
        binding is { Kernel: { Inline: true } kernel, ParentDepth: 0, FilterPredicate: null }
        && kernel.KernelType == typeof(CountAllAggregateKernel)
        && kernel.DeclarationMethod.DeclaringType == typeof(LibraryBase)
        && binding.SetArguments.All(static arg => arg is Literal or WildcardLiteral)
        && binding.GetArguments.All(static arg => arg is Literal or WildcardLiteral);

    // The projected rows have a single consumer. Only move total scalar checks
    // and the built-in row counter across the parse barrier. A direct field
    // of a generated child is a stored value. General path navigation, user
    // code and regex fallbacks can throw or observe the order of reads.
    private static PhysicalProjectNode? FuseScalarCount(
        PhysicalMultiStatementNode plan,
        int index,
        PhysicalProjectNode producer,
        PhysicalProjectNode consumer
    )
    {
        if (
            producer.Input
                is not PhysicalNestedLoopApplyNode
                {
                    WithOrdinality: false,
                    Right: PhysicalInterpretSourceNode parser,
                } apply
            || consumer.Input
                is not PhysicalSingleKeyAggregateNode
                {
                    GroupKey: Literal,
                    Bindings: [var binding],
                    Input: PhysicalFilterNode { Input: PhysicalCteRefNode rows } filter
                } aggregate
            || !IsUnfilteredRowCount(binding)
            || !SingleConsumer.IsOnlyConsumer(plan, index, rows)
        )
            return null;

        var rewrite = new ForwardedColumns(producer.Fields, rows.Alias, null, allowTextMembers: true);
        var predicate = rewrite.Visit(filter.Predicate);
        if (!rewrite.Valid || !IsTotalComparison(predicate))
            return null;

        if (apply.Left is PhysicalCteRefNode { IntermediateProducerId: not null } input)
        {
            // Keep the upstream parse barrier. The last reader consumes only
            // stored strings and the counter cannot retain its result.
            if (
                !parser.UsesFreshTextResult
                || parser.Kind != InterpretSourceKind.TryParse
                || parser.Arguments is not [ColumnRef argument]
                || argument.Alias != input.Alias
                || argument.ReturnType != typeof(string)
                || !producer.Fields.All(field =>
                    field.Expression is ColumnRef column
                    && column.ReturnType == typeof(string)
                    && (
                        column.Alias == input.Alias
                        || (column.Alias == parser.Alias && !column.ColumnName.Contains('.'))
                    )
                )
                || (apply.Kind != ApplyKind.Cross && !RejectsMissingRow(predicate, parser.Alias))
            )
                return null;

            apply = new PhysicalNestedLoopApplyNode(
                ApplyKind.Cross,
                input,
                parser with
                {
                    ApplyKind = ApplyKind.Cross,
                    ReuseScalarReader = true,
                }
            )
            {
                ApplyPredicateMovementPlans = apply.ApplyPredicateMovementPlans,
            };
        }
        else if (
            apply.Left is not PhysicalSchemaScanNode
            || apply.Kind != ApplyKind.Cross
            || !parser.ReuseScalarReader
            // A projected source property may be observable. Reader reuse
            // must not allow fusion to move or skip a source getter.
            || producer.Fields.Any(field => field.Expression is ColumnRef column && column.Alias != parser.Alias)
            || apply.ApplyPredicateMovementPlans.Count != 0
        )
            return null;

        var grouped = new PhysicalSingleKeyAggregateNode(
            aggregate.GroupKey,
            aggregate.GroupKeyName,
            aggregate.GroupKeyType,
            aggregate.Bindings,
            new PhysicalFilterNode(predicate, apply)
        )
        {
            InitializeConstantGroup = aggregate.InitializeConstantGroup,
        };
        return new PhysicalProjectNode(consumer.Fields, grouped) { IsDistinct = consumer.IsDistinct };
    }

    private static bool RejectsMissingRow(IrExpression expression, string alias) =>
        expression switch
        {
            IsNullCheck { IsNegated: true, Expression: ColumnRef field } => field.Alias == alias,
            BinaryOp { Kind: BinaryOpKind.And } both => RejectsMissingRow(both.Left, alias)
                || RejectsMissingRow(both.Right, alias),
            BinaryOp { Kind: BinaryOpKind.Or } either => RejectsMissingRow(either.Left, alias)
                && RejectsMissingRow(either.Right, alias),
            _ => false,
        };

    private static bool IsTotalComparison(IrExpression expression) =>
        expression switch
        {
            IsNullCheck { Expression: ColumnRef } => true,
            BinaryOp
            {
                Kind: BinaryOpKind.Equal or BinaryOpKind.NotEqual,
                Left: ColumnRef,
                Right: Literal { Value: string }
            } => true,
            BinaryOp
            {
                Kind: BinaryOpKind.Equal or BinaryOpKind.NotEqual,
                Left: Literal { Value: string },
                Right: ColumnRef
            } => true,
            BinaryOp { Kind: BinaryOpKind.And or BinaryOpKind.Or } op => IsTotalComparison(op.Left)
                && IsTotalComparison(op.Right),
            PatternMatch
            {
                Kind: PatternKind.Like,
                Expression: ColumnRef,
                Pattern: Literal { Value: string pattern }
            } => LikePatternClassifier.IsUncasedUnicode(
                pattern,
                LikePatternClassifier.Classify(pattern).Classification
            ),
            _ => false,
        };
}
