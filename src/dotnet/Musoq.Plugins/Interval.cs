using System.Runtime.CompilerServices;

namespace Musoq.Plugins;

/// <summary>A finite half-open interval. A missing interval is represented by a nullable value.</summary>
public readonly record struct Interval<T>
    where T : struct, IComparable<T>
{
    /// <summary>Creates a range with ordered, finite endpoints.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Interval(T start, T end)
    {
        if (start is double a && (!double.IsFinite(a) || end is double b && !double.IsFinite(b)))
            throw new OverflowException("Interval endpoints must be finite.");
        if (start.CompareTo(end) > 0)
            throw new ArgumentOutOfRangeException(nameof(end), "The interval end precedes its start.");
        Start = start;
        End = end;
    }

    /// <summary>Inclusive lower bound.</summary>
    public T Start { get; }

    /// <summary>Exclusive upper bound.</summary>
    public T End { get; }

    /// <summary>True when the interval covers no points.</summary>
    public bool IsEmpty => Start.CompareTo(End) == 0;

    /// <summary>Tests point membership.</summary>
    public bool Contains(T point) => Start.CompareTo(point) <= 0 && point.CompareTo(End) < 0;

    /// <summary>Tests inclusion of all points of another interval.</summary>
    public bool Contains(Interval<T> other) =>
        other.IsEmpty || Start.CompareTo(other.Start) <= 0 && other.End.CompareTo(End) <= 0;

    /// <summary>Tests for a positive intersection.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Overlaps(Interval<T> other) =>
        !IsEmpty && !other.IsEmpty && Start.CompareTo(other.End) < 0 && other.Start.CompareTo(End) < 0;
}
