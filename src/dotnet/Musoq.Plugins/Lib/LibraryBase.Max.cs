using Musoq.Plugins.Attributes;

namespace Musoq.Plugins;

public partial class LibraryBase
{
#pragma warning disable CS1591

    [OrderedAggregateFunction(typeof(MaxAggregateKernel<byte>))]
    [WindowFunction(
        typeof(MaxAggregateKernel<byte>),
        NumericWindowModes | WindowEvaluationModes.Batch,
        AggregateEmptyResultBehavior.Null,
        BatchKernelType = typeof(MaxWindowBatch<byte>)
    )]
    public byte? Max(byte? value, [AggregateParent] int parent = 0) => AggregateDeclaration<byte?>();

    [OrderedAggregateFunction(typeof(MaxAggregateKernel<sbyte>))]
    [WindowFunction(
        typeof(MaxAggregateKernel<sbyte>),
        NumericWindowModes | WindowEvaluationModes.Batch,
        AggregateEmptyResultBehavior.Null,
        BatchKernelType = typeof(MaxWindowBatch<sbyte>)
    )]
    public sbyte? Max(sbyte? value, [AggregateParent] int parent = 0) => AggregateDeclaration<sbyte?>();

    [OrderedAggregateFunction(typeof(MaxAggregateKernel<short>))]
    [WindowFunction(
        typeof(MaxAggregateKernel<short>),
        NumericWindowModes | WindowEvaluationModes.Batch,
        AggregateEmptyResultBehavior.Null,
        BatchKernelType = typeof(MaxWindowBatch<short>)
    )]
    public short? Max(short? value, [AggregateParent] int parent = 0) => AggregateDeclaration<short?>();

    [OrderedAggregateFunction(typeof(MaxAggregateKernel<ushort>))]
    [WindowFunction(
        typeof(MaxAggregateKernel<ushort>),
        NumericWindowModes | WindowEvaluationModes.Batch,
        AggregateEmptyResultBehavior.Null,
        BatchKernelType = typeof(MaxWindowBatch<ushort>)
    )]
    public ushort? Max(ushort? value, [AggregateParent] int parent = 0) => AggregateDeclaration<ushort?>();

    [OrderedAggregateFunction(typeof(MaxAggregateKernel<int>))]
    [WindowFunction(
        typeof(MaxAggregateKernel<int>),
        NumericWindowModes | WindowEvaluationModes.Batch,
        AggregateEmptyResultBehavior.Null,
        BatchKernelType = typeof(MaxWindowBatch<int>)
    )]
    public int? Max(int? value, [AggregateParent] int parent = 0) => AggregateDeclaration<int?>();

    [OrderedAggregateFunction(typeof(MaxAggregateKernel<uint>))]
    [WindowFunction(
        typeof(MaxAggregateKernel<uint>),
        NumericWindowModes | WindowEvaluationModes.Batch,
        AggregateEmptyResultBehavior.Null,
        BatchKernelType = typeof(MaxWindowBatch<uint>)
    )]
    public uint? Max(uint? value, [AggregateParent] int parent = 0) => AggregateDeclaration<uint?>();

    [OrderedAggregateFunction(typeof(MaxAggregateKernel<long>))]
    [WindowFunction(
        typeof(MaxAggregateKernel<long>),
        NumericWindowModes | WindowEvaluationModes.Batch,
        AggregateEmptyResultBehavior.Null,
        BatchKernelType = typeof(MaxWindowBatch<long>)
    )]
    public long? Max(long? value, [AggregateParent] int parent = 0) => AggregateDeclaration<long?>();

    [OrderedAggregateFunction(typeof(MaxAggregateKernel<ulong>))]
    [WindowFunction(
        typeof(MaxAggregateKernel<ulong>),
        NumericWindowModes | WindowEvaluationModes.Batch,
        AggregateEmptyResultBehavior.Null,
        BatchKernelType = typeof(MaxWindowBatch<ulong>)
    )]
    public ulong? Max(ulong? value, [AggregateParent] int parent = 0) => AggregateDeclaration<ulong?>();

    [OrderedAggregateFunction(typeof(MaxAggregateKernel<float>))]
    [WindowFunction(
        typeof(MaxAggregateKernel<float>),
        NumericWindowModes | WindowEvaluationModes.Batch,
        AggregateEmptyResultBehavior.Null,
        BatchKernelType = typeof(MaxWindowBatch<float>)
    )]
    public float? Max(float? value, [AggregateParent] int parent = 0) => AggregateDeclaration<float?>();

    [OrderedAggregateFunction(typeof(MaxAggregateKernel<double>))]
    [WindowFunction(
        typeof(MaxAggregateKernel<double>),
        NumericWindowModes | WindowEvaluationModes.Batch,
        AggregateEmptyResultBehavior.Null,
        BatchKernelType = typeof(MaxWindowBatch<double>)
    )]
    public double? Max(double? value, [AggregateParent] int parent = 0) => AggregateDeclaration<double?>();

    [OrderedAggregateFunction(typeof(MaxAggregateKernel<decimal>))]
    [WindowFunction(
        typeof(MaxAggregateKernel<decimal>),
        NumericWindowModes | WindowEvaluationModes.Batch,
        AggregateEmptyResultBehavior.Null,
        BatchKernelType = typeof(MaxWindowBatch<decimal>)
    )]
    public decimal? Max(decimal? value, [AggregateParent] int parent = 0) => AggregateDeclaration<decimal?>();

    [AggregateFunction(
        typeof(MaxStringAggregateKernel),
        Inline = true,
        ExecutionPermissions = FunctionExecutionPermissions.ConcurrentInvocations
            | FunctionExecutionPermissions.IndependentGroups
            | FunctionExecutionPermissions.EquivalentPartialMerge,
        EmptyResultBehavior = AggregateEmptyResultBehavior.Null
    )]
    [WindowFunction(typeof(MaxStringAggregateKernel), NumericWindowModes, AggregateEmptyResultBehavior.Null)]
    public string? Max(string? value, [AggregateParent] int parent = 0) => AggregateDeclaration<string?>();
}
