using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;
using Musoq.Runtime;
using Musoq.Runtime.Tables;

namespace Musoq.Testing.Results;

public partial class Table
{
    private readonly object _guard;
    private ConcurrentQueue<Row>? _pendingRows;
    private List<DirectRowShard>? _pendingDirectRowShards;
    private int _pendingDirectRowCount;
    private volatile bool _hasPendingRows;

    private ConcurrentQueue<Row> PendingRows =>
        LazyInitializer.EnsureInitialized(ref _pendingRows, static () => new ConcurrentQueue<Row>());

    public void Add(Row value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (value.Count != _columnsByIndex.Count)
            throw new NotSupportedException(
                $"({nameof(Add)}) Current row has {value.Count} values but {_columnsByIndex.Count} required."
            );

        var validation = new ColumnTypeValidation(_columnsByIndex);
        value.VisitColumns(ref validation);

        PendingRows.Enqueue(value);
        _hasPendingRows = true;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void AddUnchecked(Row value)
    {
        PendingRows.Enqueue(value);
        _hasPendingRows = true;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void AddDirect(Row value)
    {
        _rows.Add(value);
    }

    /// <summary>
    ///     Reserves space in the row pages
    ///     when the number of rows to add is known ahead of time.
    /// </summary>
    public void EnsureCapacity(int capacity)
    {
        _rows.EnsureCapacity(capacity);
    }

    private void FlushPendingRows()
    {
        if (_hasPendingRows)
            DrainPendingRows();
    }

    private void DrainPendingRows()
    {
        lock (_guard)
        {
            if (!_hasPendingRows)
                return;
            _hasPendingRows = false;
            while (_pendingRows?.TryDequeue(out var row) == true)
                _rows.Add(row);
            FlushPendingDirectRows();
        }
    }

    public void AddRange(IEnumerable<Row> values)
    {
        ArgumentNullException.ThrowIfNull(values);
        foreach (var value in values)
            Add(value);
    }

    public void AddDirectDeferred<TRow>(RowShard<TRow>[] shards)
        where TRow : Row
    {
        ArgumentNullException.ThrowIfNull(shards);
        var totalCount = 0;
        foreach (var shard in shards)
            totalCount += shard.Count;

        if (totalCount == 0)
            return;

        lock (_guard)
        {
            _pendingDirectRowShards ??= new List<DirectRowShard>(shards.Length);
            foreach (var shard in shards)
            {
                if (shard.Count > 0)
                    _pendingDirectRowShards.Add(new DirectRowShard(shard.Rows, shard.Count));
            }

            _pendingDirectRowCount += totalCount;
            _hasPendingRows = true;
        }
    }

    public void AddDirectDeferred<TRow>(TRow[] rows, int count)
        where TRow : Row
    {
        ArgumentNullException.ThrowIfNull(rows);
        if ((uint)count > (uint)rows.Length)
            throw new ArgumentOutOfRangeException(nameof(count));

        if (count == 0)
            return;

        lock (_guard)
        {
            _pendingDirectRowShards ??= new List<DirectRowShard>(1);
            _pendingDirectRowShards.Add(new DirectRowShard(rows, count));
            _pendingDirectRowCount += count;
            _hasPendingRows = true;
        }
    }

    public void AddDirectDeferred<TRow>(IReadOnlyList<TRow>[] shards)
        where TRow : Row
    {
        ArgumentNullException.ThrowIfNull(shards);
        var totalCount = 0;
        foreach (var shard in shards)
            totalCount += shard.Count;

        if (totalCount == 0)
            return;

        lock (_guard)
        {
            _pendingDirectRowShards ??= new List<DirectRowShard>(shards.Length);
            foreach (var shard in shards)
            {
                if (shard.Count > 0)
                    _pendingDirectRowShards.Add(new DirectRowShard(shard, shard.Count));
            }

            _pendingDirectRowCount += totalCount;
            _hasPendingRows = true;
        }
    }

    private void FlushPendingDirectRows()
    {
        if (_pendingDirectRowCount == 0)
            return;

        _rows.EnsureCapacity(checked(_rows.Count + _pendingDirectRowCount));
        var pendingDirectRowShards =
            _pendingDirectRowShards
            ?? throw new InvalidOperationException("Pending direct row count was set without row shards.");
        foreach (var shard in pendingDirectRowShards)
            _rows.Append(shard.Rows, shard.Count);

        pendingDirectRowShards.Clear();
        _pendingDirectRowCount = 0;
    }

    private readonly record struct DirectRowShard(IReadOnlyList<Row> Rows, int Count);
}
