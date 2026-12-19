using System.Linq;
using Musoq.Evaluator.Helpers;
using Musoq.Evaluator.IR.Bindings;
using Musoq.Evaluator.IR.Expressions;
using Musoq.Evaluator.IR.Logical.Nodes;
using Musoq.Evaluator.IR.Physical;
using Musoq.Evaluator.IR.Physical.Nodes;
using Musoq.Schema;

namespace Musoq.Evaluator.IR.Planning;

// An ordered consumer already owns the barrier between input and output. Feed stable
// scalar values to that buffer directly without retaining a second list of joined rows.
internal static class OrderedJoinProjection
{
    internal static PhysicalNode Plan(PhysicalNode root)
    {
        if (
            root
                is not PhysicalMultiStatementNode
                {
                    Statements: [
                        PhysicalProjectNode { IsDistinct: false, Input: { } join } producer,
                        PhysicalSortNode { Input: PhysicalProjectNode { IsDistinct: false } final } sort,
                    ],
                    IntermediateProducers.Length: 1
                } statements
            || !CanForward(join)
            || (final.Input is PhysicalFilterNode filter ? filter.Input : final.Input)
                is not PhysicalCteRefNode reference
            || !SingleConsumer.IsOnlyConsumer(statements, 0, reference)
            || producer.Fields.Any(field => field.Expression is not ColumnRef { Stability: ColumnStability.Stable })
        )
            return root;

        var fields = new ProjectedField[final.Fields.Length];
        var intervals = join is PhysicalSortMergeJoinNode { ValidateIntervals: true };
        var interpretation = (join as PhysicalNestedLoopApplyNode)?.Right as PhysicalInterpretSourceNode;
        var used = new bool[producer.Fields.Length];
        for (var index = 0; index < fields.Length; index++)
        {
            var field = final.Fields[index];
            if (
                intervals
                && field.Expression is MethodCall call
                && call.Method.DeclaringType == typeof(IntervalOperations)
            )
            {
                var args = new IrExpression[call.Arguments.Count];
                for (int arg = 0; arg < args.Length; arg++)
                {
                    if (call.Arguments[arg] is not ColumnRef input || Resolve(input) is not { } position)
                        return root;
                    args[arg] = producer.Fields[position].Expression;
                }
                fields[index] = field with { Expression = call with { Arguments = args } };
                continue;
            }
            if (field.Expression is ColumnRef target && Resolve(target) is { } source)
            {
                if (used[source])
                    return root;
                used[source] = true;
                fields[index] = field with { Expression = producer.Fields[source].Expression };
                continue;
            }

            // The interpreter owns the nested capture or partial-result type. Preserve
            // its bound path rather than reading a member from an arbitrary provider object.
            if (
                interpretation != null
                && field.Expression is ColumnRef { Stability: ColumnStability.Stable } nested
                && nested.Alias == interpretation.Alias
                && producer.Fields.Any(candidate =>
                    candidate.Expression is ColumnRef { GeneratedTypeName: not null } parent
                    && parent.Alias == nested.Alias
                    && nested.ColumnName.StartsWith(parent.ColumnName + ".", StringComparison.Ordinal)
                )
            )
            {
                fields[index] = field;
                continue;
            }
            return root;
        }

        var keys = new OrderField[sort.Keys.Length];
        for (var index = 0; index < keys.Length; index++)
        {
            var key = sort.Keys[index];
            if (key.Expression is not ColumnRef column || Resolve(column) is not { } source || !used[source])
                return root;
            keys[index] = key with { Expression = producer.Fields[source].Expression };
        }
        PhysicalNode consumerInput = join;
        if (final.Input is PhysicalFilterNode selection)
        {
            // Moving a fallible expression can reorder conversion or parsing failures.
            // Only admit a direct comparison whose operands are total and stable.
            if (
                join is not PhysicalNestedLoopApplyNode { Kind: ApplyKind.Cross }
                || selection.Predicate
                    is not BinaryOp
                    {
                        Kind: BinaryOpKind.Equal or BinaryOpKind.NotEqual,
                        Left: ColumnRef column,
                        Right: Literal literal
                    } predicate
                || column.Stability != ColumnStability.Stable
                || column.ReturnType != literal.ReturnType
                || !(column.ReturnType == typeof(string) || column.ReturnType.IsPrimitive)
                || Resolve(column) is not { } position
            )
                return root;
            consumerInput = new PhysicalFilterNode(
                predicate with
                {
                    Left = producer.Fields[position].Expression,
                },
                join
            );
        }
        return new PhysicalSortNode(keys, new PhysicalProjectNode(fields, consumerInput));

        int? Resolve(ColumnRef column)
        {
            var name =
                column.Alias == reference.Alias || string.IsNullOrEmpty(column.Alias)
                    ? column.ColumnName
                    : $"{column.Alias}.{column.ColumnName}";
            int? found = null;
            for (var i = 0; i < producer.Fields.Length; i++)
            {
                var field = producer.Fields[i];
                if (field.OutputName != name)
                    continue;
                if (
                    found.HasValue
                    || (
                        field.Expression.ReturnType != column.ReturnType
                        && !(
                            AllowsNullExtension(join)
                            && Nullable.GetUnderlyingType(column.ReturnType) == field.Expression.ReturnType
                        )
                    )
                )
                    return null;
                found = i;
            }
            return found;
        }
    }

    private static bool AllowsNullExtension(PhysicalNode input) =>
        input
            is PhysicalHashJoinNode { Kind: JoinKind.LeftOuter or JoinKind.RightOuter or JoinKind.FullOuter }
                or PhysicalNestedLoopApplyNode { Kind: ApplyKind.Outer };

    private static bool CanForward(PhysicalNode input) =>
        input
            is PhysicalHashJoinNode
                {
                    Kind: JoinKind.Inner
                        or JoinKind.LeftOuter
                        or JoinKind.RightOuter
                        or JoinKind.FullOuter
                        or JoinKind.LeftSemi
                        or JoinKind.LeftAntiSemi,
                    Left: PhysicalSchemaScanNode,
                    Right: PhysicalSchemaScanNode or PhysicalCteRefNode,
                    GroupMaximum: null
                }
                or PhysicalSortMergeJoinNode
                {
                    Kind: JoinKind.Inner,
                    Left: PhysicalSchemaScanNode,
                    Right: PhysicalSchemaScanNode,
                    SecondaryRange: not null
                }
                or PhysicalNestedLoopApplyNode
                {
                    Left: PhysicalSchemaScanNode,
                    Right: PhysicalPropertySourceNode { UsesCardinality: false } or PhysicalInterpretSourceNode
                };
}
