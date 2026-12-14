using System;
using Musoq.Plugins.Attributes;

namespace Musoq.Plugins;

/// <summary>Built-in SQL signatures for typed interval aggregates.</summary>
[LibraryExecutionDefaults(
    AggregatePermissions = FunctionExecutionPermissions.ConcurrentInvocations
        | FunctionExecutionPermissions.IndependentGroups
        | FunctionExecutionPermissions.EquivalentPartialMerge
)]
public static class IntervalAggregateDeclarations
{
#pragma warning disable CS1591
    [AggregateFunction(
        typeof(CoveredDurationKernel<int, long, IntIntervalMeasure>),
        Name = nameof(CoveredDuration),
        Inline = true,
        EmptyResultBehavior = AggregateEmptyResultBehavior.Null
    )]
    public static long? CoveredDuration(Interval<int>? value, [AggregateParent] int parent = 0) =>
        AggregateFunction.NotInvoked<long?>();

    [AggregateFunction(
        typeof(IntervalUnionKernel<int>),
        Name = nameof(IntervalUnion),
        Inline = true,
        EmptyResultBehavior = AggregateEmptyResultBehavior.Null
    )]
    public static IntervalSet<int>? IntervalUnion(Interval<int>? value, [AggregateParent] int parent = 0) =>
        AggregateFunction.NotInvoked<IntervalSet<int>?>();

    [AggregateFunction(
        typeof(PeakConcurrencyKernel<int>),
        Name = nameof(PeakConcurrency),
        Inline = true,
        EmptyResultBehavior = AggregateEmptyResultBehavior.Null
    )]
    public static long? PeakConcurrency(Interval<int>? value, [AggregateParent] int parent = 0) =>
        AggregateFunction.NotInvoked<long?>();

    [AggregateFunction(
        typeof(CoveredDurationKernel<long, decimal, LongIntervalMeasure>),
        Name = nameof(CoveredDuration),
        Inline = true,
        EmptyResultBehavior = AggregateEmptyResultBehavior.Null
    )]
    public static decimal? CoveredDuration(Interval<long>? value, [AggregateParent] int parent = 0) =>
        AggregateFunction.NotInvoked<decimal?>();

    [AggregateFunction(
        typeof(IntervalUnionKernel<long>),
        Name = nameof(IntervalUnion),
        Inline = true,
        EmptyResultBehavior = AggregateEmptyResultBehavior.Null
    )]
    public static IntervalSet<long>? IntervalUnion(Interval<long>? value, [AggregateParent] int parent = 0) =>
        AggregateFunction.NotInvoked<IntervalSet<long>?>();

    [AggregateFunction(
        typeof(PeakConcurrencyKernel<long>),
        Name = nameof(PeakConcurrency),
        Inline = true,
        EmptyResultBehavior = AggregateEmptyResultBehavior.Null
    )]
    public static long? PeakConcurrency(Interval<long>? value, [AggregateParent] int parent = 0) =>
        AggregateFunction.NotInvoked<long?>();

    [AggregateFunction(
        typeof(CoveredDurationKernel<decimal, decimal, DecimalIntervalMeasure>),
        Name = nameof(CoveredDuration),
        Inline = true,
        EmptyResultBehavior = AggregateEmptyResultBehavior.Null
    )]
    public static decimal? CoveredDuration(Interval<decimal>? value, [AggregateParent] int parent = 0) =>
        AggregateFunction.NotInvoked<decimal?>();

    [AggregateFunction(
        typeof(IntervalUnionKernel<decimal>),
        Name = nameof(IntervalUnion),
        Inline = true,
        EmptyResultBehavior = AggregateEmptyResultBehavior.Null
    )]
    public static IntervalSet<decimal>? IntervalUnion(Interval<decimal>? value, [AggregateParent] int parent = 0) =>
        AggregateFunction.NotInvoked<IntervalSet<decimal>?>();

    [AggregateFunction(
        typeof(PeakConcurrencyKernel<decimal>),
        Name = nameof(PeakConcurrency),
        Inline = true,
        EmptyResultBehavior = AggregateEmptyResultBehavior.Null
    )]
    public static long? PeakConcurrency(Interval<decimal>? value, [AggregateParent] int parent = 0) =>
        AggregateFunction.NotInvoked<long?>();

    [AggregateFunction(
        typeof(CoveredDurationKernel<double, double, DoubleIntervalMeasure>),
        Name = nameof(CoveredDuration),
        Inline = true,
        EmptyResultBehavior = AggregateEmptyResultBehavior.Null
    )]
    public static double? CoveredDuration(Interval<double>? value, [AggregateParent] int parent = 0) =>
        AggregateFunction.NotInvoked<double?>();

    [AggregateFunction(
        typeof(IntervalUnionKernel<double>),
        Name = nameof(IntervalUnion),
        Inline = true,
        EmptyResultBehavior = AggregateEmptyResultBehavior.Null
    )]
    public static IntervalSet<double>? IntervalUnion(Interval<double>? value, [AggregateParent] int parent = 0) =>
        AggregateFunction.NotInvoked<IntervalSet<double>?>();

    [AggregateFunction(
        typeof(PeakConcurrencyKernel<double>),
        Name = nameof(PeakConcurrency),
        Inline = true,
        EmptyResultBehavior = AggregateEmptyResultBehavior.Null
    )]
    public static long? PeakConcurrency(Interval<double>? value, [AggregateParent] int parent = 0) =>
        AggregateFunction.NotInvoked<long?>();

    [AggregateFunction(
        typeof(CoveredDurationKernel<DateTime, TimeSpan, DateTimeIntervalMeasure>),
        Name = nameof(CoveredDuration),
        Inline = true,
        EmptyResultBehavior = AggregateEmptyResultBehavior.Null
    )]
    public static TimeSpan? CoveredDuration(Interval<DateTime>? value, [AggregateParent] int parent = 0) =>
        AggregateFunction.NotInvoked<TimeSpan?>();

    [AggregateFunction(
        typeof(IntervalUnionKernel<DateTime>),
        Name = nameof(IntervalUnion),
        Inline = true,
        EmptyResultBehavior = AggregateEmptyResultBehavior.Null
    )]
    public static IntervalSet<DateTime>? IntervalUnion(Interval<DateTime>? value, [AggregateParent] int parent = 0) =>
        AggregateFunction.NotInvoked<IntervalSet<DateTime>?>();

    [AggregateFunction(
        typeof(PeakConcurrencyKernel<DateTime>),
        Name = nameof(PeakConcurrency),
        Inline = true,
        EmptyResultBehavior = AggregateEmptyResultBehavior.Null
    )]
    public static long? PeakConcurrency(Interval<DateTime>? value, [AggregateParent] int parent = 0) =>
        AggregateFunction.NotInvoked<long?>();

    [AggregateFunction(
        typeof(CoveredDurationKernel<DateTimeOffset, TimeSpan, DateTimeOffsetIntervalMeasure>),
        Name = nameof(CoveredDuration),
        Inline = true,
        EmptyResultBehavior = AggregateEmptyResultBehavior.Null
    )]
    public static TimeSpan? CoveredDuration(Interval<DateTimeOffset>? value, [AggregateParent] int parent = 0) =>
        AggregateFunction.NotInvoked<TimeSpan?>();

    [AggregateFunction(
        typeof(IntervalUnionKernel<DateTimeOffset>),
        Name = nameof(IntervalUnion),
        Inline = true,
        EmptyResultBehavior = AggregateEmptyResultBehavior.Null
    )]
    public static IntervalSet<DateTimeOffset>? IntervalUnion(
        Interval<DateTimeOffset>? value,
        [AggregateParent] int parent = 0
    ) => AggregateFunction.NotInvoked<IntervalSet<DateTimeOffset>?>();

    [AggregateFunction(
        typeof(PeakConcurrencyKernel<DateTimeOffset>),
        Name = nameof(PeakConcurrency),
        Inline = true,
        EmptyResultBehavior = AggregateEmptyResultBehavior.Null
    )]
    public static long? PeakConcurrency(Interval<DateTimeOffset>? value, [AggregateParent] int parent = 0) =>
        AggregateFunction.NotInvoked<long?>();

    [AggregateFunction(
        typeof(CoveredDurationKernel<DateOnly, TimeSpan, DateOnlyIntervalMeasure>),
        Name = nameof(CoveredDuration),
        Inline = true,
        EmptyResultBehavior = AggregateEmptyResultBehavior.Null
    )]
    public static TimeSpan? CoveredDuration(Interval<DateOnly>? value, [AggregateParent] int parent = 0) =>
        AggregateFunction.NotInvoked<TimeSpan?>();

    [AggregateFunction(
        typeof(IntervalUnionKernel<DateOnly>),
        Name = nameof(IntervalUnion),
        Inline = true,
        EmptyResultBehavior = AggregateEmptyResultBehavior.Null
    )]
    public static IntervalSet<DateOnly>? IntervalUnion(Interval<DateOnly>? value, [AggregateParent] int parent = 0) =>
        AggregateFunction.NotInvoked<IntervalSet<DateOnly>?>();

    [AggregateFunction(
        typeof(PeakConcurrencyKernel<DateOnly>),
        Name = nameof(PeakConcurrency),
        Inline = true,
        EmptyResultBehavior = AggregateEmptyResultBehavior.Null
    )]
    public static long? PeakConcurrency(Interval<DateOnly>? value, [AggregateParent] int parent = 0) =>
        AggregateFunction.NotInvoked<long?>();

    [AggregateFunction(
        typeof(CoveredDurationKernel<TimeOnly, TimeSpan, TimeOnlyIntervalMeasure>),
        Name = nameof(CoveredDuration),
        Inline = true,
        EmptyResultBehavior = AggregateEmptyResultBehavior.Null
    )]
    public static TimeSpan? CoveredDuration(Interval<TimeOnly>? value, [AggregateParent] int parent = 0) =>
        AggregateFunction.NotInvoked<TimeSpan?>();

    [AggregateFunction(
        typeof(IntervalUnionKernel<TimeOnly>),
        Name = nameof(IntervalUnion),
        Inline = true,
        EmptyResultBehavior = AggregateEmptyResultBehavior.Null
    )]
    public static IntervalSet<TimeOnly>? IntervalUnion(Interval<TimeOnly>? value, [AggregateParent] int parent = 0) =>
        AggregateFunction.NotInvoked<IntervalSet<TimeOnly>?>();

    [AggregateFunction(
        typeof(PeakConcurrencyKernel<TimeOnly>),
        Name = nameof(PeakConcurrency),
        Inline = true,
        EmptyResultBehavior = AggregateEmptyResultBehavior.Null
    )]
    public static long? PeakConcurrency(Interval<TimeOnly>? value, [AggregateParent] int parent = 0) =>
        AggregateFunction.NotInvoked<long?>();

    [AggregateFunction(
        typeof(CoveredDurationKernel<TimeSpan, TimeSpan, TimeSpanIntervalMeasure>),
        Name = nameof(CoveredDuration),
        Inline = true,
        EmptyResultBehavior = AggregateEmptyResultBehavior.Null
    )]
    public static TimeSpan? CoveredDuration(Interval<TimeSpan>? value, [AggregateParent] int parent = 0) =>
        AggregateFunction.NotInvoked<TimeSpan?>();

    [AggregateFunction(
        typeof(IntervalUnionKernel<TimeSpan>),
        Name = nameof(IntervalUnion),
        Inline = true,
        EmptyResultBehavior = AggregateEmptyResultBehavior.Null
    )]
    public static IntervalSet<TimeSpan>? IntervalUnion(Interval<TimeSpan>? value, [AggregateParent] int parent = 0) =>
        AggregateFunction.NotInvoked<IntervalSet<TimeSpan>?>();

    [AggregateFunction(
        typeof(PeakConcurrencyKernel<TimeSpan>),
        Name = nameof(PeakConcurrency),
        Inline = true,
        EmptyResultBehavior = AggregateEmptyResultBehavior.Null
    )]
    public static long? PeakConcurrency(Interval<TimeSpan>? value, [AggregateParent] int parent = 0) =>
        AggregateFunction.NotInvoked<long?>();
#pragma warning restore CS1591
}
