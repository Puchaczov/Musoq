using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using Musoq.Runtime.Diagnostics;
using Musoq.Schema.DataSources;

namespace Musoq.Runtime;

/// <summary>Generated projections for grouping by a signed integral remainder.</summary>
public interface IIndexedIntegralSumOperations<TRow, TGroup>
{
    int? ReadKey(scoped in TRow row);
    long? ReadValue(scoped in TRow row);
    TGroup Create(int? key, long? sum);
}

/// <summary>Workers copy only scalars. Commit applies checked additions in exact input order.</summary>
public static class IndexedIntegralSum<TRow, TGroup>
{
    public static bool TryRun<TOperations>(
        RowSource<TRow> source,
        IEnumerable<IReadOnlyList<TRow>> chunks,
        QueryRunContext? context,
        CancellationToken token,
        string sourceId,
        int degree,
        int modulus,
        List<TGroup> output,
        TOperations operations
    )
        where TOperations : struct, IIndexedIntegralSumOperations<TRow, TGroup>
    {
        if (source is not IPartitionedRowSource<TRow> provider)
            return false;
        token.ThrowIfCancellationRequested();
        var progress = context?.CreateProgressSource(sourceId);
        var profile = chunks is ProfiledChunkedEnumerable<TRow> tracked
            ? new PartitionScanProfile(tracked.Recorder)
            : null;
        var consumer = new Consumer<TOperations>(modulus, operations, token, progress, profile);
        try
        {
            // Bound the producer window as well as its pages. Updates still have a single ordered consumer.
            if (!provider.TryConsumePartitions(consumer, Math.Min(degree, 8), token))
                return false;
        }
        catch (Exception error)
        {
            profile?.Finish(error);
            throw;
        }
        finally
        {
            progress?.Flush();
        }
        profile?.Finish();
        consumer.Finish(output);
        return true;
    }

    private const int PageLength = 4096;

    // Each entry occupies 16 bytes. Limit speculative pages across all workers, independently of final group storage.
    private const int PageLimit = 48 * 1024 * 1024 / (PageLength * 16);

    private readonly record struct Entry(int Key, bool Present, long Value);

    private sealed class Consumer<TOperations>(
        int modulus,
        TOperations operations,
        CancellationToken token,
        QueryProgressReporter.QueryProgressSourceReporter? progress,
        PartitionScanProfile? profile
    ) : IOrderedPartitionConsumer<TRow>
        where TOperations : struct, IIndexedIntegralSumOperations<TRow, TGroup>
    {
        private readonly ConcurrentStack<Entry[]> _spare = new();
        private readonly IntegralSumIndex _index = new(modulus);
        private int _allocated;

        public IRowPartition<TRow> CreatePartition() => new Block(this);

        public bool TryCommit(IRowPartition<TRow> partition)
        {
            if (partition is not Block block || block.Owner != this || block.Retired)
                throw new InvalidOperationException("Expected an active partition from this sum.");
            block.Retired = true;
            if (block.Rejected)
                return false;
            var remaining = block.Count;
            foreach (var page in block.Pages)
            {
                token.ThrowIfCancellationRequested();
                var length = Math.Min(remaining, PageLength);
                for (var index = 0; index < length; index++)
                {
                    ref readonly var entry = ref page[index];
                    _index.Add(entry.Key, entry.Present, entry.Value);
                }
                remaining -= length;
                _spare.Push(page);
            }
            profile?.Add(block.Count);
            progress?.Add(block.Count);
            return true;
        }

        public void ConsumeSerial(scoped in TRow row)
        {
            token.ThrowIfCancellationRequested();
            var entry = Project(in row);
            _index.Add(entry.Key, entry.Present, entry.Value);
            profile?.Add(1);
            progress?.Add(1);
        }

        internal void Finish(List<TGroup> output)
        {
            output.EnsureCapacity(_index.Keys.Count);
            var ordinal = 0;
            foreach (var key in _index.Keys)
            {
                if ((ordinal++ & 1023) == 0)
                    token.ThrowIfCancellationRequested();
                output.Add(operations.Create(key == int.MinValue ? null : key, _index.Total(key)));
            }
        }

        private Entry Project(scoped in TRow row)
        {
            // A remainder with a positive Int32 divisor can never be Int32.MinValue.
            var key = operations.ReadKey(in row) ?? int.MinValue;
            var value = operations.ReadValue(in row);
            return new(key, value.HasValue, value.GetValueOrDefault());
        }

        private Entry[]? Rent()
        {
            token.ThrowIfCancellationRequested();
            if (_spare.TryPop(out var page))
                return page;
            return Interlocked.Increment(ref _allocated) <= PageLimit ? new Entry[PageLength] : null;
        }

        private sealed class Block(Consumer<TOperations> owner) : IRowPartition<TRow>
        {
            internal Consumer<TOperations> Owner { get; } = owner;
            internal List<Entry[]> Pages { get; } = [];
            internal int Count { get; private set; }
            internal bool Retired { get; set; }
            internal bool Rejected { get; private set; }
            private Entry[]? _current;

            public bool TryAdd(scoped in TRow row)
            {
                var offset = Count % PageLength;
                if (offset == 0)
                {
                    _current = Owner.Rent();
                    if (_current is null)
                    {
                        Rejected = true;
                        return false;
                    }
                    Pages.Add(_current);
                }
                _current![offset] = Owner.Project(in row);
                Count++;
                return true;
            }
        }
    }
}
