using Musoq.Evaluator.Exceptions;
using Musoq.Runtime.Exceptions;

namespace Musoq.Evaluator.Helpers;

public static class IntervalOperations
{
    public static T? OverlapStart<T>(T? a, T? b, T? c, T? d)
        where T : struct, IComparable<T> => OverlapStart(a, b, c, d, 0);

    public static T? OverlapStart<T>(T? a, T? b, T? c, T? d, long location)
        where T : struct, IComparable<T> => Overlaps(a, b, c, d, location) == true ? Later(a!.Value, c!.Value) : null;

    public static T? OverlapEnd<T>(T? a, T? b, T? c, T? d)
        where T : struct, IComparable<T> => OverlapEnd(a, b, c, d, 0);

    public static T? OverlapEnd<T>(T? a, T? b, T? c, T? d, long location)
        where T : struct, IComparable<T> => Overlaps(a, b, c, d, location) == true ? Earlier(b!.Value, d!.Value) : null;

    // Called only inside a successful OVERLAPS branch with identical stable endpoints.
    public static T? MatchedStart<T>(T? a, T? c)
        where T : struct, IComparable<T> => Later(a!.Value, c!.Value);

    public static T? MatchedEnd<T>(T? b, T? d)
        where T : struct, IComparable<T> => Earlier(b!.Value, d!.Value);

    public static long? MatchedDuration(int? start, int? end) => (long?)end - start;

    public static long? MatchedDuration32(long? start, long? end) => checked(end - start);

    public static decimal? MatchedDuration(long? start, long? end) => (decimal?)end - start;

    public static decimal? MatchedDuration(decimal? start, decimal? end) => end - start;

    public static TimeSpan? MatchedDuration(DateTime? start, DateTime? end) => end - start;

    public static TimeSpan? MatchedDuration(DateTimeOffset? start, DateTimeOffset? end) => end - start;

    public static TimeSpan? MatchedDuration(TimeSpan? start, TimeSpan? end) => end - start;

    private static T Later<T>(T a, T b)
        where T : IComparable<T> => a.CompareTo(b) >= 0 ? a : b;

    private static T Earlier<T>(T a, T b)
        where T : IComparable<T> => a.CompareTo(b) <= 0 ? a : b;

    public static long? OverlapDuration(int? a, int? b, int? c, int? d) => OverlapDuration(a, b, c, d, 0);

    public static long? OverlapDuration(int? a, int? b, int? c, int? d, long location) =>
        Overlaps(a, b, c, d, location) switch
        {
            true => (long)Earlier(b!.Value, d!.Value) - Later(a!.Value, c!.Value),
            false => 0,
            null => null,
        };

    // Mixed signed and unsigned 32-bit endpoints need a signed 64-bit carrier.
    public static long? OverlapDuration32(long? a, long? b, long? c, long? d) => OverlapDuration32(a, b, c, d, 0);

    public static long? OverlapDuration32(long? a, long? b, long? c, long? d, long location) =>
        Overlaps(a, b, c, d, location) switch
        {
            true => checked(Earlier(b!.Value, d!.Value) - Later(a!.Value, c!.Value)),
            false => 0,
            null => null,
        };

    public static decimal? OverlapDuration(long? a, long? b, long? c, long? d) => OverlapDuration(a, b, c, d, 0);

    public static decimal? OverlapDuration(long? a, long? b, long? c, long? d, long location) =>
        Overlaps(a, b, c, d, location) switch
        {
            true => (decimal)Earlier(b!.Value, d!.Value) - Later(a!.Value, c!.Value),
            false => 0,
            null => null,
        };

    public static decimal? OverlapDuration(decimal? a, decimal? b, decimal? c, decimal? d) =>
        OverlapDuration(a, b, c, d, 0);

    public static decimal? OverlapDuration(decimal? a, decimal? b, decimal? c, decimal? d, long location) =>
        Overlaps(a, b, c, d, location) switch
        {
            true => Earlier(b!.Value, d!.Value) - Later(a!.Value, c!.Value),
            false => 0,
            null => null,
        };

    public static TimeSpan? OverlapDuration(DateTime? a, DateTime? b, DateTime? c, DateTime? d) =>
        OverlapDuration(a, b, c, d, 0);

    public static TimeSpan? OverlapDuration(DateTime? a, DateTime? b, DateTime? c, DateTime? d, long location) =>
        Overlaps(a, b, c, d, location) switch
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
    ) => OverlapDuration(a, b, c, d, 0);

    public static TimeSpan? OverlapDuration(
        DateTimeOffset? a,
        DateTimeOffset? b,
        DateTimeOffset? c,
        DateTimeOffset? d,
        long location
    ) =>
        Overlaps(a, b, c, d, location) switch
        {
            true => Earlier(b!.Value, d!.Value) - Later(a!.Value, c!.Value),
            false => TimeSpan.Zero,
            null => null,
        };

    public static TimeSpan? OverlapDuration(TimeSpan? a, TimeSpan? b, TimeSpan? c, TimeSpan? d) =>
        OverlapDuration(a, b, c, d, 0);

    public static TimeSpan? OverlapDuration(TimeSpan? a, TimeSpan? b, TimeSpan? c, TimeSpan? d, long location) =>
        Overlaps(a, b, c, d, location) switch
        {
            true => Earlier(b!.Value, d!.Value) - Later(a!.Value, c!.Value),
            false => TimeSpan.Zero,
            null => null,
        };

    public static bool? Overlaps<T>(T? a, T? b, T? c, T? d)
        where T : struct, IComparable<T> => Overlaps(a, b, c, d, 0);

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public static bool? Overlaps<T>(T? a, T? b, T? c, T? d, long location)
        where T : struct, IComparable<T>
    {
        if (a is not { } start || b is not { } end || c is not { } otherStart || d is not { } otherEnd)
            return null;
        var first = start.CompareTo(end);
        var second = otherStart.CompareTo(otherEnd);
        if (first > 0)
            throw new ReversedIntervalException("first", location, start, end);
        if (second > 0)
            throw new ReversedIntervalException("second", location, otherStart, otherEnd);
        return first < 0 && second < 0 && start.CompareTo(otherEnd) < 0 && otherStart.CompareTo(end) < 0;
    }
}
