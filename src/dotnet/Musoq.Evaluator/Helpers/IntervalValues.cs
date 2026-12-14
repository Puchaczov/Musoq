using Musoq.Plugins;

namespace Musoq.Evaluator.Helpers;

internal static class IntervalValues
{
    internal static Type? SegmentType(Type type)
    {
        var domain = SetDomain(type);
        if (domain == null)
            return null;
        if (domain == typeof(int))
            return typeof(Interval<int>);
        if (domain == typeof(long))
            return typeof(Interval<long>);
        if (domain == typeof(decimal))
            return typeof(Interval<decimal>);
        if (domain == typeof(double))
            return typeof(Interval<double>);
        if (domain == typeof(DateTime))
            return typeof(Interval<DateTime>);
        if (domain == typeof(DateTimeOffset))
            return typeof(Interval<DateTimeOffset>);
        if (domain == typeof(DateOnly))
            return typeof(Interval<DateOnly>);
        if (domain == typeof(TimeOnly))
            return typeof(Interval<TimeOnly>);
        if (domain == typeof(TimeSpan))
            return typeof(Interval<TimeSpan>);
        return null;
    }

    internal static Type? SetDomain(Type? type)
    {
        if (type == null)
            return null;
        type = Nullable.GetUnderlyingType(type) ?? type;
        if (type == typeof(IntervalSet<int>))
            return typeof(int);
        if (type == typeof(IntervalSet<long>))
            return typeof(long);
        if (type == typeof(IntervalSet<decimal>))
            return typeof(decimal);
        if (type == typeof(IntervalSet<double>))
            return typeof(double);
        if (type == typeof(IntervalSet<DateTime>))
            return typeof(DateTime);
        if (type == typeof(IntervalSet<DateTimeOffset>))
            return typeof(DateTimeOffset);
        if (type == typeof(IntervalSet<DateOnly>))
            return typeof(DateOnly);
        if (type == typeof(IntervalSet<TimeOnly>))
            return typeof(TimeOnly);
        if (type == typeof(IntervalSet<TimeSpan>))
            return typeof(TimeSpan);
        return null;
    }

    internal static Type? Domain(Type? type)
    {
        if (type == null)
            return null;
        type = Nullable.GetUnderlyingType(type) ?? type;
        if (type == typeof(Interval<int>))
            return typeof(int);
        if (type == typeof(Interval<long>))
            return typeof(long);
        if (type == typeof(Interval<decimal>))
            return typeof(decimal);
        if (type == typeof(Interval<double>))
            return typeof(double);
        if (type == typeof(Interval<DateTime>))
            return typeof(DateTime);
        if (type == typeof(Interval<DateTimeOffset>))
            return typeof(DateTimeOffset);
        if (type == typeof(Interval<DateOnly>))
            return typeof(DateOnly);
        if (type == typeof(Interval<TimeOnly>))
            return typeof(TimeOnly);
        if (type == typeof(Interval<TimeSpan>))
            return typeof(TimeSpan);
        return SetDomain(type);
    }
}
