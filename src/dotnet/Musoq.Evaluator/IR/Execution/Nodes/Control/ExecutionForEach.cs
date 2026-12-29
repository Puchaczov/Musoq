using Musoq.Evaluator.IR.Expressions;
using Musoq.Evaluator.IR.Planning;

namespace Musoq.Evaluator.IR.Execution;

internal sealed record ExecutionHashReservation(ExecutionVariable Hash, StreamedHashSizing Sizing)
{
    internal static ExecutionSourceLoop Bind(
        ExecutionSourceLoop loop,
        ExecutionVariable hash,
        StreamedHashSizing? sizing
    ) =>
        sizing != null && loop is ExecutionForEach each && ExecutionRowStreams.IsChunked(each.Source)
            ? each with
            {
                HashReservation = new ExecutionHashReservation(hash, sizing),
            }
            : loop;
}

public sealed record ExecutionForEach(ExecutionVariable Item, ExecutionExpression Source, ExecutionBlock Body)
    : ExecutionSourceLoop(Item, Source, Body)
{
    internal PartitionedAggregateStrategy? PartitionedAggregate { get; init; }

    internal IndexedSumProjection? IndexedSum { get; init; }

    // Derive this from the final loop body so that local extraction cannot leave stale bindings.
    internal SharedNumericUpdates? SharedUpdates => SharedNumericUpdates.FromLoop(this);

    internal ExecutionWindowStream? Windows { get; init; }

    internal ExecutionProbeFilter? ProbeFilter { get; init; }

    internal ExecutionHashReservation? HashReservation { get; init; }

    internal int BinaryReadDegree { get; init; }

    internal bool OfferExactCount { get; init; }

    internal bool UseOffsetSums { get; init; }

    internal OffsetSumReduction? OffsetSums =>
        UseOffsetSums && PartitionedAggregate == null && Windows == null ? OffsetSumReduction.Match(this) : null;

    internal bool UsesCardinality { get; init; }

    internal bool RepeatsHashMatches { get; init; }

    internal bool IsCountedLoop => UsesCardinality || RepeatsHashMatches;

    internal GlobalCountReduction? GlobalCount => Windows is null ? GlobalCountReduction.Match(Body) : null;

    // Only a leading unconditional SKIP can consume input without evaluating the row.
    internal ExecutionVariable? LeadingSkipCounter
    {
        get
        {
            if (
                Windows is not null
                || Body.Nodes
                    is not [ExecutionIf { Body.Nodes: [ExecutionAssign decrement, ExecutionContinue] } branch, ..]
            )
                return null;
            var counter = decrement.Variable;
            return
                counter.Type.StableId == "primitive:int32"
                && MatchesCounterOperation(branch.Condition, BinaryOpKind.GreaterThan, counter, 0)
                && MatchesCounterOperation(decrement.Value, BinaryOpKind.Subtract, counter, 1)
                ? counter
                : null;
        }
    }

    private static bool MatchesCounterOperation(
        ExecutionExpression expression,
        BinaryOpKind kind,
        ExecutionVariable counter,
        int constant
    )
    {
        return expression
                is ExecutionBinary
                {
                    Left: ExecutionVariableRead read,
                    Right: ExecutionLiteral
                    {
                        Value: { Kind: ExecutionConstantKind.SignedInteger, SignedInteger: var value }
                    }
                } binary
            && binary.Kind == kind
            && read.Variable == counter
            && value == constant;
    }
}
