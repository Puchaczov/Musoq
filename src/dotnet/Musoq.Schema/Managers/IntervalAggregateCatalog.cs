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
        return functions.ToArray();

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
