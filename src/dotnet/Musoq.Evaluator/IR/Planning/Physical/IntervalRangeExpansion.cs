using Musoq.Evaluator.Helpers;
using Musoq.Evaluator.IR.Expressions;
using Musoq.Schema;

namespace Musoq.Evaluator.IR.Planning;

internal static partial class PhysicalStrategyRules
{
    // Index keys are necessary conditions only. Keep the original call to
    // preserve empty, reversed and nullable endpoint semantics.
    private static IrExpression? ExpandInterval(IrExpression predicate)
    {
        if (predicate is not BinaryOp { Kind: BinaryOpKind.And })
            return IntervalBounds(predicate);

        IrExpression? bounds = null;
        IrExpression? partitions = null;
        if (!Visit(predicate) || bounds is null)
            return null;
        return partitions is null ? bounds : new BinaryOp(BinaryOpKind.And, partitions, bounds, typeof(bool));

        bool Visit(IrExpression term)
        {
            if (term is BinaryOp { Kind: BinaryOpKind.And } conjunction)
                return Visit(conjunction.Left) && Visit(conjunction.Right);
            if (IntervalBounds(term) is { } pair)
            {
                if (bounds is not null)
                    return false;
                bounds = pair;
                return true;
            }
            if (!SafeRangeConjunction(term) || !Musoq.Evaluator.IR.Analysis.ExpressionStabilityAnalyzer.IsStable(term))
                return false;
            // Only preceding equalities guard validation. A later key may
            // exclude a pair whose reversed interval must still be reported.
            if (bounds is null && term is BinaryOp { Kind: BinaryOpKind.Equal })
                partitions = partitions is null ? term : new BinaryOp(BinaryOpKind.And, partitions, term, typeof(bool));
            return true;
        }
    }

    private static bool HasOverlapTerm(IrExpression expression) =>
        expression switch
        {
            MethodCall call => call.Method.DeclaringType == typeof(IntervalOperations)
                && call.Method.Name is nameof(IntervalOperations.Overlaps) or nameof(IntervalOperations.Intersects),
            BinaryOp pair => HasOverlapTerm(pair.Left) || HasOverlapTerm(pair.Right),
            UnaryOp unary => HasOverlapTerm(unary.Operand),
            _ => false,
        };

    private static IrExpression? IntervalBounds(IrExpression term)
    {
        if (term is BinaryOp { Kind: BinaryOpKind.Equal, Left: MethodCall positive, Right: Literal { Value: true } })
            term = positive;
        // Only non-null stable endpoint columns have the same validation order
        // as a pair predicate. Keep the original value call as the residual.
        if (
            term is MethodCall values
            && values.Method.DeclaringType == typeof(IntervalOperations)
            && values.Method.Name == nameof(IntervalOperations.Intersects)
            && values.Arguments is [MethodCall left, MethodCall right]
            && IsColumnInterval(left)
            && IsColumnInterval(right)
        )
            return new BinaryOp(
                BinaryOpKind.And,
                new BinaryOp(BinaryOpKind.LessThan, left.Arguments[0], right.Arguments[1], typeof(bool)),
                new BinaryOp(BinaryOpKind.GreaterThan, left.Arguments[1], right.Arguments[0], typeof(bool)),
                typeof(bool)
            );
        if (
            term is not MethodCall call
            || call.Method.DeclaringType != typeof(IntervalOperations)
            || call.Method.Name != nameof(IntervalOperations.Overlaps)
            || call.Arguments is not [var a, var b, var c, var d]
        )
            return null;
        var comparison = new BinaryOp(
            BinaryOpKind.And,
            new BinaryOp(BinaryOpKind.LessThan, a, d, typeof(bool)),
            new BinaryOp(BinaryOpKind.GreaterThan, b, c, typeof(bool)),
            typeof(bool)
        );
        return comparison;
    }

    private static bool IsColumnInterval(MethodCall value) =>
        value.Method.DeclaringType == typeof(IntervalOperations)
        && value.Method.Name == nameof(IntervalOperations.Create)
        && value.Arguments
            is [ColumnRef { Stability: ColumnStability.Stable } a, ColumnRef { Stability: ColumnStability.Stable } b]
        && a.ReturnType == b.ReturnType
        && Nullable.GetUnderlyingType(a.ReturnType) == null
        && a.ReturnType != typeof(double)
        && a.ReturnType != typeof(float);
}
