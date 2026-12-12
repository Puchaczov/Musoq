using System.Collections.Generic;
using System.Reflection;
using Musoq.Evaluator.Helpers;

namespace Musoq.Evaluator.IR.Execution;

public static partial class ExecutionExpressionConverter
{
    // Match the exact bound engine callable. Provider overloads keep their own signatures.
    private static readonly Dictionary<MethodInfo, MethodInfo> IntervalCallLocations = CreateIntervalLocations();

    private static Dictionary<MethodInfo, MethodInfo> CreateIntervalLocations()
    {
        Dictionary<MethodInfo, MethodInfo> result = [];
        Register<int, long>(IntervalOperations.OverlapDuration, IntervalOperations.OverlapDuration);
        Register<long, decimal>(IntervalOperations.OverlapDuration, IntervalOperations.OverlapDuration);
        Register<decimal, decimal>(IntervalOperations.OverlapDuration, IntervalOperations.OverlapDuration);
        Register<DateTime, TimeSpan>(IntervalOperations.OverlapDuration, IntervalOperations.OverlapDuration);
        Register<DateTimeOffset, TimeSpan>(IntervalOperations.OverlapDuration, IntervalOperations.OverlapDuration);
        Register<TimeSpan, TimeSpan>(IntervalOperations.OverlapDuration, IntervalOperations.OverlapDuration);
        Pair<long, long>(IntervalOperations.OverlapDuration32, IntervalOperations.OverlapDuration32);
        return result;

        void Register<T, D>(Func<T?, T?, T?, T?, D?> duration, Func<T?, T?, T?, T?, long, D?> located)
            where T : struct, IComparable<T>
            where D : struct
        {
            Pair<T, D>(duration, located);
            Pair<T, bool>(IntervalOperations.Overlaps, IntervalOperations.Overlaps);
            Pair<T, T>(IntervalOperations.OverlapStart, IntervalOperations.OverlapStart);
            Pair<T, T>(IntervalOperations.OverlapEnd, IntervalOperations.OverlapEnd);
        }
        void Pair<T, D>(Func<T?, T?, T?, T?, D?> operation, Func<T?, T?, T?, T?, long, D?> located)
            where T : struct
            where D : struct => result.Add(operation.Method, located.Method);
    }
}
