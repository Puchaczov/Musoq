using System.Collections.Generic;
using System.Linq;
using Musoq.Evaluator.IR.Expressions;
using Musoq.Evaluator.IR.Physical;
using Musoq.Evaluator.IR.Physical.Nodes;
using Musoq.Plugins;
using Musoq.Schema.Optimization;

namespace Musoq.Evaluator.IR.Planning;

internal sealed partial class ParallelStrategyPlanner
{
    internal Dictionary<PhysicalNode, int> BinaryReads { get; } = new(ReferenceComparer<PhysicalNode>.Instance);

    private static bool IsCountAndSum(Type? first, Type? second) =>
        first == typeof(CountAllAggregateKernel) && second == typeof(SumAggregateKernel<long>)
        || second == typeof(CountAllAggregateKernel) && first == typeof(SumAggregateKernel<long>);

    internal PlanningDecision? AddBinaryRead(PhysicalNode node)
    {
        // Only a fused, single-consumer reduction lends its private batch to a serial fold.
        // Concurrent invocations authorize independent reads, never reuse or hoisting.
        if (
            node
                is not PhysicalSingleKeyAggregateNode
                {
                    GroupKey: Literal,
                    Bindings: [var first, var second],
                    Input: PhysicalNestedLoopApplyNode
                    {
                        Left: PhysicalSchemaScanNode scan,
                        Right: PhysicalInterpretSourceNode
                        {
                            FieldReader.Batch: { Expansion: not null } batch,
                            ReuseScalarReader: true,
                            Arguments: [MethodCall call]
                        }
                    } apply
                }
            || !IsCountAndSum(first.Kernel?.KernelType, second.Kernel?.KernelType)
            || compilationOptions.ParallelizationMode != ParallelizationMode.Full
            || compilationOptions.InstrumentationMode != QueryInstrumentationMode.Disabled
            || call.ReturnType != typeof(byte[])
            || call.Alias != scan.Alias
            || !call.Arguments.All(static argument => argument is Literal)
            || !sourcePermissions.Check(scan, SourceExecutionPermissions.ConcurrentRowProcessing).IsEligible
            || !ParallelFunctionPermissionPolicy.Check(call).IsEligible
        )
            return null;

        // Nested slots also retain a child reader per record. Bound the total private storage.
        var limit = batch.Fields.Any(field => field.Nested is not null && batch.Required.Contains(field.Name)) ? 3 : 4;
        var degree = Math.Min(limit, CompilationParallelism.ResolveMaxDegreeOfParallelism(compilationOptions));
        if (degree <= 1 || !BinaryReads.TryAdd(apply, degree))
            return null;
        return CreateParallelDecision(
            "OrderedBinaryRead",
            scan.Alias,
            "Enabled",
            PlanningConfidence.High,
            "Decode independent source rows with private readers and consume each batch in source order."
        );
    }
}
