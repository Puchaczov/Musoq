using System.Collections.Generic;
using System.Threading;
using Musoq.Runtime.Diagnostics;
using Musoq.Runtime.Helpers;
using Musoq.Schema.DataSources;

namespace Musoq.Runtime;

/// <summary>Typed reduction used by compiled queries. Partial state never escapes the current execution.</summary>
public sealed partial class PartitionedAggregate<TRow, TKey, TGroup> : IOrderedPartitionConsumer<TRow>
    where TGroup : class
{
    public delegate TKey ReadKey(scoped in TRow row);
    public delegate bool Accumulate(scoped in TRow row, TGroup group, ref DecimalAggregationBounds bounds);

    private const long PartialStateBudget = 64L * 1024 * 1024;
    private const int MinimumGroupSample = 2048;
    private readonly long _groupBytes;
    private readonly long _observationBudget;
    private readonly Func<TKey, long>? _variableBytes;
    private long _reserved;
    private long _committed;
    private DecimalAggregationBounds _bounds;
    private DecimalAggregationBounds _serialBounds = DecimalAggregationBounds.Serial;

    private readonly ReadKey _readKey;
    private readonly Func<TKey, TGroup> _create;
    private readonly Accumulate _add;
    private readonly Action<TGroup, TGroup> _merge;
    private readonly List<TGroup> _output;
    private readonly GroupIndex _groups = new();
    private int _lastGroupCount;
    private readonly bool _global;
    private readonly QueryProgressReporter.QueryProgressSourceReporter? _progress;
    private bool _serial;
    private PartitionScanProfile? _profile;

    private PartitionedAggregate(
        List<TGroup> output,
        bool global,
        long groupBytes,
        int degree,
        Func<TKey, long>? variableBytes,
        ReadKey readKey,
        Func<TKey, TGroup> create,
        Accumulate add,
        Action<TGroup, TGroup> merge,
        QueryProgressReporter.QueryProgressSourceReporter? progress
    )
    {
        _output = output;
        _global = global;
        _groupBytes = groupBytes;
        // Avoid extending a sample that cannot even double before exhausting its share.
        var share = PartialStateBudget / Math.Clamp(degree, 1, 64);
        _observationBudget = share / (2 * MinimumGroupSample) >= groupBytes ? share : 0;
        _variableBytes = variableBytes;
        _readKey = readKey;
        _create = create;
        _add = add;
        _merge = merge;
        _progress = progress;
    }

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
    )
    {
        var provider = source as IPartitionedRowSource<TRow>;
        if (providerOwned && provider is null)
            return false;
        var storage = providerOwned ? null : ArrayChunkRows.InspectStorage(chunks);
        if (storage is IReadOnlyList<TRow>[] arrays && IsSmallStoredInput(arrays, degree, token))
            return false;

        token.ThrowIfCancellationRequested();
        var progress = providerOwned ? context?.CreateProgressSource(sourceId) : null;
        var consumer = new PartitionedAggregate<TRow, TKey, TGroup>(
            output,
            global,
            groupBytes,
            degree,
            variableBytes,
            readKey,
            create,
            add,
            merge,
            progress
        );
        if (!providerOwned)
        {
            if (storage is IReadOnlyList<TRow>[] or IRetainedSourceChunks { RetainsSuppliedChunks: true })
                consumer.ConsumeChunks(chunks, degree, token);
            else
                consumer.ConsumeBorrowedChunks(chunks, token);
            return true;
        }

        if (chunks is ProfiledChunkedEnumerable<TRow> profiled)
            consumer._profile = new PartitionScanProfile(profiled.Recorder);
        try
        {
            if (!provider!.TryConsumePartitions(consumer, degree, token))
                return false;
            consumer._profile?.Finish();
            return true;
        }
        catch (Exception error)
        {
            consumer._profile?.Finish(error);
            throw;
        }
        finally
        {
            consumer.RetireOutstandingHints();
            progress?.Flush();
        }
    }

    public IRowPartition<TRow> CreatePartition() => new Partial(this);

    public bool TryCommit(IRowPartition<TRow> partition)
    {
        if (partition is not Partial local || local.Owner != this || local.Retired || _serial)
            throw new InvalidOperationException("The partition does not belong to an active ordered aggregation.");

        // Validate the entire next partition before touching even one committed group.
        if (!local.Valid || local.Rows > long.MaxValue - _committed || !_bounds.TryCombine(in local.Bounds))
        {
            _serial = true;
            return false;
        }

        if (_global)
        {
            if (local.Global is { } group)
                _merge(_output[0], group);
        }
        else
        {
            Volatile.Write(ref _lastGroupCount, local.Ordered.Count);
            foreach (var pair in local.Ordered)
                CommitGroup(pair.Key, pair.Value);
        }
        _committed += local.Rows;
        Interlocked.Add(ref _reserved, -local.Reserved);
        local.Retire();
        _profile?.Add(local.Rows);
        _progress?.Add(local.Rows);
        return true;
    }

    private void CommitGroup(TKey key, TGroup partial)
    {
        ref var existing = ref _groups.FindOrAdd(key);
        if (existing is null)
        {
            existing = partial;
            _output.Add(partial);
        }
        else
            _merge(existing, partial);
    }

    public void ConsumeSerial(scoped in TRow row)
    {
        if (_global)
            _add(in row, _output[0], ref _serialBounds);
        else
        {
            var key = _readKey(in row);
            ref var group = ref _groups.FindOrAdd(key);
            if (group is null)
            {
                group = _create(key);
                _output.Add(group);
            }
            _add(in row, group, ref _serialBounds);
        }
        _profile?.Add(1);
        _progress?.Add(1);
    }

    private sealed partial class Partial(PartitionedAggregate<TRow, TKey, TGroup> owner) : IStringKeyPartition<TRow>
    {
        private readonly GroupIndex _local = new();
        private readonly int _capacityHint = Math.Min(Volatile.Read(ref owner._lastGroupCount), 2048);
        internal readonly List<KeyValuePair<TKey, TGroup>> Ordered = [];
        internal PartitionedAggregate<TRow, TKey, TGroup> Owner => owner;
        internal TGroup? Global;
        internal long Rows;
        internal long Reserved;
        internal DecimalAggregationBounds Bounds;
        internal bool Valid = true;
        internal bool Retired { get; private set; }

        internal void Retire()
        {
            Retired = true;
            Ordered.Clear();
            _local.Clear();
            ReleaseStringSlots();
            _integerGroups = null;
            Global = null;
        }

        private bool Reserve(TKey key) => ReserveBytes(owner._groupBytes + (owner._variableBytes?.Invoke(key) ?? 0L));

        private bool ReserveBytes(long bytes)
        {
            if (Interlocked.Add(ref owner._reserved, bytes) > PartialStateBudget)
            {
                Interlocked.Add(ref owner._reserved, -bytes);
                return false;
            }
            Reserved += bytes;
            return true;
        }

        // An initially distinct run can be just the first cycle of a repeating key set.
        // Defer the ratio check until we have enough rows or have used one worker's
        // share of the budget. Reserve still enforces the shared limit on every insertion.
        private bool HasLowReuse()
        {
            const int observationRows = 16384;
            return Ordered.Count >= MinimumGroupSample
                && Ordered.Count * 2L > Rows
                && (Rows >= observationRows || Reserved >= owner._observationBudget);
        }

        private TGroup? FindGroup(TKey key)
        {
            ref var slot = ref FindSlot(key);
            if (slot is not null)
                return slot;
            if (HasLowReuse() || !Reserve(key))
                return null;

            var group = owner._create(key);
            slot = group;
            Ordered.Add(new(key, group));
            // Use the last committed partition only after this one demonstrates demand.
            // Keep the remaining growth within the per-group table and order-entry allowance.
            if (_capacityHint >= 16 && Ordered.Count == _capacityHint / 8)
            {
                if (_integerGroups is null)
                    _local.EnsureCapacity(_capacityHint);
                Ordered.EnsureCapacity(_capacityHint);
            }
            return group;
        }

        public bool TryAdd(scoped in TRow row) => TryAdd(in row, -1);

        public bool TryAdd(scoped in TRow row, int stringKeyHint)
        {
            if (!Valid || Retired || Rows == long.MaxValue)
                return Valid = false;
            if (owner._global)
            {
                if (Global is null)
                {
                    if (!Reserve(default!))
                        return Valid = false;
                    Global = owner._create(default!);
                }
                if (!owner._add(in row, Global, ref Bounds))
                    return Valid = false;
            }
            else
            {
                var key = owner._readKey(in row);
                var group =
                    AcceptsStringKeyHints && stringKeyHint >= 0 && key is string text
                        ? FindByHint(key, text, stringKeyHint)
                        : FindGroup(key);
                if (group is null || !owner._add(in row, group, ref Bounds))
                    return Valid = false;
            }
            Rows++;
            return true;
        }
    }
}
