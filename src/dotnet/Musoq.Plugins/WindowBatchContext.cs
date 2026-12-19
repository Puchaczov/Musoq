using System.Threading;

namespace Musoq.Plugins;

/// <summary>Engine-owned typed partition inputs, resolved frame bounds and destination storage.</summary>
public readonly ref struct WindowBatchContext<TInput, TResult>
{
    /// <summary>Creates a batch view over already allocated concrete buffers.</summary>
    public WindowBatchContext(
        ReadOnlySpan<TInput> values,
        ReadOnlySpan<int> indices,
        ReadOnlySpan<int> frameStarts,
        ReadOnlySpan<int> frameEnds,
        Span<TResult> results,
        CancellationToken cancellationToken = default
    )
    {
        Values = values;
        Indices = indices;
        FrameStarts = new WindowFramePositions(frameStarts);
        FrameEnds = new WindowFramePositions(frameEnds);
        Results = results;
        CancellationToken = cancellationToken;
    }

    private WindowBatchContext(
        ReadOnlySpan<TInput> values,
        ReadOnlySpan<int> indices,
        int? startOffset,
        int? endOffset,
        Span<TResult> results,
        CancellationToken cancellationToken
    )
    {
        Values = values;
        Indices = indices;
        FrameStarts = new WindowFramePositions(indices.Length, startOffset, true);
        FrameEnds = new WindowFramePositions(indices.Length, endOffset, false);
        Results = results;
        CancellationToken = cancellationToken;
    }

    /// <summary>
    /// Creates a positional frame with signed offsets from each row.
    /// A null start or end means the first or last row, respectively.
    /// </summary>
    public static WindowBatchContext<TInput, TResult> ForRows(
        ReadOnlySpan<TInput> values,
        ReadOnlySpan<int> indices,
        int? startOffset,
        int? endOffset,
        Span<TResult> results,
        CancellationToken cancellationToken = default
    ) => new(values, indices, startOffset, endOffset, results, cancellationToken);

    /// <summary>Gets values indexed by original row position.</summary>
    public ReadOnlySpan<TInput> Values { get; }

    /// <summary>Gets original row indices in partition order.</summary>
    public ReadOnlySpan<int> Indices { get; }

    /// <summary>Gets frame starts in ordered partition positions.</summary>
    public WindowFramePositions FrameStarts { get; }

    /// <summary>Gets inclusive frame ends in ordered partition positions.</summary>
    public WindowFramePositions FrameEnds { get; }

    /// <summary>Gets concrete result storage indexed by original row position.</summary>
    public Span<TResult> Results { get; }

    /// <summary>Gets the query cancellation token for cooperative batch execution.</summary>
    public CancellationToken CancellationToken { get; }
}
