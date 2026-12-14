using System.Collections;
using System.Collections.Generic;

namespace Musoq.Plugins;

/// <summary>Immutable sorted nonempty segments with touching ranges coalesced.</summary>
public readonly struct IntervalSet<T> : IReadOnlyList<Interval<T>>, IEquatable<IntervalSet<T>>
    where T : struct, IComparable<T>
{
    private readonly Interval<T> first;
    private readonly Interval<T>[]? rest;

    /// <summary>Creates zero or one segment.</summary>
    public IntervalSet(Interval<T> value)
    {
        first = value.IsEmpty ? default : value;
    }

    private IntervalSet(Interval<T> first, Interval<T>[]? rest)
    {
        this.first = first;
        this.rest = rest;
    }

    /// <inheritdoc/>
    public int Count => first.IsEmpty ? 0 : 1 + (rest?.Length ?? 0);

    /// <inheritdoc/>
    public Interval<T> this[int index] =>
        (uint)index >= (uint)Count ? throw new ArgumentOutOfRangeException(nameof(index))
        : index == 0 ? first
        : rest![index - 1];

    /// <summary>Tests point membership by binary search.</summary>
    public bool Contains(T point)
    {
        int lo = 0,
            hi = Count;
        while (lo < hi)
        {
            int mid = lo + (hi - lo) / 2;
            var segment = this[mid];
            if (point.CompareTo(segment.Start) < 0)
                hi = mid;
            else if (point.CompareTo(segment.End) >= 0)
                lo = mid + 1;
            else
                return true;
        }
        return false;
    }

    /// <summary>Tests for common coverage without building the intersection.</summary>
    public bool Overlaps(IntervalSet<T> other)
    {
        int i = 0,
            j = 0;
        while (i < Count && j < other.Count)
        {
            var a = this[i];
            var b = other[j];
            if (a.End.CompareTo(b.Start) <= 0)
                i++;
            else if (b.End.CompareTo(a.Start) <= 0)
                j++;
            else
                return true;
        }
        return false;
    }

    /// <summary>Tests inclusion of every segment.</summary>
    public bool Contains(IntervalSet<T> other)
    {
        int i = 0;
        for (int j = 0; j < other.Count; j++)
        {
            var b = other[j];
            while (i < Count && this[i].End.CompareTo(b.Start) <= 0)
                i++;
            if (i == Count || !this[i].Contains(b))
                return false;
        }
        return true;
    }

    /// <summary>Returns the coverage present in either operand.</summary>
    public IntervalSet<T> Union(IntervalSet<T> other) => Combine(other, 14);

    /// <summary>Returns the coverage present in both operands.</summary>
    public IntervalSet<T> Intersection(IntervalSet<T> other) => Combine(other, 8);

    /// <summary>Returns the coverage present only on the left.</summary>
    public IntervalSet<T> Difference(IntervalSet<T> other) => Combine(other, 2);

    /// <summary>Returns the coverage present in exactly one operand.</summary>
    public IntervalSet<T> SymmetricDifference(IntervalSet<T> other) => Combine(other, 6);

    private T Boundary(long position)
    {
        var segment = this[(int)(position / 2)];
        return (position & 1) == 0 ? segment.Start : segment.End;
    }

    // Each cursor alternates between start and end. Advance tied events together
    // so touching edges never emit a gap or a zero-length segment.
    private IntervalSet<T> Combine(IntervalSet<T> other, int mask)
    {
        long i = 0,
            j = 0,
            n = 2L * Count,
            m = 2L * other.Count;
        T start = default;
        bool inside = false;
        Builder result = default;
        while (i < n || j < m)
        {
            int order =
                i == n ? 1
                : j == m ? -1
                : Boundary(i).CompareTo(other.Boundary(j));
            var edge = order <= 0 ? Boundary(i) : other.Boundary(j);
            if (order <= 0)
                i++;
            if (order >= 0)
                j++;
            int membership = (int)((i & 1) | ((j & 1) << 1));
            bool active = (mask & (1 << membership)) != 0;
            if (active && !inside)
                start = edge;
            if (!active && inside)
                result.Add(new(start, edge));
            inside = active;
        }
        return result.Finish();
    }

    internal struct Builder
    {
        private Interval<T> head;
        private List<Interval<T>>? tail;

        public void Add(Interval<T> segment)
        {
            if (head.IsEmpty)
                head = segment;
            else
                (tail ??= []).Add(segment);
        }

        public readonly IntervalSet<T> Finish() => new(head, tail?.ToArray());
    }

    /// <inheritdoc/>
    public bool Equals(IntervalSet<T> other)
    {
        if (Count != other.Count)
            return false;
        for (int i = 0; i < Count; i++)
            if (this[i] != other[i])
                return false;
        return true;
    }

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is IntervalSet<T> value && Equals(value);

    /// <inheritdoc/>
    public override int GetHashCode()
    {
        HashCode hash = new();
        for (int i = 0; i < Count; i++)
            hash.Add(this[i]);
        return hash.ToHashCode();
    }

    /// <summary>Compares normalized coverage.</summary>
    public static bool operator ==(IntervalSet<T> a, IntervalSet<T> b) => a.Equals(b);

    /// <summary>Compares normalized coverage.</summary>
    public static bool operator !=(IntervalSet<T> a, IntervalSet<T> b) => !a.Equals(b);

    /// <inheritdoc/>
    public IEnumerator<Interval<T>> GetEnumerator()
    {
        for (int i = 0; i < Count; i++)
            yield return this[i];
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
