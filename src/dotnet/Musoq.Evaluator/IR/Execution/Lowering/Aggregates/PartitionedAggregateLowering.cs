using Musoq.Evaluator.IR.Physical;

namespace Musoq.Evaluator.IR.Execution.Lowering.Aggregates;

internal static class PartitionedAggregateLowering
{
    internal static ExecutionForEach? Bind(
        ExecutionStrategyPlan strategies,
        PhysicalNode input,
        ExecutionSourceLoop loop,
        AggregateGroupShape shape
    )
    {
        if (
            loop is not ExecutionForEach { Source: ExecutionRowStream { Kind: ExecutionRowStreamKind.Chunks } } each
            || shape.CapturedFields.Count != 0
            || shape.RequiresParentLinks
        )
            return null;

        return strategies.GetPartitions(input) is { } strategy ? each with { PartitionedAggregate = strategy } : null;
    }
}
