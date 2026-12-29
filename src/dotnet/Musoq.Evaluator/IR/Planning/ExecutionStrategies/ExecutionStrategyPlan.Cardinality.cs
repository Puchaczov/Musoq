using System.Collections.Generic;
using Musoq.Evaluator.IR.Physical;
using Musoq.Evaluator.IR.Planning.Cardinality;

namespace Musoq.Evaluator.IR.Planning;

internal sealed record StreamedHashSizing(int SampleRows, int MinimumChunkRows, int MaximumKeys);

internal sealed partial class ExecutionStrategyPlan
{
    // Sample the current chunk only while it can at least double the observed
    // key count. Let the dictionary grow normally beyond the initial reserve.
    private static readonly StreamedHashSizing InitialHashSizing = new(64, 128, 8192);

    internal StreamedHashSizing? SelectStreamedHashSizing(PhysicalNode build) =>
        TryResolveCardinalityCapacity(build, out _) ? null : InitialHashSizing;

    public ExecutionStrategyPlan WithCardinalityFacts(IReadOnlyList<CardinalityFact> facts)
    {
        return new ExecutionStrategyPlan(
            identityMap,
            parallelAggregateCandidateIds,
            parallelFilterProjectCandidateIds,
            parallelCteLevels,
            cteStrategies,
            cteSidecarIndexPlans,
            cteSidecarConsumersByJoinId,
            setOperationStrategies,
            sourceBoundaryStrategies,
            rowWidthPruningPlans,
            facts,
            partitions,
            exactCounts,
            binaryReads
        );
    }

    public bool TryResolveCardinalityCapacity(PhysicalNode node, out int capacity)
    {
        if (
            CardinalityFactAdvisor.TryResolveHighConfidenceCapacity(
                cardinalityFacts,
                node,
                out var resolvedCapacity,
                out _
            )
        )
        {
            capacity = resolvedCapacity;
            return true;
        }

        capacity = 0;
        return false;
    }
}
