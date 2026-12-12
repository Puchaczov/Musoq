using System.Collections.Generic;
using System.Threading;
using Musoq.Evaluator.IR.Expressions;

namespace Musoq.Evaluator.Helpers;

// For monotone bounds the active rows form a contiguous slice. A cursor
// advances past expired rows. Always recheck its predecessor because probes
// can arrive out of order or on another worker.
public sealed class PartitionedRangeIndex<TRow, TPartition, TKey>
    where TRow : class
{
    private sealed class Bucket
    {
        internal List<TRow> Rows { get; } = [];
        internal int First;
        internal PairedRangeIndex<TRow, TKey>? Index;
    }

#pragma warning disable CS8714 // Null partitions never enter the lookup.
    private readonly Dictionary<TPartition, Bucket> _groups = [];
#pragma warning restore CS8714
    private readonly Func<TRow, TKey> _upper;
    private readonly Func<TRow, TKey> _lower;
    private readonly int _upperLimit;
    private readonly int _lowerLimit;
    private readonly CancellationToken _token;
    private readonly bool _validateIntervals;
    private static readonly Comparer<TKey> Order = Comparer<TKey>.Default;

    internal PartitionedRangeIndex(
        IEnumerable<TRow> rows,
        Func<TRow, TPartition> partition,
        Func<TRow, TKey> upper,
        BinaryOpKind upperKind,
        Func<TRow, TKey> lower,
        BinaryOpKind lowerKind,
        CancellationToken token,
        bool validateIntervals = false
    )
    {
        _upper = upper;
        _lower = lower;
        _upperLimit = upperKind == BinaryOpKind.LessOrEqual ? 0 : 1;
        _lowerLimit = lowerKind == BinaryOpKind.GreaterOrEqual ? 1 : 0;
        _token = token;
        _validateIntervals = validateIntervals;
        var count = 0;
        foreach (var row in rows)
        {
            if ((count++ & 1023) == 0)
                token.ThrowIfCancellationRequested();
            if (row is null || partition(row) is not { } key || upper(row) is null || lower(row) is null)
                continue;
            if (!_groups.TryGetValue(key, out var bucket))
                _groups.Add(key, bucket = new());
            bucket.Rows.Add(row);
        }
        foreach (var bucket in _groups.Values)
        {
            var group = bucket.Rows;
            for (var i = validateIntervals ? 0 : 1; i < group.Count; i++)
            {
                if ((i & 1023) == 0)
                    token.ThrowIfCancellationRequested();
                if (
                    (!validateIntervals || Order.Compare(lower(group[i]), upper(group[i])) < 0)
                    && (
                        i == 0
                        || Order.Compare(upper(group[i - 1]), upper(group[i])) <= 0
                            && Order.Compare(lower(group[i - 1]), lower(group[i])) <= 0
                    )
                )
                    continue;
                bucket.Index = EvaluationHelper.CreatePairedRangeIndex<TRow, TKey>(
                    group,
                    upper,
                    upperKind,
                    lower,
                    lowerKind,
                    token,
                    validateIntervals
                );
                group.Clear();
                group.TrimExcess();
                break;
            }
        }
    }

    public Matches Find(TPartition key, TKey start, TKey end)
    {
        if (key is null || start is null || end is null || !_groups.TryGetValue(key, out var bucket))
            return default;
        if (bucket.Index is { } index)
            return new(index.Find(start, end));
        var rows = bucket.Rows;
        if (_validateIntervals)
        {
            var order = Order.Compare(start, end);
            if (order > 0)
                return new(this, rows, 0, end, replay: true);
            if (order == 0)
                return default;
        }
        var first = Volatile.Read(ref bucket.First);
        if (first > 0 && Order.Compare(_upper(rows[first - 1]), start) >= _upperLimit)
            first = Locate(rows, start, 0, first);
        else if (first < rows.Count && Order.Compare(_upper(rows[first]), start) < _upperLimit)
        {
            first++;
            if (first < rows.Count && Order.Compare(_upper(rows[first]), start) < _upperLimit)
                first = Locate(rows, start, first + 1, rows.Count);
        }
        Volatile.Write(ref bucket.First, first);
        return new(this, rows, first, end);
    }

    private int Locate(List<TRow> rows, TKey start, int first, int last)
    {
        while (first < last)
        {
            var mid = first + (last - first) / 2;
            if (Order.Compare(_upper(rows[mid]), start) < _upperLimit)
                first = mid + 1;
            else
                last = mid;
        }
        return first;
    }

    public struct Matches
    {
        private PairedRangeIndex<TRow, TKey>.Matches _indexed;
        private readonly PartitionedRangeIndex<TRow, TPartition, TKey>? _owner;
        private readonly List<TRow>? _rows;
        private readonly TKey _end;
        private readonly bool _replay;
        private int _position;

        internal Matches(PairedRangeIndex<TRow, TKey>.Matches indexed)
        {
            _indexed = indexed;
            _end = default!;
        }

        internal Matches(
            PartitionedRangeIndex<TRow, TPartition, TKey> owner,
            List<TRow> rows,
            int first,
            TKey end,
            bool replay = false
        )
        {
            _replay = replay;
            _owner = owner;
            _rows = rows;
            _position = first - 1;
            _end = end;
        }

        public readonly Matches GetEnumerator() => this;

        public readonly TRow Current => _rows is null ? _indexed.Current : _rows[_position];

        public bool MoveNext()
        {
            if (_rows is null)
                return _indexed.MoveNext();
            if (++_position >= _rows.Count)
                return false;
            if ((_position & 1023) == 1023)
                _owner!._token.ThrowIfCancellationRequested();
            return _replay || Order.Compare(_owner!._lower(_rows[_position]), _end) < _owner._lowerLimit;
        }
    }
}

public static partial class EvaluationHelper
{
    public static PartitionedRangeIndex<T, TPartition, TKey> CreatePairedRangeIndex<T, TPartition, TKey>(
        IEnumerable<IReadOnlyList<T>> chunks,
        Func<T, TPartition> partition,
        Func<T, TKey> upper,
        BinaryOpKind upperKind,
        Func<T, TKey> lower,
        BinaryOpKind lowerKind,
        CancellationToken token,
        bool validateIntervals = false
    )
        where T : class =>
        new(FlattenPartitionChunks(chunks), partition, upper, upperKind, lower, lowerKind, token, validateIntervals);

    public static PartitionedRangeIndex<T, TPartition, TKey> CreatePairedRangeIndex<T, TPartition, TKey>(
        IEnumerable<T> rows,
        Func<T, TPartition> partition,
        Func<T, TKey> upper,
        BinaryOpKind upperKind,
        Func<T, TKey> lower,
        BinaryOpKind lowerKind,
        CancellationToken token,
        bool validateIntervals = false
    )
        where T : class => new(rows, partition, upper, upperKind, lower, lowerKind, token, validateIntervals);

    private static IEnumerable<T> FlattenPartitionChunks<T>(IEnumerable<IReadOnlyList<T>> chunks)
    {
        foreach (var chunk in chunks)
            if (chunk is not null)
                for (var i = 0; i < chunk.Count; i++)
                    yield return chunk[i];
    }
}
