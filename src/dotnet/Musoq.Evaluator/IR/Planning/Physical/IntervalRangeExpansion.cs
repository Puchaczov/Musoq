using Musoq.Evaluator.Helpers;
using Musoq.Evaluator.IR.Expressions;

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
                && call.Method.Name == nameof(IntervalOperations.Overlaps),
            BinaryOp pair => HasOverlapTerm(pair.Left) || HasOverlapTerm(pair.Right),
            UnaryOp unary => HasOverlapTerm(unary.Operand),
            _ => false,
        };

    private static IrExpression? IntervalBounds(IrExpression term)
    {
        if (term is BinaryOp { Kind: BinaryOpKind.Equal, Left: MethodCall positive, Right: Literal { Value: true } })
            term = positive;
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
}
