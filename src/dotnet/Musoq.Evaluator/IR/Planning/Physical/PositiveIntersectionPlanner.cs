using Musoq.Evaluator.Helpers;
using Musoq.Evaluator.IR.Expressions;
using Musoq.Schema;

namespace Musoq.Evaluator.IR.Planning;

// Integral duration cannot overflow its widened result. Decimal, floating
// and TimeSpan differences can throw even when both intervals are valid.
internal static class PositiveIntersectionPlanner
{
    internal static IrExpression? Plan(BinaryOp predicate)
    {
        if (
            predicate is not { Kind: BinaryOpKind.GreaterThan, Left: MethodCall length, Right: Literal zero }
            || zero.Value is not (0 or 0L or 0m)
            || !Intrinsic(length, nameof(IntervalOperations.Duration))
            || length.Arguments is not [MethodCall intersection]
            || !Intrinsic(intersection, nameof(IntervalOperations.Intersection))
            || intersection.Arguments is not [MethodCall first, MethodCall second]
            || !Intrinsic(first, nameof(IntervalOperations.Create))
            || !Intrinsic(second, nameof(IntervalOperations.Create))
            || first.Arguments is not [var a, var b]
            || second.Arguments is not [var c, var d]
            || !Safe(a)
            || !Safe(b)
            || !Safe(c)
            || !Safe(d)
            || a.ReturnType != b.ReturnType
            || a.ReturnType != c.ReturnType
            || a.ReturnType != d.ReturnType
        )
            return null;
        if (a.ReturnType == typeof(int))
            return Direct<int>();
        if (a.ReturnType == typeof(long))
            return Direct<long>();
        return null;

        IrExpression Direct<T>()
            where T : struct, IComparable<T>
        {
            Func<T, T, T, T, bool?> test = IntervalOperations.PositiveIntersection<T>;
            return new MethodCall(test.Method, [a, b, c, d], string.Empty, typeof(bool?));
        }
    }

    private static bool Safe(IrExpression expression) =>
        expression is ColumnRef { Stability: ColumnStability.Stable } or Literal { Value: not null };

    private static bool Intrinsic(MethodCall call, string name) =>
        call.Method.DeclaringType == typeof(IntervalOperations) && call.Method.Name == name;
}
