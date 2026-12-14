using Musoq.Plugins;

namespace Musoq.Schema.Managers;

internal static class IntervalAggregateCatalog
{
    internal static readonly SqlFunctionDescriptor[] Functions = Build();

    private static SqlFunctionDescriptor[] Build()
    {
        var functions = new System.Collections.Generic.List<SqlFunctionDescriptor>();
        Register<int, long>(
            IntervalAggregateDeclarations.IntervalUnion,
            IntervalAggregateDeclarations.CoveredDuration,
            IntervalAggregateDeclarations.PeakConcurrency
        );
        Register<long, decimal>(
            IntervalAggregateDeclarations.IntervalUnion,
            IntervalAggregateDeclarations.CoveredDuration,
            IntervalAggregateDeclarations.PeakConcurrency
        );
        Register<decimal, decimal>(
            IntervalAggregateDeclarations.IntervalUnion,
            IntervalAggregateDeclarations.CoveredDuration,
            IntervalAggregateDeclarations.PeakConcurrency
        );
        Register<double, double>(
            IntervalAggregateDeclarations.IntervalUnion,
            IntervalAggregateDeclarations.CoveredDuration,
            IntervalAggregateDeclarations.PeakConcurrency
        );
        Register<DateTime, TimeSpan>(
            IntervalAggregateDeclarations.IntervalUnion,
            IntervalAggregateDeclarations.CoveredDuration,
            IntervalAggregateDeclarations.PeakConcurrency
        );
        Register<DateTimeOffset, TimeSpan>(
            IntervalAggregateDeclarations.IntervalUnion,
            IntervalAggregateDeclarations.CoveredDuration,
            IntervalAggregateDeclarations.PeakConcurrency
        );
        Register<DateOnly, TimeSpan>(
            IntervalAggregateDeclarations.IntervalUnion,
            IntervalAggregateDeclarations.CoveredDuration,
            IntervalAggregateDeclarations.PeakConcurrency
        );
        Register<TimeOnly, TimeSpan>(
            IntervalAggregateDeclarations.IntervalUnion,
            IntervalAggregateDeclarations.CoveredDuration,
            IntervalAggregateDeclarations.PeakConcurrency
        );
        Register<TimeSpan, TimeSpan>(
            IntervalAggregateDeclarations.IntervalUnion,
            IntervalAggregateDeclarations.CoveredDuration,
            IntervalAggregateDeclarations.PeakConcurrency
        );
        RegisterSet<int, long>(
            IntervalSetAggregateDeclarations.IntervalUnion,
            IntervalSetAggregateDeclarations.CoveredDuration,
            IntervalSetAggregateDeclarations.PeakConcurrency
        );
        RegisterSet<long, decimal>(
            IntervalSetAggregateDeclarations.IntervalUnion,
            IntervalSetAggregateDeclarations.CoveredDuration,
            IntervalSetAggregateDeclarations.PeakConcurrency
        );
        RegisterSet<decimal, decimal>(
            IntervalSetAggregateDeclarations.IntervalUnion,
            IntervalSetAggregateDeclarations.CoveredDuration,
            IntervalSetAggregateDeclarations.PeakConcurrency
        );
        RegisterSet<double, double>(
            IntervalSetAggregateDeclarations.IntervalUnion,
            IntervalSetAggregateDeclarations.CoveredDuration,
            IntervalSetAggregateDeclarations.PeakConcurrency
        );
        RegisterSet<DateTime, TimeSpan>(
            IntervalSetAggregateDeclarations.IntervalUnion,
            IntervalSetAggregateDeclarations.CoveredDuration,
            IntervalSetAggregateDeclarations.PeakConcurrency
        );
        RegisterSet<DateTimeOffset, TimeSpan>(
            IntervalSetAggregateDeclarations.IntervalUnion,
            IntervalSetAggregateDeclarations.CoveredDuration,
            IntervalSetAggregateDeclarations.PeakConcurrency
        );
        RegisterSet<DateOnly, TimeSpan>(
            IntervalSetAggregateDeclarations.IntervalUnion,
            IntervalSetAggregateDeclarations.CoveredDuration,
            IntervalSetAggregateDeclarations.PeakConcurrency
        );
        RegisterSet<TimeOnly, TimeSpan>(
            IntervalSetAggregateDeclarations.IntervalUnion,
            IntervalSetAggregateDeclarations.CoveredDuration,
            IntervalSetAggregateDeclarations.PeakConcurrency
        );
        RegisterSet<TimeSpan, TimeSpan>(
            IntervalSetAggregateDeclarations.IntervalUnion,
            IntervalSetAggregateDeclarations.CoveredDuration,
            IntervalSetAggregateDeclarations.PeakConcurrency
        );
        return functions.ToArray();

        void RegisterSet<T, D>(
            Func<IntervalSet<T>?, int, IntervalSet<T>?> union,
            Func<IntervalSet<T>?, int, D?> duration,
            Func<IntervalSet<T>?, int, long?> peak
        )
            where T : struct, IComparable<T>
            where D : struct
        {
            functions.AddRange(SqlFunctionDeclarations.Read(union.Method));
            functions.AddRange(SqlFunctionDeclarations.Read(duration.Method));
            functions.AddRange(SqlFunctionDeclarations.Read(peak.Method));
        }

        void Register<T, D>(
            Func<Interval<T>?, int, IntervalSet<T>?> union,
            Func<Interval<T>?, int, D?> duration,
            Func<Interval<T>?, int, long?> peak
        )
            where T : struct, IComparable<T>
            where D : struct
        {
            functions.AddRange(SqlFunctionDeclarations.Read(union.Method));
            functions.AddRange(SqlFunctionDeclarations.Read(duration.Method));
            functions.AddRange(SqlFunctionDeclarations.Read(peak.Method));
        }
    }
}
