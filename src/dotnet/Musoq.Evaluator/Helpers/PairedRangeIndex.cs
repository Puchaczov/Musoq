using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;
using Musoq.Evaluator.IR.Expressions;

namespace Musoq.Evaluator.Helpers;

// Upper is compared against the left start, Lower against the left end.
// The keys need not describe a valid interval. Keep original ordinals for ties.
public sealed class PairedRangeIndex<TRow, TKey>
    where TRow : class
{
    internal readonly record struct Entry(TKey Upper, TKey Lower, TRow Row, int Ordinal);

    private readonly List<Entry> _rows;
    private readonly TKey[] _minima;
    private readonly bool _validateIntervals;
    private readonly bool _scanAll;
    private readonly bool _includeUpper;
    private readonly bool _includeLower;
    private readonly CancellationToken _token;
    private static readonly Comparer<TKey> Order = Comparer<TKey>.Default;

    internal PairedRangeIndex(
        List<Entry> rows,
        BinaryOpKind upper,
        BinaryOpKind lower,
        CancellationToken token,
        bool validateIntervals = false
    )
    {
        _token = token;
        _includeUpper = upper == BinaryOpKind.LessOrEqual;
        _includeLower = lower == BinaryOpKind.GreaterOrEqual;
        token.ThrowIfCancellationRequested();
        _validateIntervals = validateIntervals;
        if (validateIntervals)
        {
            // A reversed interval can fall outside both index bounds. Replay
            // the original predicate in input order, including semi join exits.
            for (var i = 0; i < rows.Count; i++)
            {
                if ((i & 1023) == 0)
                    token.ThrowIfCancellationRequested();
                if (Order.Compare(rows[i].Lower, rows[i].Upper) <= 0)
                    continue;
                _scanAll = true;
                _rows = rows;
                _minima = [];
                return;
            }
        }
        if (!Ordered(rows, true))
            rows.Sort(
                static (a, b) =>
                {
                    var order = Order.Compare(a.Upper, b.Upper);
                    return order == 0 ? a.Ordinal.CompareTo(b.Ordinal) : order;
                }
            );
        _rows = rows;
        // A nondecreasing lower key makes each result contiguous. An empty
        // directory encodes this invariant, including the empty input.
        if (Ordered(rows, false))
        {
            _minima = [];
            return;
        }
        // Implicit segment tree. Each internal node summarizes the smallest
        // lower key in its subtree. Leaves live in the sorted row array.
        _minima = new TKey[_rows.Count];
        for (var i = _rows.Count - 1; i > 0; --i)
        {
            if ((i & 1023) == 0)
                token.ThrowIfCancellationRequested();
            var a = Minimum(i * 2);
            var b = Minimum(i * 2 + 1);
            _minima[i] = Order.Compare(a, b) <= 0 ? a : b;
        }
    }

    private static bool Ordered(List<Entry> rows, bool upper)
    {
        for (var i = 1; i < rows.Count; i++)
        {
            var a = rows[i - 1];
            var b = rows[i];
            if (Order.Compare(upper ? a.Upper : a.Lower, upper ? b.Upper : b.Lower) > 0)
                return false;
        }
        return true;
    }

    private TKey Minimum(int node) => node < _rows.Count ? _minima[node] : _rows[node - _rows.Count].Lower;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Matches Find(TKey start, TKey end)
    {
        if (start is null || end is null)
            return default;
        if (_validateIntervals && (_scanAll || Order.Compare(start, end) > 0))
            return new(this, 0, end, true);
        var lo = 0;
        var hi = _rows.Count;
        while (lo < hi)
        {
            var mid = lo + (hi - lo) / 2;
            if (Order.Compare(_rows[mid].Upper, start) < (_includeUpper ? 0 : 1))
                lo = mid + 1;
            else
                hi = mid;
        }
        return new(this, lo, end);
    }

    // Visit the canonical subtrees of [first, count), in order. Never climb
    // above the end of the range when the leaf count is not a power of two.
    private int Next(int first, TKey end)
    {
        var count = _rows.Count;
        var limit = _includeLower ? 1 : 0;
        while (first < count)
        {
            var leaf = count + first;
            var size = leaf & -leaf;
            while (size > count - first)
                size >>= 1;
            var node = leaf / size;
            if (Order.Compare(Minimum(node), end) < limit)
            {
                while (node < count)
                {
                    node *= 2;
                    if (Order.Compare(Minimum(node), end) >= limit)
                        node++;
                }
                return node - count;
            }
            first += size;
        }
        return count;
    }

    public struct OrdinalMatches(Matches matches)
    {
        private Matches _matches = matches;

        public readonly OrdinalMatches GetEnumerator() => this;

        public readonly int Current => _matches.Ordinal;

        public bool MoveNext() => _matches.MoveNext();
    }

    public struct Matches
    {
        private readonly PairedRangeIndex<TRow, TKey>? _index;
        private readonly TKey _end;
        private readonly bool _scan;
        private int _position;

        internal Matches(PairedRangeIndex<TRow, TKey> index, int first, TKey end, bool scan = false)
        {
            _scan = scan;
            _index = index;
            _position = first - 1;
            _end = end;
        }

        public readonly Matches GetEnumerator() => this;

        public readonly OrdinalMatches Positions => new(this);

        public readonly TRow Current => _index!._rows[_position].Row;
        public readonly int Ordinal => _index!._rows[_position].Ordinal;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool MoveNext()
        {
            if (_index is null)
                return false;
            if (++_position >= _index._rows.Count)
                return false;
            if ((_position & 1023) == 1023)
                _index._token.ThrowIfCancellationRequested();
            if (_scan || Order.Compare(_index._rows[_position].Lower, _end) < (_index._includeLower ? 1 : 0))
                return true;
            if (_index._minima.Length == 0)
                return false;
            _position = _index.Next(_position + 1, _end);
            return _position < _index._rows.Count;
        }
    }
}

public static partial class EvaluationHelper
{
    public static PairedRangeIndex<T, TKey> CreatePairedRangeIndex<T, TKey>(
        IEnumerable<IReadOnlyList<T>> chunks,
        Func<T, TKey> upper,
        BinaryOpKind upperKind,
        Func<T, TKey> lower,
        BinaryOpKind lowerKind,
        CancellationToken token,
        bool validateIntervals = false
    )
        where T : class
    {
        List<PairedRangeIndex<T, TKey>.Entry> entries = [];
        var ordinal = 0;
        // Keep completed chunks until we know the exact final capacity. Growing
        // a single large list geometrically copies every prior key repeatedly.
        List<List<PairedRangeIndex<T, TKey>.Entry>>? blocks = null;
        var completed = 0;
        foreach (var chunk in chunks)
        {
            if (chunk is null)
                continue;
            if (entries.Count >= 4096)
            {
                (blocks ??= []).Add(entries);
                completed = checked(completed + entries.Count);
                entries = [];
            }
            entries.EnsureCapacity(checked(entries.Count + chunk.Count));
            for (var i = 0; i < chunk.Count; i++)
                AddPairedRangeEntry(entries, chunk[i], ordinal++, upper, lower, token);
        }
        if (blocks is not null)
        {
            var combined = new List<PairedRangeIndex<T, TKey>.Entry>(checked(completed + entries.Count));
            foreach (var block in blocks)
                combined.AddRange(block);
            combined.AddRange(entries);
            entries = combined;
        }
        return new(entries, upperKind, lowerKind, token, validateIntervals);
    }

    public static PairedRangeIndex<T, TKey> CreatePairedRangeIndex<T, TKey>(
        IEnumerable<T> rows,
        Func<T, TKey> upper,
        BinaryOpKind upperKind,
        Func<T, TKey> lower,
        BinaryOpKind lowerKind,
        CancellationToken token,
        bool validateIntervals = false
    )
        where T : class
    {
        List<PairedRangeIndex<T, TKey>.Entry> entries = [];
        var ordinal = 0;
        foreach (var row in rows)
            AddPairedRangeEntry(entries, row, ordinal++, upper, lower, token);
        return new(entries, upperKind, lowerKind, token, validateIntervals);
    }

    private static void AddPairedRangeEntry<T, TKey>(
        List<PairedRangeIndex<T, TKey>.Entry> entries,
        T row,
        int ordinal,
        Func<T, TKey> upper,
        Func<T, TKey> lower,
        CancellationToken token
    )
        where T : class
    {
        if ((ordinal & 1023) == 0)
            token.ThrowIfCancellationRequested();
        if (row is null)
            return;
        var hi = upper(row);
        var lo = lower(row);
        if (hi is not null && lo is not null)
            entries.Add(new(hi, lo, row, ordinal));
    }
}
