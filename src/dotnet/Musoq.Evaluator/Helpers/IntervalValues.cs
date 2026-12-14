using Musoq.Plugins;

namespace Musoq.Evaluator.Helpers;

internal static class IntervalValues
{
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
        return null;
    }
}
