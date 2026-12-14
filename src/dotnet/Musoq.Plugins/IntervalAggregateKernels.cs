using System;
using System.Collections.Generic;

namespace Musoq.Plugins;

#pragma warning disable CS1591

// All mutations belong to a group. Merging copies values and never shares mutable buffers.
internal struct IntervalBuffer<T>
    where T : struct, IComparable<T>
{
    internal List<Interval<T>>? Values;
    internal bool Known;
    internal bool Unsorted;

    internal void Add(Interval<T>? item, bool mergeCoverage = true)
    {
        if (item is not { } i)
            return;
        Known = true;
        if (i.IsEmpty)
            return;
        Values ??= [];
        // Union and length can discard duplicates and coalesce an ordered run
        // before sorting. Concurrency must retain every observation.
        if (
            mergeCoverage
            && Values.Count != 0
            && Values[^1] is var last
            && last.Start.CompareTo(i.Start) <= 0
            && last.End.CompareTo(i.Start) >= 0
        )
        {
            if (last.End.CompareTo(i.End) < 0)
                Values[^1] = new(last.Start, i.End);
            return;
        }
        if (Values.Count != 0 && Values[^1].Start.CompareTo(i.Start) > 0)
            Unsorted = true;
        Values.Add(i);
    }

    internal void Merge(in IntervalBuffer<T> other, bool mergeCoverage = true)
    {
        Known |= other.Known;
        if (other.Values is { } items)
            foreach (var v in items)
                Add(v, mergeCoverage);
    }

    internal readonly List<Interval<T>>? Ordered()
    {
        if (Unsorted)
            Values!.Sort(static (a, b) => a.Start.CompareTo(b.Start));
        return Values;
    }

    internal static Interval<T> Next(List<Interval<T>> items, ref int index)
    {
        var current = items[index++];
        var end = current.End;
        while (index < items.Count && items[index].Start.CompareTo(end) <= 0)
        {
            var next = items[index++];
            if (next.End.CompareTo(end) > 0)
                end = next.End;
        }
        return new(current.Start, end);
    }
}

public static class IntervalUnionKernel<T>
    where T : struct, IComparable<T>
{
    public struct State
    {
        internal IntervalBuffer<T> Buffer;
    }

    public static void Reset(ref State state) => state = default;

    public static void Set(ref State state, Interval<T>? item) => state.Buffer.Add(item);

    public static void Merge(ref State target, in State source) => target.Buffer.Merge(source.Buffer);

    public static IntervalSet<T>? Get(in State state)
    {
        if (!state.Buffer.Known)
            return null;
        IntervalSet<T>.Builder result = default;
        if (state.Buffer.Ordered() is { } items)
            for (int i = 0; i < items.Count; )
                result.Add(IntervalBuffer<T>.Next(items, ref i));
        return result.Finish();
    }
}

public static class PeakConcurrencyKernel<T>
    where T : struct, IComparable<T>
{
    public struct State
    {
        internal IntervalBuffer<T> Buffer;
    }

    public static void Reset(ref State state) => state = default;

    public static void Set(ref State state, Interval<T>? item) => state.Buffer.Add(item, false);

    public static void Merge(ref State target, in State source) => target.Buffer.Merge(source.Buffer, false);

    public static long? Get(in State state)
    {
        if (!state.Buffer.Known)
            return null;
        if (state.Buffer.Ordered() is not { } items)
            return 0;
        var active = new PriorityQueue<byte, T>();
        int peak = 0;
        foreach (var item in items)
        {
            while (active.TryPeek(out _, out var end) && end.CompareTo(item.Start) <= 0)
                active.Dequeue();
            active.Enqueue(0, item.End);
            peak = Math.Max(peak, active.Count);
        }
        return peak;
    }
}

public interface IIntervalMeasure<T, D>
    where T : struct, IComparable<T>
    where D : struct
{
    static abstract D Add(D total, Interval<T> value);
}

public static class CoveredDurationKernel<T, D, M>
    where T : struct, IComparable<T>
    where D : struct
    where M : struct, IIntervalMeasure<T, D>
{
    public struct State
    {
        internal IntervalBuffer<T> Buffer;
    }

    public static void Reset(ref State state) => state = default;

    public static void Set(ref State state, Interval<T>? item) => state.Buffer.Add(item);

    public static void Merge(ref State target, in State source) => target.Buffer.Merge(source.Buffer);

    public static D? Get(in State state)
    {
        if (!state.Buffer.Known)
            return null;
        D total = default;
        if (state.Buffer.Ordered() is { } items)
            for (int i = 0; i < items.Count; )
                total = M.Add(total, IntervalBuffer<T>.Next(items, ref i));
        return total;
    }
}

public readonly struct IntIntervalMeasure : IIntervalMeasure<int, long>
{
    public static long Add(long total, Interval<int> i) => checked(total + ((long)i.End - i.Start));
}

public readonly struct LongIntervalMeasure : IIntervalMeasure<long, decimal>
{
    public static decimal Add(decimal total, Interval<long> i) => checked(total + ((decimal)i.End - i.Start));
}

public readonly struct DecimalIntervalMeasure : IIntervalMeasure<decimal, decimal>
{
    public static decimal Add(decimal total, Interval<decimal> i) => checked(total + (i.End - i.Start));
}

public readonly struct DoubleIntervalMeasure : IIntervalMeasure<double, double>
{
    public static double Add(double total, Interval<double> i) =>
        double.IsFinite(total + (i.End - i.Start)) ? total + (i.End - i.Start) : throw new OverflowException();
}

public readonly struct DateTimeIntervalMeasure : IIntervalMeasure<DateTime, TimeSpan>
{
    public static TimeSpan Add(TimeSpan total, Interval<DateTime> i) => checked(total + (i.End - i.Start));
}

public readonly struct DateTimeOffsetIntervalMeasure : IIntervalMeasure<DateTimeOffset, TimeSpan>
{
    public static TimeSpan Add(TimeSpan total, Interval<DateTimeOffset> i) => checked(total + (i.End - i.Start));
}

public readonly struct DateOnlyIntervalMeasure : IIntervalMeasure<DateOnly, TimeSpan>
{
    public static TimeSpan Add(TimeSpan total, Interval<DateOnly> i) =>
        checked(total + (TimeSpan.FromDays(i.End.DayNumber - i.Start.DayNumber)));
}

public readonly struct TimeOnlyIntervalMeasure : IIntervalMeasure<TimeOnly, TimeSpan>
{
    public static TimeSpan Add(TimeSpan total, Interval<TimeOnly> i) => checked(total + (i.End - i.Start));
}

public readonly struct TimeSpanIntervalMeasure : IIntervalMeasure<TimeSpan, TimeSpan>
{
    public static TimeSpan Add(TimeSpan total, Interval<TimeSpan> i) => checked(total + (i.End - i.Start));
}
#pragma warning restore CS1591
