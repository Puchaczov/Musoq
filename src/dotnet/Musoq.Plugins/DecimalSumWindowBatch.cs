using System.Buffers;

namespace Musoq.Plugins;

/// <summary>Evaluates eligible decimal sum frames with results equivalent to serial evaluation.</summary>
public static class DecimalSumWindowBatch
{
    private const int RepeatProbeCount = 8;

    /// <summary>Writes serial-equivalent results or returns false without publishing results.</summary>
    public static bool TryEvaluate(in WindowBatchContext<decimal?, decimal?> context)
    {
        var count = context.Indices.Length;
        var totals = ArrayPool<Int128>.Shared.Rent(count + 1);
        var values = ArrayPool<int>.Shared.Rent(count + 1);
        try
        {
            var scale = TryCreatePrefixes(in context, totals, values);
            if (scale.HasValue)
            {
                WriteFrames(in context, totals, values, scale.Value);
                return true;
            }
        }
        finally
        {
            ArrayPool<Int128>.Shared.Return(totals);
            ArrayPool<int>.Shared.Return(values);
        }

        return TryEvaluateRepeatedFrames(in context);
    }

    private static bool TryEvaluateRepeatedFrames(in WindowBatchContext<decimal?, decimal?> context)
    {
        if (!ProbeRepeatedFrames(in context))
            return false;

        var staged = ArrayPool<decimal?>.Shared.Rent(context.Indices.Length);
        try
        {
            AccumulateFrames(in context, staged);
            context.CancellationToken.ThrowIfCancellationRequested();
            for (var position = 0; position < context.Indices.Length; position++)
                context.Results[context.Indices[position]] = staged[position];

            return true;
        }
        catch (OverflowException)
        {
            return false;
        }
        finally
        {
            ArrayPool<decimal?>.Shared.Return(staged);
        }
    }

    private static bool ProbeRepeatedFrames(in WindowBatchContext<decimal?, decimal?> context)
    {
        var lastPosition = context.Indices.Length - 1;
        var stride = Math.Max(1, lastPosition / RepeatProbeCount);
        for (long position = 1; position <= lastPosition; position += stride)
        {
            var bounds = ResolveBounds(in context, (int)position);
            if (bounds.First <= bounds.Last && bounds == ResolveBounds(in context, (int)position - 1))
                return true;
        }

        return false;
    }

    private static void AccumulateFrames(in WindowBatchContext<decimal?, decimal?> context, Span<decimal?> staged)
    {
        var previous = new Bounds(1, 0);
        decimal? result = null;
        for (var position = 0; position < context.Indices.Length; position++)
        {
            if ((position & 1023) == 0)
                context.CancellationToken.ThrowIfCancellationRequested();

            var current = ResolveBounds(in context, position);
            if (current != previous)
            {
                var state = default(SumAggregateKernel<decimal>.State);
                for (var row = current.First; row <= current.Last; row++)
                {
                    if ((row & 1023) == 0)
                        context.CancellationToken.ThrowIfCancellationRequested();

                    SumAggregateKernel<decimal>.Set(ref state, context.Values[context.Indices[row]]);
                }

                result = SumAggregateKernel<decimal>.Get(in state);
                previous = current;
            }

            staged[position] = result;
        }
    }

    private static Bounds ResolveBounds(in WindowBatchContext<decimal?, decimal?> context, int position) =>
        new(
            Math.Max(0, context.FrameStarts[position]),
            Math.Min(context.Indices.Length - 1, context.FrameEnds[position])
        );

    private static byte? TryCreatePrefixes(
        in WindowBatchContext<decimal?, decimal?> context,
        Span<Int128> totals,
        Span<int> values
    )
    {
        byte scale = 0;
        var hasScale = false;
        totals[0] = 0;
        values[0] = 0;
        Span<int> bits = stackalloc int[4];
        for (var position = 0; position < context.Indices.Length; position++)
        {
            if ((position & 1023) == 0)
                context.CancellationToken.ThrowIfCancellationRequested();

            var value = context.Values[context.Indices[position]];
            var coefficient = 0L;
            if (value.HasValue)
            {
                decimal.GetBits(value.GetValueOrDefault(), bits);
                var currentScale = (byte)((uint)bits[3] >> 16);
                if (bits[3] < 0 || bits[2] != 0 || (uint)bits[1] > int.MaxValue || hasScale && currentScale != scale)
                    return null;
                scale = currentScale;
                hasScale = true;
                coefficient = ((long)(uint)bits[1] << 32) | (uint)bits[0];
            }
            totals[position + 1] = totals[position] + coefficient;
            values[position + 1] = values[position] + (value.HasValue ? 1 : 0);
        }
        return scale;
    }

    private static void WriteFrames(
        in WindowBatchContext<decimal?, decimal?> context,
        ReadOnlySpan<Int128> totals,
        ReadOnlySpan<int> values,
        byte scale
    )
    {
        for (var position = 0; position < context.Indices.Length; position++)
        {
            if ((position & 1023) == 0)
                context.CancellationToken.ThrowIfCancellationRequested();

            var first = Math.Max(0, context.FrameStarts[position]);
            var last = Math.Min(context.Indices.Length - 1, context.FrameEnds[position]);
            decimal? result = null;
            if (first <= last && values[last + 1] != values[first])
            {
                var coefficient = totals[last + 1] - totals[first];
                result = new decimal(
                    unchecked((int)(uint)coefficient),
                    unchecked((int)(uint)(coefficient >> 32)),
                    unchecked((int)(uint)(coefficient >> 64)),
                    false,
                    scale
                );
            }
            context.Results[context.Indices[position]] = result;
        }
    }

    private readonly record struct Bounds(int First, int Last);
}
