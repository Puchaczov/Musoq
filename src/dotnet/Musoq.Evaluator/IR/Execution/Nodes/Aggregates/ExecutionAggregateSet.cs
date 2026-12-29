using System.Collections.Generic;
using System.Reflection;

namespace Musoq.Evaluator.IR.Execution;

public sealed record ExecutionAggregateSet : ExecutionNode
{
    public ExecutionAggregateSet(
        ExecutionVariable group,
        ExecutionCallableRef method,
        IReadOnlyList<ExecutionExpression> arguments,
        ExecutionExpression? filterPredicate,
        AggregateAccumulatorField accumulator,
        ExecutionExpression? accumulatorInput
    )
    {
        Group = group;
        Method = method;
        Arguments = ExecutionIrCollections.Freeze(arguments);
        FilterPredicate = filterPredicate;
        Accumulator = accumulator;
        AccumulatorInput = accumulatorInput;
    }

    // A partition starting with NaN can hide later extrema from a preceding nonempty group.
    internal bool RejectNaNExtremum =>
        (
            Accumulator.Kernel.UnderlyingResultType == typeof(float)
            || Accumulator.Kernel.UnderlyingResultType == typeof(double)
        ) && AggregateInlinePolicy.Resolve(Accumulator.Kernel) is AggregateInlineKind.Min or AggregateInlineKind.Max;

    internal bool RequiresDecimalMergeProof =>
        Accumulator.Kernel.UnderlyingResultType == typeof(decimal)
        && AggregateInlinePolicy.Resolve(Accumulator.Kernel) is AggregateInlineKind.Sum or AggregateInlineKind.Avg;

    public ExecutionVariable Group { get; init; }

    public ExecutionCallableRef Method { get; init; }

    public IReadOnlyList<ExecutionExpression> Arguments { get; init; }

    public ExecutionExpression? FilterPredicate { get; init; }

    public AggregateAccumulatorField Accumulator { get; init; }

    public ExecutionExpression? AccumulatorInput { get; init; }

    // The complete multiplicity of one successful equality lookup.
    internal ExecutionVariable? CountContribution { get; init; }

    internal ExecutionAggregateSet(
        ExecutionVariable group,
        MethodInfo method,
        IReadOnlyList<ExecutionExpression> arguments,
        AggregateAccumulatorField accumulator,
        ExecutionExpression? accumulatorInput
    )
        : this(group, ExecutionClrBindingFactory.FromClr(method), arguments, null, accumulator, accumulatorInput) { }

    internal ExecutionAggregateSet(
        ExecutionVariable group,
        MethodInfo method,
        IReadOnlyList<ExecutionExpression> arguments,
        ExecutionExpression? filterPredicate,
        AggregateAccumulatorField accumulator,
        ExecutionExpression? accumulatorInput
    )
        : this(
            group,
            ExecutionClrBindingFactory.FromClr(method),
            arguments,
            filterPredicate,
            accumulator,
            accumulatorInput
        ) { }
}
