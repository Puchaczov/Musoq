using System.Collections.Generic;
using System.Threading.Tasks;
using Musoq.Schema.DataSources;

namespace Musoq.Runtime;

/// <summary>
///     Low-overhead helpers used by generated execution code at source boundaries.
/// </summary>
public static class QueryProgressRuntime
{
    public static async IAsyncEnumerable<IReadOnlyList<T>> ReadChunksAsync<T>(
        RowSource<T> source,
        QueryRunContext context,
        string id
    )
    {
        var reporter = context.CreateProgressSource(id);
        var token = context.CancellationToken;
        try
        {
            token.ThrowIfCancellationRequested();
            if (source is IAsyncRowSource<T> native)
            {
                await foreach (var chunk in native.ChunksAsync.WithCancellation(token).ConfigureAwait(false))
                {
                    token.ThrowIfCancellationRequested();
                    reporter?.Add(chunk.Count);
                    yield return chunk;
                }
            }
            else
            {
                foreach (var chunk in source.Chunks)
                {
                    token.ThrowIfCancellationRequested();
                    reporter?.Add(chunk.Count);
                    yield return chunk;
                }
            }
        }
        finally
        {
            reporter?.Flush();
        }
    }

    public static IEnumerable<IReadOnlyList<T>> WrapChunks<T>(
        IEnumerable<IReadOnlyList<T>> chunks,
        QueryRunContext context,
        string sourceContextId
    )
    {
        ArgumentNullException.ThrowIfNull(chunks);
        ArgumentNullException.ThrowIfNull(context);
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceContextId);

        return context.CreateProgressChunks(chunks, sourceContextId);
    }
}
