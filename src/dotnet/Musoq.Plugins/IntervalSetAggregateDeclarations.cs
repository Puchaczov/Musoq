using System;
using Musoq.Plugins.Attributes;

namespace Musoq.Plugins;

/// <summary>Aggregates over normalized sets from prior query blocks.</summary>
[LibraryExecutionDefaults(
    AggregatePermissions = FunctionExecutionPermissions.ConcurrentInvocations
        | FunctionExecutionPermissions.IndependentGroups
        | FunctionExecutionPermissions.EquivalentPartialMerge
)]
public static class IntervalSetAggregateDeclarations
{
#pragma warning disable CS1591
    [AggregateFunction(
        typeof(CoveredDurationSetKernel<int, long, IntIntervalMeasure>),
        Name = nameof(CoveredDuration),
        Inline = true,
        EmptyResultBehavior = AggregateEmptyResultBehavior.Null
    )]
    public static long? CoveredDuration(IntervalSet<int>? value, [AggregateParent] int parent = 0) =>
        AggregateFunction.NotInvoked<long?>();

    [AggregateFunction(
        typeof(IntervalUnionSetKernel<int>),
        Name = nameof(IntervalUnion),
        Inline = true,
        EmptyResultBehavior = AggregateEmptyResultBehavior.Null
    )]
    public static IntervalSet<int>? IntervalUnion(IntervalSet<int>? value, [AggregateParent] int parent = 0) =>
        AggregateFunction.NotInvoked<IntervalSet<int>?>();

    [AggregateFunction(
        typeof(PeakConcurrencySetKernel<int>),
        Name = nameof(PeakConcurrency),
        Inline = true,
        EmptyResultBehavior = AggregateEmptyResultBehavior.Null
    )]
    public static long? PeakConcurrency(IntervalSet<int>? value, [AggregateParent] int parent = 0) =>
        AggregateFunction.NotInvoked<long?>();

    [AggregateFunction(
        typeof(CoveredDurationSetKernel<long, decimal, LongIntervalMeasure>),
        Name = nameof(CoveredDuration),
        Inline = true,
        EmptyResultBehavior = AggregateEmptyResultBehavior.Null
    )]
    public static decimal? CoveredDuration(IntervalSet<long>? value, [AggregateParent] int parent = 0) =>
        AggregateFunction.NotInvoked<decimal?>();

    [AggregateFunction(
        typeof(IntervalUnionSetKernel<long>),
        Name = nameof(IntervalUnion),
        Inline = true,
        EmptyResultBehavior = AggregateEmptyResultBehavior.Null
    )]
    public static IntervalSet<long>? IntervalUnion(IntervalSet<long>? value, [AggregateParent] int parent = 0) =>
        AggregateFunction.NotInvoked<IntervalSet<long>?>();

    [AggregateFunction(
        typeof(PeakConcurrencySetKernel<long>),
        Name = nameof(PeakConcurrency),
        Inline = true,
        EmptyResultBehavior = AggregateEmptyResultBehavior.Null
    )]
    public static long? PeakConcurrency(IntervalSet<long>? value, [AggregateParent] int parent = 0) =>
        AggregateFunction.NotInvoked<long?>();

    [AggregateFunction(
        typeof(CoveredDurationSetKernel<decimal, decimal, DecimalIntervalMeasure>),
        Name = nameof(CoveredDuration),
        Inline = true,
        EmptyResultBehavior = AggregateEmptyResultBehavior.Null
    )]
    public static decimal? CoveredDuration(IntervalSet<decimal>? value, [AggregateParent] int parent = 0) =>
        AggregateFunction.NotInvoked<decimal?>();

    [AggregateFunction(
        typeof(IntervalUnionSetKernel<decimal>),
        Name = nameof(IntervalUnion),
        Inline = true,
        EmptyResultBehavior = AggregateEmptyResultBehavior.Null
    )]
    public static IntervalSet<decimal>? IntervalUnion(IntervalSet<decimal>? value, [AggregateParent] int parent = 0) =>
        AggregateFunction.NotInvoked<IntervalSet<decimal>?>();

    [AggregateFunction(
        typeof(PeakConcurrencySetKernel<decimal>),
        Name = nameof(PeakConcurrency),
        Inline = true,
        EmptyResultBehavior = AggregateEmptyResultBehavior.Null
    )]
    public static long? PeakConcurrency(IntervalSet<decimal>? value, [AggregateParent] int parent = 0) =>
        AggregateFunction.NotInvoked<long?>();

    [AggregateFunction(
        typeof(CoveredDurationSetKernel<double, double, DoubleIntervalMeasure>),
        Name = nameof(CoveredDuration),
        Inline = true,
        EmptyResultBehavior = AggregateEmptyResultBehavior.Null
    )]
    public static double? CoveredDuration(IntervalSet<double>? value, [AggregateParent] int parent = 0) =>
        AggregateFunction.NotInvoked<double?>();

    [AggregateFunction(
        typeof(IntervalUnionSetKernel<double>),
        Name = nameof(IntervalUnion),
        Inline = true,
        EmptyResultBehavior = AggregateEmptyResultBehavior.Null
    )]
    public static IntervalSet<double>? IntervalUnion(IntervalSet<double>? value, [AggregateParent] int parent = 0) =>
        AggregateFunction.NotInvoked<IntervalSet<double>?>();

    [AggregateFunction(
        typeof(PeakConcurrencySetKernel<double>),
        Name = nameof(PeakConcurrency),
        Inline = true,
        EmptyResultBehavior = AggregateEmptyResultBehavior.Null
    )]
    public static long? PeakConcurrency(IntervalSet<double>? value, [AggregateParent] int parent = 0) =>
        AggregateFunction.NotInvoked<long?>();

    [AggregateFunction(
        typeof(CoveredDurationSetKernel<DateTime, TimeSpan, DateTimeIntervalMeasure>),
        Name = nameof(CoveredDuration),
        Inline = true,
        EmptyResultBehavior = AggregateEmptyResultBehavior.Null
    )]
    public static TimeSpan? CoveredDuration(IntervalSet<DateTime>? value, [AggregateParent] int parent = 0) =>
        AggregateFunction.NotInvoked<TimeSpan?>();

    [AggregateFunction(
        typeof(IntervalUnionSetKernel<DateTime>),
        Name = nameof(IntervalUnion),
        Inline = true,
        EmptyResultBehavior = AggregateEmptyResultBehavior.Null
    )]
    public static IntervalSet<DateTime>? IntervalUnion(
        IntervalSet<DateTime>? value,
        [AggregateParent] int parent = 0
    ) => AggregateFunction.NotInvoked<IntervalSet<DateTime>?>();

    [AggregateFunction(
        typeof(PeakConcurrencySetKernel<DateTime>),
        Name = nameof(PeakConcurrency),
        Inline = true,
        EmptyResultBehavior = AggregateEmptyResultBehavior.Null
    )]
    public static long? PeakConcurrency(IntervalSet<DateTime>? value, [AggregateParent] int parent = 0) =>
        AggregateFunction.NotInvoked<long?>();

    [AggregateFunction(
        typeof(CoveredDurationSetKernel<DateTimeOffset, TimeSpan, DateTimeOffsetIntervalMeasure>),
        Name = nameof(CoveredDuration),
        Inline = true,
        EmptyResultBehavior = AggregateEmptyResultBehavior.Null
    )]
    public static TimeSpan? CoveredDuration(IntervalSet<DateTimeOffset>? value, [AggregateParent] int parent = 0) =>
        AggregateFunction.NotInvoked<TimeSpan?>();

    [AggregateFunction(
        typeof(IntervalUnionSetKernel<DateTimeOffset>),
        Name = nameof(IntervalUnion),
        Inline = true,
        EmptyResultBehavior = AggregateEmptyResultBehavior.Null
    )]
    public static IntervalSet<DateTimeOffset>? IntervalUnion(
        IntervalSet<DateTimeOffset>? value,
        [AggregateParent] int parent = 0
    ) => AggregateFunction.NotInvoked<IntervalSet<DateTimeOffset>?>();

    [AggregateFunction(
        typeof(PeakConcurrencySetKernel<DateTimeOffset>),
        Name = nameof(PeakConcurrency),
        Inline = true,
        EmptyResultBehavior = AggregateEmptyResultBehavior.Null
    )]
    public static long? PeakConcurrency(IntervalSet<DateTimeOffset>? value, [AggregateParent] int parent = 0) =>
        AggregateFunction.NotInvoked<long?>();

    [AggregateFunction(
        typeof(CoveredDurationSetKernel<DateOnly, TimeSpan, DateOnlyIntervalMeasure>),
        Name = nameof(CoveredDuration),
        Inline = true,
        EmptyResultBehavior = AggregateEmptyResultBehavior.Null
    )]
    public static TimeSpan? CoveredDuration(IntervalSet<DateOnly>? value, [AggregateParent] int parent = 0) =>
        AggregateFunction.NotInvoked<TimeSpan?>();

    [AggregateFunction(
        typeof(IntervalUnionSetKernel<DateOnly>),
        Name = nameof(IntervalUnion),
        Inline = true,
        EmptyResultBehavior = AggregateEmptyResultBehavior.Null
    )]
    public static IntervalSet<DateOnly>? IntervalUnion(
        IntervalSet<DateOnly>? value,
        [AggregateParent] int parent = 0
    ) => AggregateFunction.NotInvoked<IntervalSet<DateOnly>?>();

    [AggregateFunction(
        typeof(PeakConcurrencySetKernel<DateOnly>),
        Name = nameof(PeakConcurrency),
        Inline = true,
        EmptyResultBehavior = AggregateEmptyResultBehavior.Null
    )]
    public static long? PeakConcurrency(IntervalSet<DateOnly>? value, [AggregateParent] int parent = 0) =>
        AggregateFunction.NotInvoked<long?>();

    [AggregateFunction(
        typeof(CoveredDurationSetKernel<TimeOnly, TimeSpan, TimeOnlyIntervalMeasure>),
        Name = nameof(CoveredDuration),
        Inline = true,
        EmptyResultBehavior = AggregateEmptyResultBehavior.Null
    )]
    public static TimeSpan? CoveredDuration(IntervalSet<TimeOnly>? value, [AggregateParent] int parent = 0) =>
        AggregateFunction.NotInvoked<TimeSpan?>();

    [AggregateFunction(
        typeof(IntervalUnionSetKernel<TimeOnly>),
        Name = nameof(IntervalUnion),
        Inline = true,
        EmptyResultBehavior = AggregateEmptyResultBehavior.Null
    )]
    public static IntervalSet<TimeOnly>? IntervalUnion(
        IntervalSet<TimeOnly>? value,
        [AggregateParent] int parent = 0
    ) => AggregateFunction.NotInvoked<IntervalSet<TimeOnly>?>();

    [AggregateFunction(
        typeof(PeakConcurrencySetKernel<TimeOnly>),
        Name = nameof(PeakConcurrency),
        Inline = true,
        EmptyResultBehavior = AggregateEmptyResultBehavior.Null
    )]
    public static long? PeakConcurrency(IntervalSet<TimeOnly>? value, [AggregateParent] int parent = 0) =>
        AggregateFunction.NotInvoked<long?>();

    [AggregateFunction(
        typeof(CoveredDurationSetKernel<TimeSpan, TimeSpan, TimeSpanIntervalMeasure>),
        Name = nameof(CoveredDuration),
        Inline = true,
        EmptyResultBehavior = AggregateEmptyResultBehavior.Null
    )]
    public static TimeSpan? CoveredDuration(IntervalSet<TimeSpan>? value, [AggregateParent] int parent = 0) =>
        AggregateFunction.NotInvoked<TimeSpan?>();

    [AggregateFunction(
        typeof(IntervalUnionSetKernel<TimeSpan>),
        Name = nameof(IntervalUnion),
        Inline = true,
        EmptyResultBehavior = AggregateEmptyResultBehavior.Null
    )]
    public static IntervalSet<TimeSpan>? IntervalUnion(
        IntervalSet<TimeSpan>? value,
        [AggregateParent] int parent = 0
    ) => AggregateFunction.NotInvoked<IntervalSet<TimeSpan>?>();

    [AggregateFunction(
        typeof(PeakConcurrencySetKernel<TimeSpan>),
        Name = nameof(PeakConcurrency),
        Inline = true,
        EmptyResultBehavior = AggregateEmptyResultBehavior.Null
    )]
    public static long? PeakConcurrency(IntervalSet<TimeSpan>? value, [AggregateParent] int parent = 0) =>
        AggregateFunction.NotInvoked<long?>();
#pragma warning restore CS1591
}
