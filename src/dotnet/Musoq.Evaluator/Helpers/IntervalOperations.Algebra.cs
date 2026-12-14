using Musoq.Plugins;

namespace Musoq.Evaluator.Helpers;

public static partial class IntervalOperations
{
    public static Interval<T>? Intersection<T>(Interval<T>? first, Interval<T>? second)
        where T : struct, IComparable<T>
    {
        if (first is not { } a || second is not { } b)
            return null;
        var start = Later(a.Start, b.Start);
        return new(start, Later(start, Earlier(a.End, b.End)));
    }

    public static IntervalSet<T>? ToSet<T>(Interval<T>? value)
        where T : struct, IComparable<T> => value is { } i ? new IntervalSet<T>(i) : null;

    public static int? IntervalCount<T>(IntervalSet<T>? s)
        where T : struct, IComparable<T> => s?.Count;

    public static bool? IsEmpty<T>(IntervalSet<T>? s)
        where T : struct, IComparable<T> => s is { } set ? set.Count == 0 : null;

    public static bool? ContainsPoint<T>(IntervalSet<T>? s, T? point)
        where T : struct, IComparable<T> => point is { } p ? s?.Contains(p) : null;

    public static IntervalSet<T>? SetUnion<T>(IntervalSet<T>? left, IntervalSet<T>? right)
        where T : struct, IComparable<T> => right is { } b ? left?.Union(b) : null;

    public static IntervalSet<T>? SetDifference<T>(IntervalSet<T>? left, IntervalSet<T>? right)
        where T : struct, IComparable<T> => right is { } b ? left?.Difference(b) : null;

    public static IntervalSet<T>? SetSymmetricDifference<T>(IntervalSet<T>? left, IntervalSet<T>? right)
        where T : struct, IComparable<T> => right is { } b ? left?.SymmetricDifference(b) : null;

    public static IntervalSet<T>? SetIntersection<T>(IntervalSet<T>? left, IntervalSet<T>? right)
        where T : struct, IComparable<T> => right is { } b ? left?.Intersection(b) : null;

    public static bool? SetOverlaps<T>(IntervalSet<T>? left, IntervalSet<T>? right)
        where T : struct, IComparable<T> => right is { } b ? left?.Overlaps(b) : null;

    public static bool? SetContains<T>(IntervalSet<T>? left, IntervalSet<T>? right)
        where T : struct, IComparable<T> => right is { } b ? left?.Contains(b) : null;

    public static long? Duration(IntervalSet<int>? value)
    {
        if (value is not { } set)
            return null;
        long total = default;
        for (int j = 0; j < set.Count; j++)
        {
            var i = set[j];
            total = checked(total + ((long)i.End - i.Start));
        }
        return total;
    }

    public static decimal? Duration(IntervalSet<long>? value)
    {
        if (value is not { } set)
            return null;
        decimal total = default;
        for (int j = 0; j < set.Count; j++)
        {
            var i = set[j];
            total = checked(total + ((decimal)i.End - i.Start));
        }
        return total;
    }

    public static decimal? Duration(IntervalSet<decimal>? value)
    {
        if (value is not { } set)
            return null;
        decimal total = default;
        for (int j = 0; j < set.Count; j++)
        {
            var i = set[j];
            total = checked(total + (i.End - i.Start));
        }
        return total;
    }

    public static double? Duration(IntervalSet<double>? value)
    {
        if (value is not { } set)
            return null;
        double total = default;
        for (int j = 0; j < set.Count; j++)
        {
            var i = set[j];
            total = checked(total + (Finite(i.End - i.Start)));
        }
        return Finite(total);
    }

    public static TimeSpan? Duration(IntervalSet<DateTime>? value)
    {
        if (value is not { } set)
            return null;
        TimeSpan total = default;
        for (int j = 0; j < set.Count; j++)
        {
            var i = set[j];
            total = checked(total + (i.End - i.Start));
        }
        return total;
    }

    public static TimeSpan? Duration(IntervalSet<DateTimeOffset>? value)
    {
        if (value is not { } set)
            return null;
        TimeSpan total = default;
        for (int j = 0; j < set.Count; j++)
        {
            var i = set[j];
            total = checked(total + (i.End - i.Start));
        }
        return total;
    }

    public static TimeSpan? Duration(IntervalSet<DateOnly>? value)
    {
        if (value is not { } set)
            return null;
        TimeSpan total = default;
        for (int j = 0; j < set.Count; j++)
        {
            var i = set[j];
            total = checked(total + (TimeSpan.FromDays(i.End.DayNumber - i.Start.DayNumber)));
        }
        return total;
    }

    public static TimeSpan? Duration(IntervalSet<TimeOnly>? value)
    {
        if (value is not { } set)
            return null;
        TimeSpan total = default;
        for (int j = 0; j < set.Count; j++)
        {
            var i = set[j];
            total = checked(total + (i.End - i.Start));
        }
        return total;
    }

    public static TimeSpan? Duration(IntervalSet<TimeSpan>? value)
    {
        if (value is not { } set)
            return null;
        TimeSpan total = default;
        for (int j = 0; j < set.Count; j++)
        {
            var i = set[j];
            total = checked(total + (i.End - i.Start));
        }
        return total;
    }
}
