using Musoq.Evaluator.Exceptions;
using Musoq.Plugins;

namespace Musoq.Evaluator.Helpers;

public static partial class IntervalOperations
{
    public static Interval<T>? Create<T>(T? start, T? end)
        where T : struct, IComparable<T>
    {
        if (start is not { } a || end is not { } b)
            return null;
        if (a.CompareTo(b) > 0)
            throw new ReversedIntervalException("first", 0, a, b);
        return new Interval<T>(a, b);
    }

    public static T? IntervalStart<T>(Interval<T>? value)
        where T : struct, IComparable<T> => value?.Start;

    public static T? IntervalEnd<T>(Interval<T>? value)
        where T : struct, IComparable<T> => value?.End;

    public static bool? IsEmpty<T>(Interval<T>? value)
        where T : struct, IComparable<T> => value?.IsEmpty;

    public static bool? ContainsPoint<T>(Interval<T>? value, T? point)
        where T : struct, IComparable<T> => point is { } p ? value?.Contains(p) : null;

    public static bool? ContainsRange<T>(Interval<T>? value, Interval<T>? other)
        where T : struct, IComparable<T> => other is { } b ? value?.Contains(b) : null;

    public static bool? Intersects<T>(Interval<T>? value, Interval<T>? other)
        where T : struct, IComparable<T> => other is { } b ? value?.Overlaps(b) : null;

    public static long? Duration(Interval<int>? value) => value is { } i ? (long)i.End - i.Start : null;

    public static decimal? Duration(Interval<long>? value) => value is { } i ? (decimal)i.End - i.Start : null;

    public static decimal? Duration(Interval<decimal>? value) => value is { } i ? i.End - i.Start : null;

    public static double? Duration(Interval<double>? value) => value is { } i ? Finite(i.End - i.Start) : null;

    public static TimeSpan? Duration(Interval<DateTime>? value) => value is { } i ? i.End - i.Start : null;

    public static TimeSpan? Duration(Interval<DateTimeOffset>? value) => value is { } i ? i.End - i.Start : null;

    public static TimeSpan? Duration(Interval<DateOnly>? value) =>
        value is { } i ? TimeSpan.FromDays(i.End.DayNumber - i.Start.DayNumber) : null;

    public static TimeSpan? Duration(Interval<TimeOnly>? value) => value is { } i ? i.End - i.Start : null;

    public static TimeSpan? Duration(Interval<TimeSpan>? value) => value is { } i ? i.End - i.Start : null;
}
