using System.Linq;
using Musoq.Evaluator.IR.Bindings;
using Musoq.Evaluator.IR.Expressions;
using Musoq.Evaluator.IR.Physical;
using Musoq.Evaluator.IR.Physical.Nodes;
using Musoq.Plugins;
using Musoq.Schema;
using Musoq.Schema.Optimization;

namespace Musoq.Evaluator.IR.Planning;

internal sealed record PartitionedAggregateStrategy(
    string SourceId,
    int Degree,
    bool ProviderOwned,
    long GroupBytes,
    bool ReusePartialGroups,
    bool OrderedDouble,
    IndexedIntegralSumPlan? IndexedSum = null
);

internal sealed partial class ParallelStrategyPlanner
{
    internal System.Collections.Generic.Dictionary<PhysicalNode, PartitionedAggregateStrategy> Partitions { get; } =
        new(ReferenceComparer<PhysicalNode>.Instance);

    public PlanningDecision? AddPartitionedAggregate(PhysicalNode node)
    {
        if (Partitions.ContainsKey(node) || compilationOptions.ParallelizationMode != ParallelizationMode.Full)
            return null;

        return node switch
        {
            PhysicalAggregateOnlyNode { Input: PhysicalSchemaScanNode scan } global => PlanPartitions(
                node,
                scan,
                [],
                global.Bindings
            ),
            PhysicalSingleKeyAggregateNode { Input: PhysicalSchemaScanNode scan, GroupKey: Literal } global =>
                PlanPartitions(node, scan, [], global.Bindings),
            PhysicalSingleKeyAggregateNode
            {
                Input: PhysicalSchemaScanNode scan,
                InitializeConstantGroup: false
            } single => PlanPartitions(node, scan, [single.GroupKey], single.Bindings),
            PhysicalValueTupleAggregateNode
            {
                Input: PhysicalSchemaScanNode scan,
                InitializeConstantGroup: false
            } tuple => PlanPartitions(node, scan, tuple.GroupKeys, tuple.Bindings),
            _ => null,
        };
    }

    private PlanningDecision? PlanPartitions(
        PhysicalNode node,
        PhysicalSchemaScanNode scan,
        IrExpression[] keys,
        AggregateBinding[] bindings
    )
    {
        if (scan.SourceContextId is null || bindings.Length == 0)
            return null;

        var provider = sourcePermissions.Check(scan, SourceExecutionPermissions.OrderedPartitions).IsEligible;
        if (!provider && !sourcePermissions.Check(scan, SourceExecutionPermissions.ConcurrentRowProcessing).IsEligible)
            return null;

        // Preserve the existing single-key count path and whole-stream cardinality shortcuts.
        if (!provider && keys.Length == 1 && ParallelAggregatePermissionPolicy.Check(bindings).IsEligible)
            return null;
        if (
            keys.Length == 0
            && bindings.All(b => b.Kernel is { } k && AggregateInlinePolicy.Resolve(k) == AggregateInlineKind.CountAll)
        )
            return null;

        var degree = CompilationParallelism.ResolveMaxDegreeOfParallelism(compilationOptions);
        if (degree <= 1 || compilationOptions.InstrumentationMode == QueryInstrumentationMode.Full)
            return null;
        if (provider && IndexedIntegralSumPlan.Match(keys, bindings) is { } indexed)
        {
            Partitions.Add(node, new(scan.SourceContextId, degree, true, 0, false, false, indexed));
            return CreateParallelDecision(
                "PartitionedAggregate",
                node.GetType().Name,
                "Enabled",
                PlanningConfidence.High,
                "Project bounded integer keys in workers and apply checked sums in source order."
            );
        }
        var orderedDouble = provider && CanFoldOrderedDouble(scan, keys, bindings);
        if (!keys.All(IsPartitionKey) || (!orderedDouble && !bindings.All(IsPartitionAggregate)))
            return null;

        // Include table growth, insertion-order entries, typed keys, group objects and accumulator fields.
        var groupBytes = 512L + 256L * keys.Length + 64L * bindings.Length;
        Partitions.Add(
            node,
            new(scan.SourceContextId, degree, provider, groupBytes, ReusePartialGroups: keys.Length > 0, orderedDouble)
        );
        return CreateParallelDecision(
            "PartitionedAggregate",
            node.GetType().Name,
            "Enabled",
            PlanningConfidence.High,
            (orderedDouble, provider) switch
            {
                (true, _) => "Group stable double values in workers and fold each key in source order.",
                (_, true) => "The source can supply ordered typed partitions.",
                _ => "Stable typed chunks permit ordered partial aggregation.",
            }
        );
    }

    private static bool CanFoldOrderedDouble(
        PhysicalSchemaScanNode scan,
        IrExpression[] keys,
        AggregateBinding[] bindings
    )
    {
        if (keys.Length == 0 || scan.SourceTransferStrategy is not { Mode: SourceTransferMode.QueryScopedRows })
            return false;

        // A single stream of present values can feed every ordered total and its
        // companion aggregates. Count(*) also needs the number of skipped nulls.
        ColumnRef? input = null;
        var orderedTotal = false;
        foreach (var binding in bindings)
        {
            if (binding is not { FilterPredicate: null, ParentDepth: 0, Kernel: { } kernel })
                return false;
            var kind = AggregateInlinePolicy.Resolve(kernel);
            if (kind == AggregateInlineKind.CountAll && IsPartitionAggregate(binding))
                continue;
            if (
                binding.SetArguments is not [Literal, ColumnRef { Stability: ColumnStability.Stable } field]
                || (Nullable.GetUnderlyingType(field.ReturnType) ?? field.ReturnType) != typeof(double)
                || (input is not null && input != field)
            )
                return false;
            input = field;

            if (kind is AggregateInlineKind.Avg or AggregateInlineKind.Sum)
            {
                if (
                    kernel.UnderlyingResultType != typeof(double)
                    || (kernel.ExecutionPermissions & FunctionExecutionPermissions.ReassociatedPartialMerge) != 0
                )
                    return false;
                orderedTotal = true;
            }
            else if (
                kind is not (AggregateInlineKind.Min or AggregateInlineKind.Max or AggregateInlineKind.CountNullable)
                || !IsPartitionAggregate(binding)
            )
                return false;
        }
        return orderedTotal;
    }

    private static bool IsPartitionKey(IrExpression expression)
    {
        if (expression is not ColumnRef { Stability: ColumnStability.Stable } column)
            return false;
        var type = Nullable.GetUnderlyingType(column.ReturnType) ?? column.ReturnType;
        return type == typeof(string)
            || type == typeof(decimal)
            || type == typeof(bool)
            || type == typeof(Guid)
            || type == typeof(DateTime)
            || type == typeof(DateTimeOffset)
            || type == typeof(DateOnly)
            || type == typeof(TimeOnly)
            || type == typeof(TimeSpan)
            || type == typeof(byte)
            || type == typeof(sbyte)
            || type == typeof(short)
            || type == typeof(ushort)
            || type == typeof(int)
            || type == typeof(uint)
            || type == typeof(long)
            || type == typeof(ulong);
    }

    private static bool IsOrderedNumericKernel(AggregateKernelDescriptor kernel)
    {
        // An Int32 or UInt32 multiplied by any positive Int64 row count fits in a decimal sum.
        if (kernel.UnderlyingResultType == typeof(decimal))
        {
            return AggregateInlinePolicy.Resolve(kernel)
                    is AggregateInlineKind.Sum
                        or AggregateInlineKind.Avg
                        or AggregateInlineKind.Min
                        or AggregateInlineKind.Max
                || kernel.KernelType == typeof(AverageKernel<byte, decimal>)
                || kernel.KernelType == typeof(AverageKernel<sbyte, decimal>)
                || kernel.KernelType == typeof(AverageKernel<ushort, decimal>)
                || kernel.KernelType == typeof(AverageKernel<short, decimal>)
                || kernel.KernelType == typeof(AverageKernel<uint, decimal>)
                || kernel.KernelType == typeof(AverageKernel<int, decimal>);
        }
        var type = kernel.UnderlyingResultType;
        return AggregateInlinePolicy.Resolve(kernel) is AggregateInlineKind.Min or AggregateInlineKind.Max
            && (
                type == typeof(float)
                || type == typeof(double)
                || type == typeof(byte)
                || type == typeof(sbyte)
                || type == typeof(short)
                || type == typeof(ushort)
                || type == typeof(int)
                || type == typeof(uint)
                || type == typeof(long)
                || type == typeof(ulong)
            );
    }

    private static bool IsPartitionAggregate(AggregateBinding binding)
    {
        if (binding is not { FilterPredicate: null, ParentDepth: 0, Kernel: { SupportsMerge: true } kernel })
            return false;
        if (
            !binding.SetArguments.All(static argument =>
                argument is ColumnRef { Stability: ColumnStability.Stable } or Literal or WildcardLiteral
            )
        )
            return false;
        if ((kernel.ExecutionPermissions & FunctionExecutionPermissions.ReassociatedPartialMerge) != 0)
            return (kernel.UnderlyingResultType == typeof(float) || kernel.UnderlyingResultType == typeof(double))
                && AggregateInlinePolicy.Resolve(kernel) is AggregateInlineKind.Sum or AggregateInlineKind.Avg;
        if ((kernel.ExecutionPermissions & FunctionExecutionPermissions.OrderedPartialMerge) != 0)
            return IsOrderedNumericKernel(kernel);
        return AggregateInlinePolicy.Resolve(kernel)
                is AggregateInlineKind.CountAll
                    or AggregateInlineKind.CountNullable
                    or AggregateInlineKind.CountReference
            && ParallelAggregatePermissionPolicy.Check([binding]).IsEligible;
    }
}
