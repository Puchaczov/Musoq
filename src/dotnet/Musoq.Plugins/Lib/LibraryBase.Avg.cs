using Musoq.Plugins.Attributes;

namespace Musoq.Plugins;

public partial class LibraryBase
{
#pragma warning disable CS1591

    [OrderedAggregateFunction(typeof(AverageKernel<byte, decimal>))]
    [WindowFunction(typeof(AverageKernel<byte, decimal>), NumericWindowModes, AggregateEmptyResultBehavior.Null)]
    public decimal? Avg(byte? value, [AggregateParent] int parent = 0) => AggregateDeclaration<decimal?>();

    [OrderedAggregateFunction(typeof(AverageKernel<sbyte, decimal>))]
    [WindowFunction(typeof(AverageKernel<sbyte, decimal>), NumericWindowModes, AggregateEmptyResultBehavior.Null)]
    public decimal? Avg(sbyte? value, [AggregateParent] int parent = 0) => AggregateDeclaration<decimal?>();

    [OrderedAggregateFunction(typeof(AverageKernel<short, decimal>))]
    [WindowFunction(typeof(AverageKernel<short, decimal>), NumericWindowModes, AggregateEmptyResultBehavior.Null)]
    public decimal? Avg(short? value, [AggregateParent] int parent = 0) => AggregateDeclaration<decimal?>();

    [OrderedAggregateFunction(typeof(AverageKernel<ushort, decimal>))]
    [WindowFunction(typeof(AverageKernel<ushort, decimal>), NumericWindowModes, AggregateEmptyResultBehavior.Null)]
    public decimal? Avg(ushort? value, [AggregateParent] int parent = 0) => AggregateDeclaration<decimal?>();

    [OrderedAggregateFunction(typeof(AverageKernel<int, decimal>))]
    [WindowFunction(typeof(AverageKernel<int, decimal>), NumericWindowModes, AggregateEmptyResultBehavior.Null)]
    public decimal? Avg(int? value, [AggregateParent] int parent = 0) => AggregateDeclaration<decimal?>();

    [OrderedAggregateFunction(typeof(AverageKernel<uint, decimal>))]
    [WindowFunction(typeof(AverageKernel<uint, decimal>), NumericWindowModes, AggregateEmptyResultBehavior.Null)]
    public decimal? Avg(uint? value, [AggregateParent] int parent = 0) => AggregateDeclaration<decimal?>();

    [AggregateFunction(
        typeof(AverageKernel<long, decimal>),
        Inline = true,
        EmptyResultBehavior = AggregateEmptyResultBehavior.Null
    )]
    [WindowFunction(typeof(AverageKernel<long, decimal>), NumericWindowModes, AggregateEmptyResultBehavior.Null)]
    public decimal? Avg(long? value, [AggregateParent] int parent = 0) => AggregateDeclaration<decimal?>();

    [AggregateFunction(
        typeof(AverageKernel<ulong, decimal>),
        Inline = true,
        EmptyResultBehavior = AggregateEmptyResultBehavior.Null
    )]
    [WindowFunction(typeof(AverageKernel<ulong, decimal>), NumericWindowModes, AggregateEmptyResultBehavior.Null)]
    public decimal? Avg(ulong? value, [AggregateParent] int parent = 0) => AggregateDeclaration<decimal?>();

    [AggregateFunction(
        typeof(AvgAggregateKernel<float>),
        Inline = true,
        EmptyResultBehavior = AggregateEmptyResultBehavior.Null
    )]
    [WindowFunction(typeof(AvgAggregateKernel<float>), NumericWindowModes, AggregateEmptyResultBehavior.Null)]
    public float? Avg(float? value, [AggregateParent] int parent = 0) => AggregateDeclaration<float?>();

    [AggregateFunction(
        typeof(AvgAggregateKernel<double>),
        Inline = true,
        EmptyResultBehavior = AggregateEmptyResultBehavior.Null
    )]
    [WindowFunction(typeof(AvgAggregateKernel<double>), NumericWindowModes, AggregateEmptyResultBehavior.Null)]
    public double? Avg(double? value, [AggregateParent] int parent = 0) => AggregateDeclaration<double?>();

    [OrderedAggregateFunction(typeof(AvgAggregateKernel<decimal>))]
    [WindowFunction(typeof(AvgAggregateKernel<decimal>), NumericWindowModes, AggregateEmptyResultBehavior.Null)]
    public decimal? Avg(decimal? value, [AggregateParent] int parent = 0) => AggregateDeclaration<decimal?>();

    /// <summary>Allows partitioned averaging. Floating-point rounding and overflow may differ from Avg.</summary>
    [AggregateFunction(
        typeof(AvgAggregateKernel<float>),
        ExecutionPermissions = FunctionExecutionPermissions.ReassociatedPartialMerge,
        Inline = true,
        EmptyResultBehavior = AggregateEmptyResultBehavior.Null
    )]
    public float? ParallelAvg(float? value, [AggregateParent] int parent = 0) => AggregateDeclaration<float?>();

    /// <summary>Allows partitioned averaging. Floating-point rounding and overflow may differ from Avg.</summary>
    [AggregateFunction(
        typeof(AvgAggregateKernel<double>),
        ExecutionPermissions = FunctionExecutionPermissions.ReassociatedPartialMerge,
        Inline = true,
        EmptyResultBehavior = AggregateEmptyResultBehavior.Null
    )]
    public double? ParallelAvg(double? value, [AggregateParent] int parent = 0) => AggregateDeclaration<double?>();
}
