using System.Collections.Generic;
using System.Runtime.ExceptionServices;
using System.Threading;
using System.Threading.Tasks;
using Musoq.Schema.DataSources;

namespace Musoq.Runtime.Helpers;

internal static class ProjectionRows
{
    private const int CancellationCheckMask = 1023;
    private const int InlineSourceRows = 128;
    private const int MaxStoredChunksPerWorker = 16;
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
        var offset = 0;
        var prefixRows = 0;
        var delivered = false;
        // A short read needs no workers. Count inspected inputs, including rejected
        // ones, but always deliver the first match before any speculative work.
        while (!delivered || prefixRows < ChunkParallelMinimumSourceRows)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!chunkEnumerator.MoveNext())
                yield break;

            var chunk = chunkEnumerator.Current ?? Array.Empty<TSource>();
            for (var index = 0; index < chunk.Count; index++)
            {
                if (delivered && index >= InlineSourceRows - prefixRows && chunk.Count >= LargeChunkRows)
                {
                    remainder = chunk;
                    offset = index;
                    break;
                }

                cancellationToken.ThrowIfCancellationRequested();
                var row = chunk[index];
                if (!predicate(row))
                    continue;

                var value = project(row);
                if (includeProjected != null && !includeProjected(value))
                    continue;
                delivered = true;
                yield return value;
            }

            if (delivered && chunk.Count >= LargeChunkRows)
                break;
            prefixRows = (int)Math.Min(ChunkParallelMinimumSourceRows, (long)prefixRows + chunk.Count);
        }

        cancellationToken.ThrowIfCancellationRequested();
        using var linkedCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var sourceCompleted = false;
        var drained = 0;
        ExceptionDispatchInfo? sourceFailure = null;
        // A queue slot is a worker permit. Consuming the head before scheduling
        // another chunk bounds both active work and out-of-order results.
        var inFlight = new Queue<Task<ChunkProjectionResult<TOut>>>(Math.Min(workerCount, 16));

        try
        {
            while (true)
            {
                linkedCancellation.Token.ThrowIfCancellationRequested();

                FillQueue(chunks is IReadOnlyList<TSource>[]);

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
                inFlight.Dequeue();
                drained = Math.Min(ChunkParallelMinimumSourceRows, drained + result.Count);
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

        void FillQueue(bool resident)
        {
            // While the consumer is still reading the prefix, the entire queue
            // fits in the same row budget used to start parallel work.
            var readingPrefix = drained < ChunkParallelMinimumSourceRows;
            var permits = readingPrefix
                ? Math.Min(ChunkParallelMinimumSourceRows / TargetRowsPerWorker, workerCount)
                : workerCount;
            var budget = readingPrefix ? TargetRowsPerWorker : LargeChunkRows;
            while (!sourceCompleted && inFlight.Count < permits)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var first = ReadNext(budget);
                if (first == null)
                    break;
                var batch = ReadBatch(first, budget, resident);
                inFlight.Enqueue(
                    StartChunkProjection(batch, predicate, project, includeProjected, linkedCancellation.Token)
                );
            }
        }

        ChunkProjectionBatch<TSource> ReadBatch(IReadOnlyList<TSource> first, int budget, bool resident)
        {
            var second = first.Count < TargetRowsPerWorker ? ReadNext(budget - first.Count) : null;
            var count = first.Count + (second?.Count ?? 0);
            List<IReadOnlyList<TSource>>? tail = null;
            // Keep the two-chunk read-ahead limit for providers. Only group more
            // chunks when the entire outer array is already resident.
            if (resident && second != null && count < TargetRowsPerWorker)
            {
                tail = new(MaxStoredChunksPerWorker - 2);
                while (tail.Count < MaxStoredChunksPerWorker - 2 && count < TargetRowsPerWorker)
                {
                    var next = ReadNext(budget - count);
                    if (next == null)
                        break;
                    tail.Add(next);
                    count += next.Count;
                }
            }
            return new(first, second, tail, count);
        }

        IReadOnlyList<TSource>? ReadNext(int budget)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                if (remainder == null)
                {
                    if (!chunkEnumerator.MoveNext())
                    {
                        sourceCompleted = true;
                        return null;
                    }
                    remainder = chunkEnumerator.Current ?? Array.Empty<TSource>();
                }
                // Slice the original storage, never a chain of successively smaller views.
                var chunk = remainder;
                var start = offset;
                var length = Math.Min(budget, chunk.Count - start);
                offset += length;
                if (offset == chunk.Count)
                {
                    remainder = null;
                    offset = 0;
                    if (start == 0)
                        return chunk;
                }
                return chunk is RowChunk<TSource> view
                    ? new RowChunk<TSource>(view.Source, view.Offset + start, length)
                    : new RowChunk<TSource>(chunk, start, length);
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
        ChunkProjectionBatch<TSource> batch,
        Func<TSource, bool> predicate,
        Func<TSource, TOut> project,
        Func<TOut, bool>? includeProjected,
        CancellationToken cancellationToken
    )
    {
        if (batch.Count == 0)
            return Task.FromResult(ChunkProjectionResult<TOut>.Empty);

        return Task.Factory.StartNew(
            static state => ProjectChunkWithFailure((ChunkProjectionWork<TSource, TOut>)state!),
            new ChunkProjectionWork<TSource, TOut>(batch, predicate, project, includeProjected, cancellationToken),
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
        var remaining = work.Batch.Count;
        try
        {
            Project(work.Batch.First);
            if (work.Batch.Second != null)
                Project(work.Batch.Second);
            if (work.Batch.Tail != null)
                foreach (var chunk in work.Batch.Tail)
                    Project(chunk);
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
                if ((index & 31) == 0)
                    work.CancellationToken.ThrowIfCancellationRequested();
                var row = array == null ? chunk[index] : array[offset + index];
                if (!work.Predicate(row))
                    continue;
                var value = work.Project(row);
                if (work.IncludeProjected != null && !work.IncludeProjected(value))
                    continue;

                if (values == null || count == values.Length)
                    values = GrowOutput(values, work.Batch.Count, remaining - index);
                values[count++] = value;
            }
            remaining -= length;
        }
    }

    private static TOut[] GrowOutput<TOut>(TOut[]? values, int batchSize, int remaining)
    {
        // A late first match suggests a sparse batch. If the rest is dense,
        // one resize covers all remaining input rows.
        if (values == null)
            return new TOut[batchSize - remaining >= 16 ? Math.Min(32, remaining) : remaining];

        Array.Resize(ref values, values.Length + remaining);
        return values;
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

    private readonly record struct ChunkProjectionBatch<TSource>(
        IReadOnlyList<TSource> First,
        IReadOnlyList<TSource>? Second,
        List<IReadOnlyList<TSource>>? Tail,
        int Count
    );

    private readonly record struct ChunkProjectionWork<TSource, TOut>(
        ChunkProjectionBatch<TSource> Batch,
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
