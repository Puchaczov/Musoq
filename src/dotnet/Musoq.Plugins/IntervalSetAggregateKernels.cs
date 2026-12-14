using System;

namespace Musoq.Plugins;

#pragma warning disable CS1591
public static class IntervalUnionSetKernel<T>
    where T : struct, IComparable<T>
{
    public struct State
    {
        internal IntervalUnionKernel<T>.State Inner;
    }

    public static void Reset(ref State state) => state = default;

    public static void Set(ref State state, IntervalSet<T>? value)
    {
        if (value is not { } set)
            return;
        if (set.Count == 0)
            IntervalUnionKernel<T>.Set(ref state.Inner, default(Interval<T>));
        for (int i = 0; i < set.Count; i++)
            IntervalUnionKernel<T>.Set(ref state.Inner, set[i]);
    }

    public static void Merge(ref State target, in State source) =>
        IntervalUnionKernel<T>.Merge(ref target.Inner, source.Inner);

    public static IntervalSet<T>? Get(in State state) => IntervalUnionKernel<T>.Get(state.Inner);
}

public static class CoveredDurationSetKernel<T, D, M>
    where T : struct, IComparable<T>
    where D : struct
    where M : struct, IIntervalMeasure<T, D>
{
    public struct State
    {
        internal CoveredDurationKernel<T, D, M>.State Inner;
    }

    public static void Reset(ref State state) => state = default;

    public static void Set(ref State state, IntervalSet<T>? value)
    {
        if (value is not { } set)
            return;
        if (set.Count == 0)
            CoveredDurationKernel<T, D, M>.Set(ref state.Inner, default(Interval<T>));
        for (int i = 0; i < set.Count; i++)
            CoveredDurationKernel<T, D, M>.Set(ref state.Inner, set[i]);
    }

    public static void Merge(ref State target, in State source) =>
        CoveredDurationKernel<T, D, M>.Merge(ref target.Inner, source.Inner);

    public static D? Get(in State state) => CoveredDurationKernel<T, D, M>.Get(state.Inner);
}

public static class PeakConcurrencySetKernel<T>
    where T : struct, IComparable<T>
{
    public struct State
    {
        internal PeakConcurrencyKernel<T>.State Inner;
    }

    public static void Reset(ref State state) => state = default;

    public static void Set(ref State state, IntervalSet<T>? value)
    {
        if (value is not { } set)
            return;
        if (set.Count == 0)
            PeakConcurrencyKernel<T>.Set(ref state.Inner, default(Interval<T>));
        for (int i = 0; i < set.Count; i++)
            PeakConcurrencyKernel<T>.Set(ref state.Inner, set[i]);
    }

    public static void Merge(ref State target, in State source) =>
        PeakConcurrencyKernel<T>.Merge(ref target.Inner, source.Inner);

    public static long? Get(in State state) => PeakConcurrencyKernel<T>.Get(state.Inner);
}
#pragma warning restore CS1591
