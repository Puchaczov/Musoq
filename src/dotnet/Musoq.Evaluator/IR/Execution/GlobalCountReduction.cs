using Musoq.Schema;

namespace Musoq.Evaluator.IR.Execution;

/// <summary>A single global counter whose input contributes exactly one per accepted row.</summary>
internal sealed record GlobalCountReduction(
    ExecutionEnsureAggregateGroup Group,
    ExecutionAggregateSet Set,
    ExecutionExpression? Predicate
)
{
    internal static GlobalCountReduction? Match(ExecutionBlock body)
    {
        ExecutionExpression? predicate = null;
        if (body.Nodes is [ExecutionIf { CheckCancellation: false } branch] && IsSimpleComparison(branch.Condition))
        {
            predicate = branch.Condition;
            body = branch.Body;
        }
        if (
            body.Nodes
                is not [
                    ExecutionEnsureAggregateGroup
                    {
                        GroupShape:
                        {
                            Keys.Count: 0,
                            CapturedFields.Count: 0,
                            OwnerFields.Count: 0,
                            Accumulators: [var accumulator]
                        }
                    } ensure,
                    ExecutionAggregateSet
                    {
                        FilterPredicate: null,
                        Accumulator: { ParentDepth: 0, OwnerFieldName: null }
                    } set,
                ]
            || ensure.CurrentGroup != set.Group
            || accumulator != set.Accumulator
        )
            return null;

        return CountsEveryRow(set) ? new(ensure, set, predicate) : null;
    }

    private static bool IsSimpleComparison(ExecutionExpression condition) =>
        condition
            is ExecutionBinary
            {
                Kind: BinaryOpKind.Equal
                    or BinaryOpKind.NotEqual
                    or BinaryOpKind.LessThan
                    or BinaryOpKind.GreaterThan
                    or BinaryOpKind.GreaterOrEqual
                    or BinaryOpKind.LessOrEqual
            } comparison
        && (
            IsFieldAndConstant(comparison.Left, comparison.Right)
            || IsFieldAndConstant(comparison.Right, comparison.Left)
        );

    private static bool IsFieldAndConstant(ExecutionExpression field, ExecutionExpression constant) =>
        field
            is ExecutionFieldRead
            {
                Stability: ColumnStability.Stable,
                AccessStrategy: ClrPropertyAccess,
                ReturnType.StableId: "primitive:int32" or "primitive:int64",
                EnumType: null
            }
        && constant is ExecutionLiteral { Value.Kind: ExecutionConstantKind.SignedInteger }
        && field.ReturnType == constant.ReturnType;

    private static bool CountsEveryRow(ExecutionAggregateSet set) =>
        AggregateInlinePolicy.Resolve(set.Accumulator.Kernel) switch
        {
            AggregateInlineKind.CountAll => set.AccumulatorInput is null && set.Arguments.Count == 1,
            AggregateInlineKind.CountNullable or AggregateInlineKind.CountReference => set.AccumulatorInput
                is ExecutionLiteral
                {
                    Value.Kind: not (ExecutionConstantKind.Null or ExecutionConstantKind.ClrOnly)
                } literal
                && set.Arguments is [_, var value]
                && value == literal,
            _ => false,
        };
}
