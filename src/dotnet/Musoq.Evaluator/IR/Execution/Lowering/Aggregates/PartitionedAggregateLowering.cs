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

        if (strategies.OffersExactCount(input) && each.GlobalCount is { Predicate: null })
            return each with { OfferExactCount = true };

        if (strategies.GetPartitions(input) is not { } strategy)
            return null;
        var bound = each with { PartitionedAggregate = strategy };
        if (strategy.IndexedSum is { } indexed)
            return IndexedSumInput.Resolve(bound) is null
                ? null
                : bound with
                {
                    IndexedSum = new(indexed.Modulus, ExecutionIrCollections.Freeze(indexed.Divisors)),
                };
        return strategy.OrderedDouble && bound.SharedUpdates is null ? null : bound;
    }
}
