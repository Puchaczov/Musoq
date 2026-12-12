using System.Linq;
using Musoq.Evaluator.Helpers;
using Musoq.Evaluator.IR.Expressions;
using Musoq.Evaluator.IR.Physical.Nodes;
using Musoq.Schema;

namespace Musoq.Evaluator.IR.Execution;

internal static class MatchedIntervalProjection
{
    internal static ExecutionBlock ReuseBounds(
        PhysicalSortMergeJoinNode join,
        PhysicalProjectNode project,
        ExecutionAppendRow append,
        ExecutionBlock body,
        LoweringScope scope
    )
    {
        if (body.Nodes is not [ExecutionIf guard] || project.Fields.Length != append.Values.Count)
            return body;
        var residual = join.Residual is BinaryOp { Kind: BinaryOpKind.Equal, Right: Literal { Value: true } } test
            ? test.Left
            : join.Residual;
        if (
            residual is not MethodCall predicate
            || predicate.Method.DeclaringType != typeof(IntervalOperations)
            || predicate.Method.Name != nameof(IntervalOperations.Overlaps)
            || predicate.Arguments.Any(x => x is not ColumnRef { Stability: ColumnStability.Stable })
        )
            return body;

        int start = -1,
            end = -1,
            duration = -1;
        for (var i = 0; i < project.Fields.Length; i++)
        {
            if (project.Fields[i].Expression is ColumnRef { Stability: ColumnStability.Stable })
                continue;
            if (
                project.Fields[i].Expression is not MethodCall call
                || call.Method.DeclaringType != typeof(IntervalOperations)
                || !call.Arguments.SequenceEqual(predicate.Arguments)
            )
                return body;
            switch (call.Method.Name)
            {
                case nameof(IntervalOperations.OverlapStart):
                    start = i;
                    break;
                case nameof(IntervalOperations.OverlapEnd):
                    end = i;
                    break;
                case nameof(IntervalOperations.OverlapDuration32):
                case nameof(IntervalOperations.OverlapDuration):
                    duration = i;
                    break;
                default:
                    return body;
            }
        }
        if (start < 0 || end < 0 || duration < 0 || append.Values[start].Value is not ExecutionMethodCall operation)
            return body;
        var type = project.Fields[start].Expression.ReturnType;
        if (type == typeof(int?))
            return Share<int, long>(IntervalOperations.MatchedDuration);
        if (type == typeof(long?) && project.Fields[duration].Expression.ReturnType == typeof(long?))
            return Share<long, long>(IntervalOperations.MatchedDuration32);
        if (type == typeof(long?))
            return Share<long, decimal>(IntervalOperations.MatchedDuration);
        if (type == typeof(decimal?))
            return Share<decimal, decimal>(IntervalOperations.MatchedDuration);
        if (type == typeof(DateTime?))
            return Share<DateTime, TimeSpan>(IntervalOperations.MatchedDuration);
        if (type == typeof(DateTimeOffset?))
            return Share<DateTimeOffset, TimeSpan>(IntervalOperations.MatchedDuration);
        if (type == typeof(TimeSpan?))
            return Share<TimeSpan, TimeSpan>(IntervalOperations.MatchedDuration);
        return body;

        ExecutionBlock Share<T, D>(Func<T?, T?, D?> length)
            where T : struct, IComparable<T>
            where D : struct
        {
            var args = operation.Arguments;
            var lo = new ExecutionVariable(append.Table.Name + "IntervalStart", typeof(T?));
            var hi = new ExecutionVariable(append.Table.Name + "IntervalEnd", typeof(T?));
            var values = append.Values.ToArray();
            values[start] = values[start] with { Value = new ExecutionVariableRead(lo) };
            values[end] = values[end] with { Value = new ExecutionVariableRead(hi) };
            values[duration] = values[duration] with
            {
                Value = new ExecutionMethodCall(
                    length.Method,
                    [values[start].Value, values[end].Value],
                    null,
                    typeof(D?),
                    null
                ),
            };
            Func<T?, T?, T?> later = IntervalOperations.MatchedStart<T>;
            Func<T?, T?, T?> earlier = IntervalOperations.MatchedEnd<T>;
            var result = new ExecutionBlock([
                new ExecutionLet(lo, new ExecutionMethodCall(later.Method, [args[0], args[2]], null, typeof(T?), null)),
                new ExecutionLet(
                    hi,
                    new ExecutionMethodCall(earlier.Method, [args[1], args[3]], null, typeof(T?), null)
                ),
                PhysicalLoweringImplementation.CreateOutputAppend(append with { Values = values }, scope),
            ]);
            return new ExecutionBlock([guard with { Body = result }]);
        }
    }
}
