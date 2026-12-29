using System.Collections.Generic;

namespace Musoq.Runtime.Helpers;

internal interface IJoinEntry<TKey>
{
    TKey Key { get; }
}

// An index takes ownership of a full buffer after sorting. Filtered inputs and
// buckets with spare capacity are trimmed so they retain only live entries.
internal sealed class JoinEntryBuffer<TKey, TEntry>(int upperBound = 0)
    where TEntry : struct, IJoinEntry<TKey>
{
    private TEntry[] _items = [];
    internal int Count { get; private set; }
    internal Span<TEntry> Entries => _items.AsSpan(0, Count);

    internal static JoinEntryBuffer<TKey, TEntry> ForRows<T>(IEnumerable<T> rows) =>
        new(
            rows switch
            {
                T[] array => array.Length,
                List<T> list => list.Count,
                _ => 0,
            }
        );

    internal static JoinEntryBuffer<TKey, TEntry> ForChunks<T>(IEnumerable<IReadOnlyList<T>> chunks) =>
        new(
            ArrayChunkRows.InspectStorage(chunks) is IReadOnlyList<T>[] stored
                ? EvaluationHelper.CountStoredArrayRows(stored)
                : 0
        );

    internal void Add(TEntry entry)
    {
        if (Count == _items.Length)
            EnsureCapacity(checked(Count + 1));
        _items[Count++] = entry;
    }

    internal void EnsureCapacity(int capacity)
    {
        if (capacity <= _items.Length)
            return;
        var grown = Math.Min(Array.MaxLength, Math.Max(4L, 2L * _items.Length));
        if (upperBound >= capacity)
            grown = Math.Min(grown, upperBound);
        Array.Resize(ref _items, Math.Max(capacity, (int)grown));
    }

    internal bool IsStrictlyIncreasing()
    {
        if (Count <= 1)
            return true;
        // Never introduce comparison calls for user-defined keys. Equal keys
        // still need the existing ordinal, tie-break and compaction rules.
        if (Count < 16 || !PrimitiveTypeResolver.IsPrimitiveType(typeof(TKey)))
            return false;
        var comparer = RowOrderingComparison.GetComparer<TKey>();
        for (var index = 1; index < Count; index++)
            if (comparer.Compare(_items[index - 1].Key, _items[index].Key) >= 0)
                return false;
        return true;
    }

    internal TEntry[] Finish() => Count == _items.Length ? _items : Entries.ToArray();
}
