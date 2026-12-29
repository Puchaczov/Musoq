using System.Collections.Generic;
using System.Threading;
using Musoq.Schema.DataSources;

namespace Musoq.Runtime;

/// <summary>Stateless operations emitted for a planned partitioned reduction. Workers share the same operations.</summary>
public interface IPartitionedAggregateOperations<TRow, TKey, TGroup>
    where TGroup : class
{
    TKey ReadKey(scoped in TRow row);
    TGroup Create(TKey key);
    bool Accumulate(scoped in TRow row, TGroup group, ref DecimalAggregationBounds bounds);
    void Merge(TGroup target, TGroup partial);
}

/// <summary>
/// Optional contract for working groups. Create(default) must produce a key-independent scratch
/// group and Merge must copy its state exactly into an empty keyed group. Reset must release
/// all accumulated values. The reducer never passes a published group to ResetPartial.
/// </summary>
public interface IReusablePartitionGroups<TGroup>
    where TGroup : class
{
    void ResetPartial(TGroup group);
}

/// <summary>Typed reduction used by compiled queries. Partial state never escapes the current execution.</summary>
public sealed class PartitionedAggregate<TRow, TKey, TGroup> : IOrderedPartitionConsumer<TRow>
    where TGroup : class
{
    public delegate TKey ReadKey(scoped in TRow row);
    public delegate bool Accumulate(scoped in TRow row, TGroup group, ref DecimalAggregationBounds bounds);

    private readonly IOrderedPartitionConsumer<TRow> _consumer;

    internal PartitionedAggregate(IOrderedPartitionConsumer<TRow> consumer) => _consumer = consumer;

    public IRowPartition<TRow> CreatePartition() => _consumer.CreatePartition();

    public bool TryCommit(IRowPartition<TRow> partition) => _consumer.TryCommit(partition);

    public void ConsumeSerial(scoped in TRow row) => _consumer.ConsumeSerial(in row);

    // Keep the delegate signature for existing compiled queries and direct runtime callers.
    public static bool TryRun(
        RowSource<TRow> source,
        IEnumerable<IReadOnlyList<TRow>> chunks,
        QueryRunContext? context,
        CancellationToken token,
        string sourceId,
        int degree,
        bool providerOwned,
        bool global,
        long groupBytes,
        Func<TKey, long>? variableBytes,
        List<TGroup> output,
        ReadKey readKey,
        Func<TKey, TGroup> create,
        Accumulate add,
        Action<TGroup, TGroup> merge
    ) =>
        TryRun(
            source,
            chunks,
            context,
            token,
            sourceId,
            degree,
            providerOwned,
            global,
            groupBytes,
            variableBytes,
            output,
            new DelegateOperations(readKey, create, add, merge)
        );

    public static bool TryRun<TOperations>(
        RowSource<TRow> source,
        IEnumerable<IReadOnlyList<TRow>> chunks,
        QueryRunContext? context,
        CancellationToken token,
        string sourceId,
        int degree,
        bool providerOwned,
        bool global,
        long groupBytes,
        Func<TKey, long>? variableBytes,
        List<TGroup> output,
        TOperations operations
    )
        where TOperations : struct, IPartitionedAggregateOperations<TRow, TKey, TGroup> =>
        PartitionReduction<TRow, TKey, TGroup, TOperations>.TryRun(
            source,
            chunks,
            context,
            token,
            sourceId,
            degree,
            providerOwned,
            global,
            groupBytes,
            variableBytes,
            output,
            operations
        );

    private readonly struct DelegateOperations(
        ReadKey readKey,
        Func<TKey, TGroup> create,
        Accumulate add,
        Action<TGroup, TGroup> merge
    ) : IPartitionedAggregateOperations<TRow, TKey, TGroup>
    {
        public TKey ReadKey(scoped in TRow row) => readKey(in row);

        public TGroup Create(TKey key) => create(key);

        public bool Accumulate(scoped in TRow row, TGroup group, ref DecimalAggregationBounds bounds) =>
            add(in row, group, ref bounds);

        public void Merge(TGroup target, TGroup partial) => merge(target, partial);
    }
}
