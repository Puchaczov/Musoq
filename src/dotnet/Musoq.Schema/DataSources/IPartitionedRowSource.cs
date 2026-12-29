using System.Threading;

namespace Musoq.Schema.DataSources;

/// <summary>Optional synchronous transfer from a source's own workers. Each call belongs to one scan.</summary>
public interface IPartitionedRowSource<TRow>
{
    /// <summary>
    /// Return false only before reading input or invoking callbacks. Otherwise consume the entire input once.
    /// Keep a bounded window of stable partitions until committed. Join workers before returning or throwing.
    /// </summary>
    bool TryConsumePartitions(
        IOrderedPartitionConsumer<TRow> consumer,
        int maximumParallelism,
        CancellationToken token
    );
}

/// <summary>Coordinator for contiguous partitions. Only CreatePartition may be called concurrently.</summary>
public interface IOrderedPartitionConsumer<TRow>
{
    /// <summary>Acquire an independent consumer. Use one worker at a time for this partition.</summary>
    IRowPartition<TRow> CreatePartition();

    /// <summary>
    /// Commit once, in source order. False rejects the entire partition and ends parallel consumption.
    /// Discard any outstanding partials and pass the rejected partition and all subsequent rows to ConsumeSerial.
    /// </summary>
    bool TryCommit(IRowPartition<TRow> partition);

    /// <summary>Process one row of the serial remainder in source order, including the first rejected row's partition.</summary>
    void ConsumeSerial(scoped in TRow row);
}

/// <summary>A speculative, worker-owned partition. The caller retains ownership of row storage.</summary>
public interface IRowPartition<TRow>
{
    /// <summary>Consume synchronously. On false stop this partition and offer it for ordered rejection.</summary>
    bool TryAdd(scoped in TRow row);
}

/// <summary>
/// Optional fast path for a partition grouping by a string. A hint identifies a reusable string
/// within this partition. It has no equality semantics and may collide or change at any time.
/// </summary>
public interface IStringKeyPartition<TRow> : IRowPartition<TRow>
{
    /// <summary>Check once per partition before supplying hints.</summary>
    bool AcceptsStringKeyHints { get; }

    /// <summary>
    /// Offer a nonnegative pool slot, or a negative number when unavailable. The same row and
    /// rejection rules as TryAdd apply. The consumer must verify the actual key on every hit.
    /// </summary>
    bool TryAdd(scoped in TRow row, int stringKeyHint);
}
