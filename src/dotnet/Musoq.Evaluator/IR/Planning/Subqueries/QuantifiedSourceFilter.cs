using Musoq.Evaluator.IR.Analysis;
using Musoq.Evaluator.IR.Expressions;
using Musoq.Evaluator.IR.Logical;
using Musoq.Evaluator.IR.Logical.Nodes;
using Musoq.Schema;

namespace Musoq.Evaluator.IR.Planning.Subqueries;

internal static class QuantifiedSourceFilter
{
    internal static JoinNode? TryCreateJoin(FilterNode filter, SubqueryExpression query)
    {
        if (query.Kind is not (SubqueryResultKind.Any or SubqueryResultKind.All) || query.Bindings.Length != 0)
            return null;
        if (
            filter.Input is not SchemaScanNode { Arguments.Length: 0 } outer
            || query.Operand is not ColumnRef { Stability: ColumnStability.Stable } left
            || query.Query is not MultiStatementNode { Statements: [ProjectNode { IsDistinct: false } project] }
            || project.Input is not SchemaScanNode { Arguments.Length: 0 } inner
            || project.Fields is not [{ Expression: ColumnRef { Stability: ColumnStability.Stable } right }]
        )
            return null;
        var names = StringComparer.OrdinalIgnoreCase;
        if (
            left.ReturnType != right.ReturnType
            || !names.Equals(left.Alias, outer.Alias)
            || !names.Equals(right.Alias, inner.Alias)
            || names.Equals(outer.Alias, inner.Alias)
        )
            return null;

        var canBeNull = IrExpressionNullSemantics.CanBeNull(left) || IrExpressionNullSemantics.CanBeNull(right);
        var comparison = new BinaryOp(query.Comparison, left, right, canBeNull ? typeof(bool?) : typeof(bool))
        {
            UsesSqlNullSemantics = true,
        };
        if (query.Kind == SubqueryResultKind.Any)
            return new JoinNode(JoinKind.LeftSemi, comparison, outer, inner);

        return new JoinNode(JoinKind.LeftAntiSemi, Counterexample(comparison, canBeNull), outer, inner);
    }

    private static IrExpression Counterexample(BinaryOp comparison, bool canBeNull)
    {
        if (canBeNull)
            return new BinaryOp(BinaryOpKind.IsDistinctFrom, comparison, new Literal(true, typeof(bool)), typeof(bool));

        // Expose an indexable comparison only for exact types with a total order. NaN preserves NOT(comparison).
        if (
            Type.GetTypeCode(comparison.Left.ReturnType) is >= TypeCode.SByte and <= TypeCode.UInt64 or TypeCode.Decimal
        )
            return comparison with
            {
                Kind = comparison.Kind switch
                {
                    BinaryOpKind.Equal => BinaryOpKind.NotEqual,
                    BinaryOpKind.NotEqual => BinaryOpKind.Equal,
                    BinaryOpKind.GreaterThan => BinaryOpKind.LessOrEqual,
                    BinaryOpKind.GreaterOrEqual => BinaryOpKind.LessThan,
                    BinaryOpKind.LessThan => BinaryOpKind.GreaterOrEqual,
                    BinaryOpKind.LessOrEqual => BinaryOpKind.GreaterThan,
                    _ => throw new ArgumentOutOfRangeException(nameof(comparison)),
                },
            };
        return new UnaryOp(UnaryOpKind.Not, comparison, typeof(bool));
    }
}
