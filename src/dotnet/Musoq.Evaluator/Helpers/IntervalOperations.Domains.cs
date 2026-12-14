using Musoq.Evaluator.Exceptions;

namespace Musoq.Evaluator.Helpers;

public static partial class IntervalOperations
{
    public static bool? FloatingOverlaps(double? a, double? b, double? c, double? d) => FloatingOverlaps(a, b, c, d, 0);

    public static bool? FloatingOverlaps(double? a, double? b, double? c, double? d, long location) =>
        a is null || b is null || c is null || d is null
            ? null
            : Overlaps<double>(Finite(a.Value), Finite(b.Value), Finite(c.Value), Finite(d.Value), location);

    public static double? FloatingStart(double? a, double? b, double? c, double? d) => FloatingStart(a, b, c, d, 0);

    public static double? FloatingStart(double? a, double? b, double? c, double? d, long location) =>
        FloatingOverlaps(a, b, c, d, location) == true ? Later(a!.Value, c!.Value) : null;

    public static double? FloatingEnd(double? a, double? b, double? c, double? d) => FloatingEnd(a, b, c, d, 0);

    public static double? FloatingEnd(double? a, double? b, double? c, double? d, long location) =>
        FloatingOverlaps(a, b, c, d, location) == true ? Earlier(b!.Value, d!.Value) : null;

    public static double? OverlapDuration(double? a, double? b, double? c, double? d) => OverlapDuration(a, b, c, d, 0);

    public static double? OverlapDuration(double? a, double? b, double? c, double? d, long location) =>
        FloatingOverlaps(a, b, c, d, location) switch
        {
            true => Finite(Earlier(b!.Value, d!.Value) - Later(a!.Value, c!.Value)),
            false => 0,
            null => null,
        };

    private static double Finite(double value) =>
        double.IsFinite(value)
            ? value
            : throw new OverflowException(
                "Interval endpoints and durations must be finite. Check for NaN, infinity or overflow."
            );

    public static TimeSpan? OverlapDuration(DateOnly? a, DateOnly? b, DateOnly? c, DateOnly? d) =>
        OverlapDuration(a, b, c, d, 0);

    public static TimeSpan? OverlapDuration(DateOnly? a, DateOnly? b, DateOnly? c, DateOnly? d, long location) =>
        Overlaps(a, b, c, d, location) switch
        {
            true => TimeSpan.FromDays(Earlier(b!.Value, d!.Value).DayNumber - Later(a!.Value, c!.Value).DayNumber),
            false => TimeSpan.Zero,
            null => null,
        };

    public static TimeSpan? OverlapDuration(TimeOnly? a, TimeOnly? b, TimeOnly? c, TimeOnly? d) =>
        OverlapDuration(a, b, c, d, 0);

    public static TimeSpan? OverlapDuration(TimeOnly? a, TimeOnly? b, TimeOnly? c, TimeOnly? d, long location) =>
        Overlaps(a, b, c, d, location) switch
        {
            true => Earlier(b!.Value, d!.Value) - Later(a!.Value, c!.Value),
            false => TimeSpan.Zero,
            null => null,
        };

    private static DateTime End(DateTime start, TimeSpan length, string side, long location)
    {
        if (length < TimeSpan.Zero)
            throw new ReversedIntervalException(side, location, start, null);
        try
        {
            return start + length;
        }
        catch (ArgumentOutOfRangeException error)
        {
            throw new OverflowException("Interval duration exceeds the timestamp domain.", error);
        }
    }

    public static bool? OverlapsDuration(DateTime? a, TimeSpan? b, DateTime? c, DateTime? d) =>
        OverlapsDuration(a, b, c, d, 0);

    public static bool? OverlapsDuration(DateTime? a, TimeSpan? b, DateTime? c, DateTime? d, long location) =>
        a is null || b is null || c is null || d is null
            ? null
            : Overlaps<DateTime>(a, End(a.Value, b.Value, "first", location), c, d, location);

    public static bool? OverlapsDuration(DateTime? a, DateTime? b, DateTime? c, TimeSpan? d) =>
        OverlapsDuration(a, b, c, d, 0);

    public static bool? OverlapsDuration(DateTime? a, DateTime? b, DateTime? c, TimeSpan? d, long location) =>
        a is null || b is null || c is null || d is null
            ? null
            : Overlaps<DateTime>(a, b, c, End(c.Value, d.Value, "second", location), location);

    public static bool? OverlapsDuration(DateTime? a, TimeSpan? b, DateTime? c, TimeSpan? d) =>
        OverlapsDuration(a, b, c, d, 0);

    public static bool? OverlapsDuration(DateTime? a, TimeSpan? b, DateTime? c, TimeSpan? d, long location) =>
        a is null || b is null || c is null || d is null
            ? null
            : Overlaps<DateTime>(
                a,
                End(a.Value, b.Value, "first", location),
                c,
                End(c.Value, d.Value, "second", location),
                location
            );

    private static DateTimeOffset End(DateTimeOffset start, TimeSpan length, string side, long location)
    {
        if (length < TimeSpan.Zero)
            throw new ReversedIntervalException(side, location, start, null);
        try
        {
            return start + length;
        }
        catch (ArgumentOutOfRangeException error)
        {
            throw new OverflowException("Interval duration exceeds the timestamp domain.", error);
        }
    }

    public static bool? OverlapsDuration(DateTimeOffset? a, TimeSpan? b, DateTimeOffset? c, DateTimeOffset? d) =>
        OverlapsDuration(a, b, c, d, 0);

    public static bool? OverlapsDuration(
        DateTimeOffset? a,
        TimeSpan? b,
        DateTimeOffset? c,
        DateTimeOffset? d,
        long location
    ) =>
        a is null || b is null || c is null || d is null
            ? null
            : Overlaps<DateTimeOffset>(a, End(a.Value, b.Value, "first", location), c, d, location);

    public static bool? OverlapsDuration(DateTimeOffset? a, DateTimeOffset? b, DateTimeOffset? c, TimeSpan? d) =>
        OverlapsDuration(a, b, c, d, 0);

    public static bool? OverlapsDuration(
        DateTimeOffset? a,
        DateTimeOffset? b,
        DateTimeOffset? c,
        TimeSpan? d,
        long location
    ) =>
        a is null || b is null || c is null || d is null
            ? null
            : Overlaps<DateTimeOffset>(a, b, c, End(c.Value, d.Value, "second", location), location);

    public static bool? OverlapsDuration(DateTimeOffset? a, TimeSpan? b, DateTimeOffset? c, TimeSpan? d) =>
        OverlapsDuration(a, b, c, d, 0);

    public static bool? OverlapsDuration(
        DateTimeOffset? a,
        TimeSpan? b,
        DateTimeOffset? c,
        TimeSpan? d,
        long location
    ) =>
        a is null || b is null || c is null || d is null
            ? null
            : Overlaps<DateTimeOffset>(
                a,
                End(a.Value, b.Value, "first", location),
                c,
                End(c.Value, d.Value, "second", location),
                location
            );
}
