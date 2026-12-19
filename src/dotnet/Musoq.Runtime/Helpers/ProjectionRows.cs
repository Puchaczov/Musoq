using System.Collections.Generic;
using System.Runtime.ExceptionServices;
using System.Threading;
using System.Threading.Tasks;
using Musoq.Schema.DataSources;

namespace Musoq.Runtime.Helpers;

internal static class ProjectionRows
{
    private const int CancellationCheckMask = 1023;
    private const int TargetRowsPerWorker = 512;
    private const int ChunkParallelMinimumSourceRows = 4_096;
    private const int LargeChunkRows = ChunkParallelMinimumSourceRows / 2;

    public static IEnumerable<TOut> ProjectSerial<TSource, TOut>(
        IEnumerable<TSource> rows,
        Func<TSource, bool> predicate,
        Func<TSource, TOut> project,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(rows);
        ArgumentNullException.ThrowIfNull(predicate);
        ArgumentNullException.ThrowIfNull(project);

        var index = 0;
        foreach (var row in rows)
        {
            if (cancellationToken.CanBeCanceled && (index++ & CancellationCheckMask) == 0)
                cancellationToken.ThrowIfCancellationRequested();

            if (predicate(row))
                yield return project(row);
        }
    }

    public static TShard[] ProjectParallel<TSource, TOut, TShard>(
        IReadOnlyList<TSource> rows,
        int maxDegreeOfParallelism,
        Func<TSource, bool> predicate,
        Func<TSource, TOut> project,
        Func<TOut, bool>? includeProjected,
        Func<TOut[], int, TShard> publishShard,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(rows);
        ArgumentNullException.ThrowIfNull(predicate);
        ArgumentNullException.ThrowIfNull(project);
        ArgumentNullException.ThrowIfNull(publishShard);
        if (rows.Count == 0)
            return [];

        var workerCount = ResolveWorkerCount(rows.Count, maxDegreeOfParallelism);
        var shards = new TShard[workerCount];
        if (workerCount == 1)
        {
            shards[0] = ProjectShard(
                rows,
                0,
                rows.Count,
                predicate,
                project,
                includeProjected,
                publishShard,
                cancellationToken
            );
            return shards;
        }

        var options = new ParallelOptions
        {
            CancellationToken = cancellationToken,
            MaxDegreeOfParallelism = workerCount,
        };

        Parallel.For(
            0,
            workerCount,
            options,
            shardIndex =>
            {
                var start = rows.Count * shardIndex / workerCount;
                var end = rows.Count * (shardIndex + 1) / workerCount;
                shards[shardIndex] = ProjectShard(
                    rows,
                    start,
                    end,
                    predicate,
                    project,
                    includeProjected,
                    publishShard,
                    cancellationToken
                );
            }
        );

        return shards;
    }

    public static IEnumerable<TOut> ProjectChunksParallel<TSource, TOut>(
        IEnumerable<IReadOnlyList<TSource>> chunks,
        int maxDegreeOfParallelism,
        Func<TSource, bool> predicate,
        Func<TSource, TOut> project,
        Func<TOut, bool>? includeProjected,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(chunks);
        ArgumentNullException.ThrowIfNull(predicate);
        ArgumentNullException.ThrowIfNull(project);

        var workerCount = Math.Max(1, maxDegreeOfParallelism);
        // An iterator may reuse its storage as soon as the reader advances.
        return
            workerCount == 1
            || chunks is not (IReadOnlyList<TSource>[] or IRetainedSourceChunks { RetainsSuppliedChunks: true })
            ? ProjectChunksSerialCore(chunks, predicate, project, includeProjected, cancellationToken)
            : ProjectChunksParallelCore(chunks, workerCount, predicate, project, includeProjected, cancellationToken);
    }

    private static int ResolveWorkerCount(int rowCount, int maxDegreeOfParallelism)
    {
        var maxWorkers = Math.Min(Math.Max(1, maxDegreeOfParallelism), rowCount);
        var rowLimitedWorkers = Math.Max(1, (rowCount + TargetRowsPerWorker - 1) / TargetRowsPerWorker);

        return Math.Min(maxWorkers, rowLimitedWorkers);
    }

    private static IEnumerable<TOut> ProjectChunksParallelCore<TSource, TOut>(
        IEnumerable<IReadOnlyList<TSource>> chunks,
        int workerCount,
        Func<TSource, bool> predicate,
        Func<TSource, TOut> project,
        Func<TOut, bool>? includeProjected,
        CancellationToken cancellationToken
    )
    {
        using var chunkEnumerator = chunks.GetEnumerator();
        IReadOnlyList<TSource>? remainder = null;
        var prefixRows = 0;
        var delivered = false;
        // Never start workers or advance past the first match until the consumer
        // resumes. Small chunks stay serial until the source justifies scheduling.
        while (!delivered || prefixRows < ChunkParallelMinimumSourceRows)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!chunkEnumerator.MoveNext())
                yield break;

            var chunk = chunkEnumerator.Current ?? Array.Empty<TSource>();
            for (var index = 0; index < chunk.Count; index++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var row = chunk[index];
                if (!predicate(row))
                    continue;

                var value = project(row);
                if (includeProjected != null && !includeProjected(value))
                    continue;
                delivered = true;
                yield return value;
                if (chunk.Count >= LargeChunkRows)
                {
                    if (index + 1 < chunk.Count)
                        remainder = new RowChunk<TSource>(chunk, index + 1, chunk.Count - index - 1);
                    break;
                }
            }

            if (delivered && chunk.Count >= LargeChunkRows)
                break;
            prefixRows = (int)Math.Min(ChunkParallelMinimumSourceRows, (long)prefixRows + chunk.Count);
        }

        cancellationToken.ThrowIfCancellationRequested();
        using var linkedCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var sourceCompleted = false;
        ExceptionDispatchInfo? sourceFailure = null;
        // A queue slot is a worker permit. Consuming the head before scheduling
        // another chunk bounds both active work and out-of-order results.
        var inFlight = new Queue<Task<ChunkProjectionResult<TOut>>>(Math.Min(workerCount, 16));

        try
        {
            while (true)
            {
                linkedCancellation.Token.ThrowIfCancellationRequested();

                FillQueue();

                if (inFlight.Count == 0)
                {
                    sourceFailure?.Throw();
                    yield break;
                }

                var head = inFlight.Peek();
                var result =
                    cancellationToken.CanBeCanceled && !head.IsCompleted
                        ? head.WaitAsync(cancellationToken).GetAwaiter().GetResult()
                        : head.GetAwaiter().GetResult();
                inFlight.Dequeue();
                if (result.Failure == null && result.Count >= TargetRowsPerWorker)
                    FillQueue();
                if (cancellationToken.CanBeCanceled)
                {
                    for (var index = 0; index < result.Count; index++)
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        yield return result.Values[index];
                    }
                }
                else
                {
                    for (var index = 0; index < result.Count; index++)
                        yield return result.Values[index];
                }
                result.Failure?.Throw();
            }
        }
        finally
        {
            if (inFlight.Count != 0)
            {
                linkedCancellation.Cancel();
                _ = Task.WhenAll(inFlight)
                    .ContinueWith(
                        static work =>
                        {
                            _ = work.Exception;
                        },
                        CancellationToken.None,
                        TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously,
                        TaskScheduler.Default
                    );
            }
        }

        void FillQueue()
        {
            while (!sourceCompleted && inFlight.Count < workerCount)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var first = remainder ?? ReadNext();
                remainder = null;
                if (first == null)
                    break;
                // Amortize scheduling for tiny chunks without probing an
                // unbounded tail. Never retain more than two per worker.
                var second = first.Count < TargetRowsPerWorker ? ReadNext() : null;
                inFlight.Enqueue(
                    StartChunkProjection(first, second, predicate, project, includeProjected, linkedCancellation.Token)
                );
            }
        }

        IReadOnlyList<TSource>? ReadNext()
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                if (chunkEnumerator.MoveNext())
                    return chunkEnumerator.Current ?? Array.Empty<TSource>();
            }
            catch (Exception exception)
            {
                sourceFailure = ExceptionDispatchInfo.Capture(exception);
            }
            sourceCompleted = true;
            return null;
        }
    }

    private static IEnumerable<TOut> ProjectChunksSerialCore<TSource, TOut>(
        IEnumerable<IReadOnlyList<TSource>> chunks,
        Func<TSource, bool> predicate,
        Func<TSource, TOut> project,
        Func<TOut, bool>? includeProjected,
        CancellationToken cancellationToken
    )
    {
        using var chunkEnumerator = chunks.GetEnumerator();
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!chunkEnumerator.MoveNext())
                yield break;

            var chunk = chunkEnumerator.Current ?? Array.Empty<TSource>();
            for (var index = 0; index < chunk.Count; index++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var row = chunk[index];
                if (!predicate(row))
                    continue;

                var value = project(row);
                if (includeProjected == null || includeProjected(value))
                    yield return value;
            }
        }
    }

    private static Task<ChunkProjectionResult<TOut>> StartChunkProjection<TSource, TOut>(
        IReadOnlyList<TSource> chunk,
        IReadOnlyList<TSource>? second,
        Func<TSource, bool> predicate,
        Func<TSource, TOut> project,
        Func<TOut, bool>? includeProjected,
        CancellationToken cancellationToken
    )
    {
        if (chunk.Count == 0 && second is not { Count: > 0 })
            return Task.FromResult(ChunkProjectionResult<TOut>.Empty);

        return Task.Factory.StartNew(
            static state => ProjectChunkWithFailure((ChunkProjectionWork<TSource, TOut>)state!),
            new ChunkProjectionWork<TSource, TOut>(
                chunk,
                second,
                predicate,
                project,
                includeProjected,
                cancellationToken
            ),
            cancellationToken,
            TaskCreationOptions.DenyChildAttach,
            TaskScheduler.Default
        );
    }

    private static ChunkProjectionResult<TOut> ProjectChunkWithFailure<TSource, TOut>(
        ChunkProjectionWork<TSource, TOut> work
    )
    {
        TOut[]? values = null;
        var count = 0;
        try
        {
            Project(work.Chunk);
            if (work.Second != null)
                Project(work.Second);
        }
        catch (Exception exception)
        {
            return new ChunkProjectionResult<TOut>(values ?? [], count, ExceptionDispatchInfo.Capture(exception));
        }

        return values is null ? ChunkProjectionResult<TOut>.Empty : new ChunkProjectionResult<TOut>(values, count);

        void Project(IReadOnlyList<TSource> chunk)
        {
            var length = chunk.Count;
            var array = chunk as TSource[];
            var offset = 0;
            if (chunk is RowChunk<TSource> { Source: TSource[] source } view)
            {
                array = source;
                offset = view.Offset;
            }
            for (var index = 0; index < length; index++)
            {
                if ((index & CancellationCheckMask) == 0)
                    work.CancellationToken.ThrowIfCancellationRequested();
                var row = array == null ? chunk[index] : array[offset + index];
                if (!work.Predicate(row))
                    continue;
                var value = work.Project(row);
                if (work.IncludeProjected == null || work.IncludeProjected(value))
                    (values ??= new TOut[checked(work.Chunk.Count + (work.Second?.Count ?? 0))])[count++] = value;
            }
        }
    }

    private static TShard ProjectShard<TSource, TOut, TShard>(
        IReadOnlyList<TSource> rows,
        int start,
        int end,
        Func<TSource, bool> predicate,
        Func<TSource, TOut> project,
        Func<TOut, bool>? includeProjected,
        Func<TOut[], int, TShard> publishShard,
        CancellationToken cancellationToken
    )
    {
        if (rows is not EvaluationHelper.ChunkedReadOnlyList<TSource> chunked)
            return ProjectListShard(
                rows,
                start,
                end,
                predicate,
                project,
                includeProjected,
                publishShard,
                cancellationToken
            );

        var cursor = chunked.GetCursor(start);
        TOut[]? values = null;
        var count = 0;
        for (var index = start; index < end; index++)
        {
            if ((index & CancellationCheckMask) == 0)
                cancellationToken.ThrowIfCancellationRequested();

            var row = cursor.Read(index);
            if (!predicate(row))
                continue;

            var value = project(row);
            if (includeProjected is null || includeProjected(value))
                (values ??= new TOut[end - start])[count++] = value;
        }

        return publishShard(values ?? [], count);
    }

    private static TShard ProjectListShard<TSource, TOut, TShard>(
        IReadOnlyList<TSource> rows,
        int start,
        int end,
        Func<TSource, bool> predicate,
        Func<TSource, TOut> project,
        Func<TOut, bool>? includeProjected,
        Func<TOut[], int, TShard> publishShard,
        CancellationToken cancellationToken
    )
    {
        var shard = new TOut[end - start];
        var count = 0;

        if (!cancellationToken.CanBeCanceled)
        {
            for (var index = start; index < end; index++)
            {
                var row = rows[index];
                if (!predicate(row))
                    continue;

                var projected = project(row);
                if (includeProjected == null || includeProjected(projected))
                    shard[count++] = projected;
            }

            return publishShard(shard, count);
        }

        for (var index = start; index < end; index++)
        {
            if ((index & CancellationCheckMask) == 0)
                cancellationToken.ThrowIfCancellationRequested();

            var row = rows[index];
            if (!predicate(row))
                continue;

            var projected = project(row);
            if (includeProjected == null || includeProjected(projected))
                shard[count++] = projected;
        }

        return publishShard(shard, count);
    }

    private readonly record struct ChunkProjectionWork<TSource, TOut>(
        IReadOnlyList<TSource> Chunk,
        IReadOnlyList<TSource>? Second,
        Func<TSource, bool> Predicate,
        Func<TSource, TOut> Project,
        Func<TOut, bool>? IncludeProjected,
        CancellationToken CancellationToken
    );

    private readonly record struct ChunkProjectionResult<TOut>(
        TOut[] Values,
        int Count,
        ExceptionDispatchInfo? Failure = null
    )
    {
        public static readonly ChunkProjectionResult<TOut> Empty = new(Array.Empty<TOut>(), 0);
    }
}
