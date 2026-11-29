namespace Musoq.Plugins;

/// <summary>Evaluates built-in distinct aggregates over captured integer frames of at most three rows.</summary>
public static class Int32DistinctWindowBatch
{
    internal const int MaximumFrameLength = 3;

    /// <summary>Computes the checked sum of distinct non-null values.</summary>
    public static bool TryEvaluate(in WindowBatchContext<int?, int?> context) => TryEvaluate(in context, Sum);

    /// <summary>Computes the decimal average of distinct non-null values.</summary>
    public static bool TryEvaluate(in WindowBatchContext<int?, decimal?> context) => TryEvaluate(in context, Average);

    /// <summary>Counts distinct non-null values.</summary>
    public static bool TryEvaluate(in WindowBatchContext<int?, long> context) =>
        TryEvaluate(in context, static values => values.Length);

    private static bool TryEvaluate<TResult>(
        in WindowBatchContext<int?, TResult> context,
        FrameAggregate<TResult> aggregate
    )
    {
        var lastPosition = context.Indices.Length - 1;
        for (var position = 0; position <= lastPosition; position++)
        {
            if ((position & 1023) == 0)
                context.CancellationToken.ThrowIfCancellationRequested();

            var start = Math.Max(0, context.FrameStarts[position]);
            var end = Math.Min(lastPosition, context.FrameEnds[position]);
            if (start <= end && end - start >= MaximumFrameLength)
                return false;
        }

        Span<int> distinct = stackalloc int[MaximumFrameLength];
        for (var position = 0; position <= lastPosition; position++)
        {
            if ((position & 1023) == 0)
                context.CancellationToken.ThrowIfCancellationRequested();

            var start = Math.Max(0, context.FrameStarts[position]);
            var end = Math.Min(lastPosition, context.FrameEnds[position]);
            var count = 0;
            for (var row = start; row <= end; row++)
            {
                if (context.Values[context.Indices[row]] is { } value && !distinct[..count].Contains(value))
                    distinct[count++] = value;
            }

            context.Results[context.Indices[position]] = aggregate(distinct[..count]);
        }

        return true;
    }

    private static int? Sum(ReadOnlySpan<int> values)
    {
        if (values.IsEmpty)
            return null;

        var sum = 0;
        foreach (var value in values)
            sum = checked(sum + value);

        return sum;
    }

    private static decimal? Average(ReadOnlySpan<int> values)
    {
        var state = default(AverageKernel<int, decimal>.State);
        foreach (var value in values)
            AverageKernel<int, decimal>.Set(ref state, value);

        return AverageKernel<int, decimal>.Get(in state);
    }

    private delegate TResult FrameAggregate<TResult>(ReadOnlySpan<int> values);
}
