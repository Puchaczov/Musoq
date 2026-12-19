using System.Collections.Generic;
using Musoq.Evaluator.IR.Bindings;

namespace Musoq.Evaluator.IR.Execution;

internal sealed record ExecutionWindowStep(
    ExecutionVariable Result,
    StreamingWindow Operation,
    ExecutionExpression? Value
)
{
    internal string? CaptureOwner { get; init; }
    internal string? BufferOwner { get; init; }
}

internal sealed class ExecutionWindowStream
{
    internal ExecutionWindowStream(ExecutionExpression? partition, IReadOnlyList<ExecutionWindowStep> steps)
    {
        Partition = partition;
        var inputs = new List<ExecutionExpression>();
        if (partition is not null)
            inputs.Add(partition);
        var captures = new Dictionary<ExecutionExpression, string>();
        var buffers = new Dictionary<(ExecutionExpression, int), string>();
        var planned = new ExecutionWindowStep[steps.Count];
        for (var index = 0; index < steps.Count; index++)
        {
            var step = steps[index];
            if (step.Value is { } value)
            {
                if (captures.TryAdd(value, step.Result.Name))
                    inputs.Add(value);
                string? buffer = null;
                if (step.Operation.Lookback is { } distance)
                {
                    buffers.TryAdd((value, distance), step.Result.Name);
                    buffer = buffers[(value, distance)];
                }
                step = step with { CaptureOwner = captures[value], BufferOwner = buffer };
            }
            planned[index] = step;
        }
        Steps = Array.AsReadOnly(planned);
        Inputs = inputs.AsReadOnly();
    }

    internal ExecutionExpression? Partition { get; }
    internal IReadOnlyList<ExecutionWindowStep> Steps { get; }
    internal IReadOnlyList<ExecutionExpression> Inputs { get; }
}
