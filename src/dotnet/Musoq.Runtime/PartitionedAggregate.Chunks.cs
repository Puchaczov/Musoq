using System.Collections.Generic;
using System.Runtime.ExceptionServices;
using System.Threading;
using System.Threading.Tasks;
using Musoq.Runtime.Helpers;

namespace Musoq.Runtime;

internal sealed partial class PartitionReduction<TRow, TKey, TGroup, TOperations>
{
    // Avoid starting workers when a resident input cannot amortize their partial tables.
    // Probe only known, array-backed storage. Never advance an iterator or call a provider's indexer.
    private static bool IsSmallStoredInput(IReadOnlyList<TRow>[] storage, int degree, CancellationToken token)
    {
        if (storage.Length < 4)
            return true;
        const int minimumRowsPerWorker = 16384;
        var remaining = minimumRowsPerWorker * Math.Clamp(degree, 1, 64);
        foreach (var chunk in storage)
        {
            token.ThrowIfCancellationRequested();
            if (!ArrayChunkRows.TryGetCount(chunk, out var count))
                return false;
            remaining -= count;
            if (remaining <= 0)
                return false;
        }
        return true;
    }

    // Permission to process rows concurrently does not extend a buffer's lifetime past MoveNext.
    private void ConsumeBorrowedChunks(IEnumerable<IReadOnlyList<TRow>> chunks, CancellationToken token)
    {
        using var iterator = chunks.GetEnumerator();
        while (true)
        {
            token.ThrowIfCancellationRequested();
            if (!iterator.MoveNext())
                return;
            var chunk = iterator.Current;
            // Preserve the planner's per-chunk reduction (including ParallelSum rounding).
            if (_serial || !TryCommit(ReduceChunk(chunk, token)))
                ReadSerialChunk(chunk, token);
        }
    }

    // Enumerate once, on the coordinator. Only retained chunks cross threads.
    private void ConsumeChunks(IEnumerable<IReadOnlyList<TRow>> chunks, int degree, CancellationToken token)
    {
        using var iterator = chunks.GetEnumerator();
        var width = Math.Clamp(degree, 1, 64);
        var batch = new IReadOnlyList<TRow>[width];
        var results = new Partial?[width];
        var options = new ParallelOptions { CancellationToken = token, MaxDegreeOfParallelism = width };
        while (true)
        {
            token.ThrowIfCancellationRequested();
            var count = 0;
            ExceptionDispatchInfo? error = null;
            try
            {
                while (count < width && iterator.MoveNext())
                    batch[count++] = iterator.Current;
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                error = ExceptionDispatchInfo.Capture(exception);
            }

            if (!_serial && count > 1)
                Parallel.For(0, count, options, index => results[index] = ReduceChunk(batch[index], token));
            for (var index = 0; index < count; index++)
            {
                var chunk = batch[index];
                if (_serial || results[index] is not { } partial || !TryCommit(partial))
                    ReadSerialChunk(chunk, token);
                batch[index] = null!;
                results[index] = null;
            }
            error?.Throw();
            if (count != width)
                return;
        }
    }

    private Partial ReduceChunk(IReadOnlyList<TRow> chunk, CancellationToken token)
    {
        var partial = CreatePartial();
        try
        {
            for (var index = 0; index < chunk.Count; index++)
            {
                if ((index & 1023) == 0)
                    token.ThrowIfCancellationRequested();
                if (!partial.TryAdd(chunk[index]))
                    break;
            }
        }
        catch (Exception) when (!token.IsCancellationRequested)
        {
            // Re-evaluate the retained chunk in source order so the first observable failure wins.
            partial.Valid = false;
        }
        return partial;
    }

    private void ReadSerialChunk(IReadOnlyList<TRow> chunk, CancellationToken token)
    {
        for (var index = 0; index < chunk.Count; index++)
        {
            if ((index & 1023) == 0)
                token.ThrowIfCancellationRequested();
            ConsumeSerial(chunk[index]);
        }
    }
}
