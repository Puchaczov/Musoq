using System.Collections.Generic;
using System.Threading;
using Musoq.Runtime.Diagnostics;
using Musoq.Runtime.Helpers;
using Musoq.Schema.DataSources;

namespace Musoq.Runtime;

internal sealed partial class PartitionReduction<TRow, TKey, TGroup, TOperations> : IOrderedPartitionConsumer<TRow>
    where TGroup : class
    where TOperations : struct, IPartitionedAggregateOperations<TRow, TKey, TGroup>
{
    private const long PartialStateBudget = 64L * 1024 * 1024;
    private const int MinimumGroupSample = 2048;
    private readonly long _groupBytes;
    private readonly long _observationBudget;
    private readonly Func<TKey, long>? _variableBytes;
    private long _reserved;
    private long _committed;
    private DecimalAggregationBounds _bounds;
    private DecimalAggregationBounds _serialBounds = DecimalAggregationBounds.Serial;

    private readonly TOperations _operations;
    private readonly List<TGroup> _output;
    private readonly GroupIndex _groups = new();
    private int _lastGroupCount;
    private readonly bool _global;
    private readonly QueryProgressReporter.QueryProgressSourceReporter? _progress;
    private bool _serial;
    private PartitionScanProfile? _profile;

    private PartitionReduction(
        List<TGroup> output,
        bool global,
        long groupBytes,
        int degree,
        Func<TKey, long>? variableBytes,
        TOperations operations,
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
        _operations = operations;
        if (!global && groupBytes > 0 && operations is IReusablePartitionGroups<TGroup> reset)
        {
            if (reset is IPartitionBufferFactory<TGroup> factory)
                _reserved = factory.BufferBudget;
            _resetPartial = reset;
            _buffers = new();
        }
        _progress = progress;
    }

    internal static bool TryRun(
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
    {
        var provider = source as IPartitionedRowSource<TRow>;
        if (providerOwned && provider is null)
            return false;
        var storage = providerOwned ? null : ArrayChunkRows.InspectStorage(chunks);
        if (storage is IReadOnlyList<TRow>[] arrays && IsSmallStoredInput(arrays, degree, token))
            return false;

        token.ThrowIfCancellationRequested();
        var progress = providerOwned ? context?.CreateProgressSource(sourceId) : null;
        var consumer = new PartitionReduction<TRow, TKey, TGroup, TOperations>(
            output,
            global,
            groupBytes,
            degree,
            variableBytes,
            operations,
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
            if (!provider!.TryConsumePartitions(new PartitionedAggregate<TRow, TKey, TGroup>(consumer), degree, token))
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

    public IRowPartition<TRow> CreatePartition() => CreatePartial();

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
                _operations.Merge(_output[0], group);
        }
        else
        {
            Volatile.Write(ref _lastGroupCount, local.GroupCount);
            for (var index = 0; index < local.GroupCount; index++)
            {
                var pair = local.Ordered[index];
                CommitGroup(pair.Key, pair.Value, local.Reusable);
            }
        }
        _committed += local.Rows;
        local.Retire(committed: true);
        _profile?.Add(local.Rows);
        _progress?.Add(local.Rows);
        return true;
    }

    private void CommitGroup(TKey key, TGroup partial, bool reusable)
    {
        ref var existing = ref _groups.FindOrAdd(key);
        if (existing is null)
        {
            existing = reusable ? _operations.Create(key) : partial;
            _output.Add(existing);
            if (!reusable)
                return;
        }
        _operations.Merge(existing, partial);
    }

    public void ConsumeSerial(scoped in TRow row)
    {
        if (_global)
            _operations.Accumulate(in row, _output[0], ref _serialBounds);
        else
        {
            var key = _operations.ReadKey(in row);
            ref var group = ref _groups.FindOrAdd(key);
            if (group is null)
            {
                group = _operations.Create(key);
                _output.Add(group);
            }
            _operations.Accumulate(in row, group, ref _serialBounds);
        }
        _profile?.Add(1);
        _progress?.Add(1);
    }

    private sealed partial class Partial(
        PartitionReduction<TRow, TKey, TGroup, TOperations> owner,
        int capacityHint,
        bool reusable,
        GroupBuffer? buffer
    ) : IStringKeyPartition<TRow>
    {
        private readonly GroupIndex _local = buffer?.Index ?? new();
        private readonly int _capacityHint = capacityHint;
        internal readonly bool Reusable = reusable;
        internal readonly List<KeyValuePair<TKey, TGroup>> Ordered = buffer?.Slots ?? [];
        internal int GroupCount;
        internal PartitionReduction<TRow, TKey, TGroup, TOperations> Owner => owner;
        internal TGroup? Global;
        internal long Rows;
        internal long Reserved = (buffer?.Slots.Count ?? 0) * owner._groupBytes;
        private long _credit;
        internal DecimalAggregationBounds Bounds;
        internal bool Valid = true;
        internal bool Retired { get; private set; }

        internal void Retire(bool committed = false)
        {
            Retired = true;
            ReleaseStringSlots();
            _integerGroups = null;
            Global = null;
            _local.Clear();
            var retained = committed && Reusable ? owner.ReturnBuffer(_local, Ordered, GroupCount, Rows) : 0L;
            if (retained == 0)
                Ordered.Clear();
            Interlocked.Add(ref owner._reserved, retained - Reserved - _credit);
        }

        private bool Reserve(TKey key)
        {
            // A leased slot is still charged for its fixed storage. New keys are always charged.
            var bytes =
                (GroupCount < Ordered.Count ? 0L : owner._groupBytes) + (owner._variableBytes?.Invoke(key) ?? 0L);
            return bytes == 0 || ReserveBytes(bytes);
        }

        private bool ReserveBytes(long bytes)
        {
            // Refill a partition in small batches to reduce shared writes. Only bytes
            // consumed count towards the low-reuse threshold. Retire returns the surplus.
            if (bytes > _credit)
            {
                if (bytes > PartialStateBudget)
                    return false;
                const long quantum = 32 * 1024;
                var needed = bytes - _credit;
                var charge = Math.Max(quantum, needed);
                if (!TryCharge(charge))
                {
                    if (charge == needed || !TryCharge(needed))
                        return false;
                    charge = needed;
                }
                _credit += charge;
            }
            _credit -= bytes;
            Reserved += bytes;
            return true;
        }

        private bool TryCharge(long bytes)
        {
            if (Interlocked.Add(ref owner._reserved, bytes) <= PartialStateBudget)
                return true;
            Interlocked.Add(ref owner._reserved, -bytes);
            return false;
        }

        // An initially distinct run can be just the first cycle of a repeating key set.
        // Defer the ratio check until we have enough rows or have used one worker's
        // share of the budget. Reserve still enforces the shared limit on every insertion.
        private bool HasLowReuse()
        {
            const int observationRows = 16384;
            return GroupCount >= MinimumGroupSample
                && GroupCount * 2L > Rows
                && (Rows >= observationRows || Reserved >= owner._observationBudget);
        }

        private TGroup? FindGroup(TKey key)
        {
            ref var slot = ref FindSlot(key);
            return slot ?? AddGroup(key, ref slot);
        }

        // Keep the reservation and buffer ownership checks off the existing-key path.
        private TGroup? AddGroup(TKey key, ref TGroup? slot)
        {
            if (HasLowReuse() || !Reserve(key))
                return null;

            TGroup group;
            if (GroupCount < Ordered.Count)
            {
                group = Ordered[GroupCount].Value;
                Ordered[GroupCount] = new(key, group);
            }
            else
            {
                if (owner._resetPartial is IPartitionBufferFactory<TGroup> factory)
                    group = factory.CreateBuffer(GroupCount == 0 ? null : Ordered[0].Value);
                else
                    group = owner._operations.Create(Reusable ? default! : key);
                Ordered.Add(new(key, group));
            }
            GroupCount++;
            slot = group;
            // Use the last committed partition only after this one demonstrates demand.
            // Keep the remaining growth within the per-group table and order-entry allowance.
            if (_capacityHint >= 16 && GroupCount == _capacityHint / 8)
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
                    Global = owner._operations.Create(default!);
                }
                if (!owner._operations.Accumulate(in row, Global, ref Bounds))
                    return Valid = false;
            }
            else
            {
                var key = owner._operations.ReadKey(in row);
                var group =
                    AcceptsStringKeyHints && stringKeyHint >= 0 && key is string text
                        ? FindByHint(key, text, stringKeyHint)
                        : FindGroup(key);
                if (group is null || !owner._operations.Accumulate(in row, group, ref Bounds))
                    return Valid = false;
            }
            Rows++;
            return true;
        }
    }
}
