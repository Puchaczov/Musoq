using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;
using Musoq.Schema.Exceptions;

namespace Musoq.Schema.DataSources;

public static partial class DataSourceLifecycle
{
    private static RowSource<T> GuardSource<T>(
        RowSource<T> source,
        string schema,
        string name,
        string alias,
        string id
    ) =>
        source is IAsyncRowSource<T> asyncSource
            ? new AsyncLifecycleRowSource<T>(source, asyncSource, schema, name, alias, id)
            : new LifecycleRowSource<T>(source, schema, name, alias, id);

    private sealed class AsyncLifecycleRowSource<T>(
        RowSource<T> inner,
        IAsyncRowSource<T> asyncSource,
        string schema,
        string name,
        string alias,
        string id
    ) : LifecycleRowSource<T>(inner, schema, name, alias, id), IAsyncRowSource<T>
    {
        public IAsyncEnumerable<IReadOnlyList<T>> ChunksAsync => GetChunksAsync(asyncSource);
    }

    private static async IAsyncEnumerable<IReadOnlyList<T>> ReadAsync<T>(
        IAsyncRowSource<T> source,
        string schema,
        string name,
        string alias,
        string id,
        [EnumeratorCancellation] CancellationToken token = default
    )
    {
        IAsyncEnumerator<IReadOnlyList<T>>? reader = null;
        Exception? primary = null;
        try
        {
            while (true)
            {
                IReadOnlyList<T> chunk;
                try
                {
                    token.ThrowIfCancellationRequested();
                    reader ??= source.ChunksAsync.GetAsyncEnumerator(token);
                    if (!await reader.MoveNextAsync().ConfigureAwait(false))
                        break;
                    chunk = reader.Current ?? throw new InvalidOperationException("The source returned a null chunk.");
                }
                catch (Exception error)
                {
                    primary = error;
                    if (error is OperationCanceledException or DataSourceLifecycleException)
                        throw;
                    var failure = DataSourceLifecycleException.ForRead(schema, name, alias, id, error);
                    primary = failure;
                    throw failure;
                }
                yield return chunk;
            }
        }
        finally
        {
            if (reader != null)
            {
                try
                {
                    await reader.DisposeAsync().ConfigureAwait(false);
                }
                catch (Exception cleanup)
                {
                    if (primary is DataSourceLifecycleException failure)
                        failure.AttachRelatedFailure(cleanup);
                    else if (primary != null)
                        primary.Data["AsyncSource.Dispose"] = cleanup;
                    else if (cleanup is OperationCanceledException or DataSourceLifecycleException)
                        throw;
                    else
                        throw DataSourceLifecycleException.ForCleanup(schema, name, alias, id, cleanup);
                }
            }
        }
    }
}
