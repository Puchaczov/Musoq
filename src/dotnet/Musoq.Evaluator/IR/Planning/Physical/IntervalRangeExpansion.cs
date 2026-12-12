using Musoq.Evaluator.Helpers;
using Musoq.Evaluator.IR.Expressions;

namespace Musoq.Evaluator.IR.Planning;

internal static partial class PhysicalStrategyRules
{
    // Index keys are necessary conditions only. Keep the original call to
    // preserve empty, reversed and nullable endpoint semantics.
    private static IrExpression? ExpandInterval(IrExpression predicate)
    {
        var partition = predicate is BinaryOp { Kind: BinaryOpKind.And } and ? and : null;
        var term = partition is { Kind: BinaryOpKind.And, Left: BinaryOp { Kind: BinaryOpKind.Equal } }
            ? partition.Right
            : predicate;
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
        return partition == null ? comparison : partition with { Right = comparison };
    }
}
