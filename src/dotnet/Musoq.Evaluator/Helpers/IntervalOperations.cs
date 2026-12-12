using Musoq.Evaluator.Exceptions;

namespace Musoq.Evaluator.Helpers;

public static class IntervalOperations
{
    public static T? OverlapStart<T>(T? a, T? b, T? c, T? d)
        where T : struct, IComparable<T> => Overlaps(a, b, c, d) == true ? Later(a!.Value, c!.Value) : null;

    public static T? OverlapEnd<T>(T? a, T? b, T? c, T? d)
        where T : struct, IComparable<T> => Overlaps(a, b, c, d) == true ? Earlier(b!.Value, d!.Value) : null;

    private static T Later<T>(T a, T b)
        where T : IComparable<T> => a.CompareTo(b) >= 0 ? a : b;

    private static T Earlier<T>(T a, T b)
        where T : IComparable<T> => a.CompareTo(b) <= 0 ? a : b;

    public static long? OverlapDuration(int? a, int? b, int? c, int? d) =>
        Overlaps(a, b, c, d) switch
        {
            true => (long)Earlier(b!.Value, d!.Value) - Later(a!.Value, c!.Value),
            false => 0,
            null => null,
        };

    // Mixed signed and unsigned 32-bit endpoints need a signed 64-bit carrier.
    public static long? OverlapDuration32(long? a, long? b, long? c, long? d) =>
        Overlaps(a, b, c, d) switch
        {
            true => checked(Earlier(b!.Value, d!.Value) - Later(a!.Value, c!.Value)),
            false => 0,
            null => null,
        };

    public static decimal? OverlapDuration(long? a, long? b, long? c, long? d) =>
        Overlaps(a, b, c, d) switch
        {
            true => (decimal)Earlier(b!.Value, d!.Value) - Later(a!.Value, c!.Value),
            false => 0,
            null => null,
        };

    public static decimal? OverlapDuration(decimal? a, decimal? b, decimal? c, decimal? d) =>
        Overlaps(a, b, c, d) switch
        {
            true => Earlier(b!.Value, d!.Value) - Later(a!.Value, c!.Value),
            false => 0,
            null => null,
        };

    public static TimeSpan? OverlapDuration(DateTime? a, DateTime? b, DateTime? c, DateTime? d) =>
        Overlaps(a, b, c, d) switch
        {
            true => Earlier(b!.Value, d!.Value) - Later(a!.Value, c!.Value),
            false => TimeSpan.Zero,
            null => null,
        };

    public static TimeSpan? OverlapDuration(
        DateTimeOffset? a,
        DateTimeOffset? b,
        DateTimeOffset? c,
        DateTimeOffset? d
    ) =>
        Overlaps(a, b, c, d) switch
        {
            true => Earlier(b!.Value, d!.Value) - Later(a!.Value, c!.Value),
            false => TimeSpan.Zero,
            null => null,
        };

    public static TimeSpan? OverlapDuration(TimeSpan? a, TimeSpan? b, TimeSpan? c, TimeSpan? d) =>
        Overlaps(a, b, c, d) switch
        {
            true => Earlier(b!.Value, d!.Value) - Later(a!.Value, c!.Value),
            false => TimeSpan.Zero,
            null => null,
        };

    public static bool? Overlaps<T>(T? a, T? b, T? c, T? d)
        where T : struct, IComparable<T>
    {
        if (a is not { } start || b is not { } end || c is not { } otherStart || d is not { } otherEnd)
            return null;
        var first = start.CompareTo(end);
        var second = otherStart.CompareTo(otherEnd);
        if (first > 0)
            throw new ReversedIntervalException("first");
        if (second > 0)
            throw new ReversedIntervalException("second");
        return first < 0 && second < 0 && start.CompareTo(otherEnd) < 0 && otherStart.CompareTo(end) < 0;
    }
}
