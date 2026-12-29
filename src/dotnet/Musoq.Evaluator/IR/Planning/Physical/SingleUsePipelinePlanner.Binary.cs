using System.Collections.Immutable;
using System.Linq;
using Musoq.Evaluator.IR.Bindings;
using Musoq.Evaluator.IR.Expressions;
using Musoq.Evaluator.IR.Logical.Nodes;
using Musoq.Evaluator.IR.Physical.Nodes;
using Musoq.Parser.Nodes.InterpretationSchema;
using Musoq.Plugins;
using Musoq.Runtime;

namespace Musoq.Evaluator.IR.Planning;

internal static partial class SingleUsePipelinePlanner
{
    // Eliminate both single-consumer tables together. No projected source getter,
    // arbitrary call, filter or partial child may move across the parse barrier.
    private static PhysicalProjectNode? FuseBinaryReduction(PhysicalMultiStatementNode plan, int index)
    {
        if (
            plan.Statements[index]
                is not PhysicalProjectNode
                {
                    IsDistinct: false,
                    Fields: [{ Expression: ColumnRef records } projection],
                    Input: PhysicalNestedLoopApplyNode
                    {
                        Kind: ApplyKind.Cross,
                        WithOrdinality: false,
                        ApplyPredicateMovementPlans.Count: 0,
                        Left: PhysicalSchemaScanNode scan,
                        Right: PhysicalInterpretSourceNode
                        {
                            FieldReader: { Batch: { Materialize: true } layout } reader
                        } parser
                    }
                }
            || records.Alias != parser.Alias
            || reader.SchemaName == BinaryBatchLayout.RowsMember
            || layout.Field == BinaryBatchLayout.RowsMember
            || plan.Statements[index + 1]
                is not PhysicalProjectNode
                {
                    IsDistinct: false,
                    Input: PhysicalNestedLoopApplyNode
                    {
                        Kind: ApplyKind.Cross,
                        WithOrdinality: false,
                        ApplyPredicateMovementPlans.Count: 0,
                        Left: PhysicalCteRefNode batches,
                        Right: PhysicalPropertySourceNode { UsesCardinality: false } property
                    }
                } expanded
            || scan.Alias.Equals(property.Alias, StringComparison.OrdinalIgnoreCase)
            || property.SourceAlias != batches.Alias
            || string.Join(".", property.PropertiesChain.Select(part => part.PropertyName)) != projection.OutputName
            || !expanded.Fields.All(f => f.Expression is ColumnRef column && column.Alias == property.Alias)
            || plan.Statements[index + 2]
                is not PhysicalProjectNode
                {
                    Input: PhysicalSingleKeyAggregateNode
                    {
                        GroupKey: Literal,
                        Input: PhysicalCteRefNode rows
                    } aggregate
                } consumer
            || !consumer.Fields.All(field => field.Expression is AggregateRef or Literal)
            || !SingleConsumer.IsOnlyConsumer(plan, index, batches)
            || !SingleConsumer.IsOnlyConsumer(plan, index + 1, rows)
        )
            return null;

        var forward = new ForwardedColumns(expanded.Fields, rows.Alias, null, allowBinaryMembers: true);
        var demand = new BinaryReductionInputs(layout, property.Alias);
        var bindings = BindReduction(aggregate, forward, demand);
        if (bindings is null)
            return null;
        var batch = layout with { Expansion = property, Required = demand.Fields.ToImmutable() };
        var source = new PhysicalInterpretSourceNode(
            parser.SchemaName,
            parser.Kind,
            parser.Arguments,
            property.Alias,
            property.ResultType,
            ApplyKind.Cross,
            property.OutputSchema
        )
        {
            FieldReader = reader with { Batch = batch },
            ReuseScalarReader = true,
        };
        var apply = new PhysicalNestedLoopApplyNode(ApplyKind.Cross, scan, source);
        var grouped = new PhysicalSingleKeyAggregateNode(
            aggregate.GroupKey,
            aggregate.GroupKeyName,
            aggregate.GroupKeyType,
            bindings,
            apply
        )
        {
            InitializeConstantGroup = aggregate.InitializeConstantGroup,
        };
        return new PhysicalProjectNode(consumer.Fields, grouped) { IsDistinct = consumer.IsDistinct };
    }

    private static AggregateBinding[]? BindReduction(
        PhysicalSingleKeyAggregateNode aggregate,
        ForwardedColumns forward,
        BinaryReductionInputs demand
    )
    {
        var bindings = new AggregateBinding[aggregate.Bindings.Length];
        for (var i = 0; i < bindings.Length; i++)
        {
            var binding = aggregate.Bindings[i];
            if (
                binding.Kernel is not { Inline: true } kernel
                || kernel.DeclarationMethod.DeclaringType != typeof(LibraryBase)
                || binding.ParentDepth != 0
                || binding.FilterPredicate is not null
                || !binding.GetArguments.All(arg => arg is Literal or WildcardLiteral)
            )
                return null;

            if (
                kernel.KernelType == typeof(CountAllAggregateKernel)
                && binding.SetArguments.All(arg => arg is Literal or WildcardLiteral)
            )
            {
                bindings[i] = binding;
                continue;
            }
            if (
                kernel.KernelType != typeof(SumAggregateKernel<long>)
                || binding.SetArguments is not [Literal identifier, var input]
                || forward.Visit(input) is not MethodCall { Arguments: [var term] } call
                || call.Method.DeclaringType != typeof(LibraryBase)
                || call.Method.Name != nameof(LibraryBase.ToInt64)
                || !forward.Valid
                || demand.Resolve(term) is not { } value
            )
                return null;
            bindings[i] = binding with { SetArguments = [identifier, call with { Arguments = [value] }] };
        }
        return bindings;
    }

    private sealed class BinaryReductionInputs(BinaryBatchLayout layout, string alias)
    {
        internal ImmutableHashSet<string>.Builder Fields { get; } =
            ImmutableHashSet.CreateBuilder<string>(StringComparer.OrdinalIgnoreCase);

        // These are stored values, integral comparisons and lossless widening
        // conversions. No plugin dispatch, indexer or nullable parent is allowed.
        internal IrExpression? Resolve(IrExpression expression)
        {
            switch (expression)
            {
                case Literal { Value: byte or sbyte or short or ushort or int }:
                    return expression;
                case ColumnRef column when column.Alias == alias:
                    var names = column.ColumnName.Split('.');
                    var field = Find(names[0]);
                    if (names.Length == 2)
                        field = field?.Nested?.Fields.FirstOrDefault(member =>
                            member.Name.Equals(names[1], StringComparison.OrdinalIgnoreCase)
                        );
                    if (names.Length > 2 || field is null || !IsInteger(field.Type.ClrType))
                        return null;
                    Fields.Add(names[0]);
                    return column;
                case MethodCall { Arguments: [ColumnRef bytes] } length
                    when length.Method.DeclaringType == typeof(LibraryBase)
                        && length.BufferSemantics?.Kind == ByteBufferCallableKind.Length
                        && bytes.Alias == alias
                        && Find(bytes.ColumnName)?.Type is ByteArrayTypeNode:
                    var size = layout.Fields.FirstOrDefault(f =>
                        f.Offset == layout.LengthOffset && f.Type is PrimitiveTypeNode
                    );
                    if (size is null)
                        return null;
                    Fields.Add(size.Name);
                    return new ColumnRef(alias, size.Name, typeof(byte));
                case CaseWhen { ElseExpression: { } other } choice
                    when IsInteger(choice.ReturnType)
                        && Resolve(other) == other
                        && choice.Branches.All(branch =>
                            branch.Condition
                                is BinaryOp { Kind: BinaryOpKind.Equal or BinaryOpKind.NotEqual } comparison
                            && Resolve(comparison.Left) == comparison.Left
                            && Resolve(comparison.Right) == comparison.Right
                            && Resolve(branch.Result) == branch.Result
                        ):
                    return choice;
                default:
                    return null;
            }
        }

        private BinaryBatchField? Find(string name) =>
            layout.Fields.FirstOrDefault(field => field.Name.Equals(name, StringComparison.OrdinalIgnoreCase));

        private static bool IsInteger(Type type) =>
            type == typeof(byte)
            || type == typeof(sbyte)
            || type == typeof(short)
            || type == typeof(ushort)
            || type == typeof(int);
    }
}
