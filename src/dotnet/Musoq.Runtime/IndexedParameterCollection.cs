using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading;

namespace Musoq.Runtime;

// Only immutable Int32 and ordinal string snapshots use this index. The ordered
// array remains authoritative for enumeration, duplicates and null semantics.
internal sealed class IndexedParameterCollection<T>(T[] values, bool containsNull) : ReadOnlyCollection<T>(values)
{
    // Vectorized integer scans take more probes to amortize a hash table.
    private int _remainingScans = typeof(T) == typeof(int) ? 256 : 64;
    private HashSet<T>? _index;
    private int _indexed;

    internal bool? Matches(T value)
    {
        var items = (T[])Items;
        if (Volatile.Read(ref _indexed) == items.Length)
            return Result(_index!.Contains(value));
        if (typeof(T) == typeof(string) && EqualityComparer<T>.Default.Equals(items[0], value))
            return true;
        return Scan(items, value);
    }

    private bool? Scan(T[] items, T value)
    {
        bool found;
        var prefix = items.Length / 4;
        if (items is int[] integers && value is int key)
        {
            if (integers.AsSpan(0, prefix).Contains(key))
                return true;
            found = integers.AsSpan(prefix).Contains(key);
        }
        else
        {
            var position = Array.IndexOf(items, value);
            if (position >= 0 && position < prefix)
                return true;
            found = position >= 0;
        }

        if (Interlocked.Decrement(ref _remainingScans) == 0)
            ExtendIndex(items);
        return Result(found);
    }

    private bool? Result(bool found) =>
        found ? true
        : containsNull ? null
        : false;

    private void ExtendIndex(T[] items)
    {
        // Only the probe that reached zero writes. Concurrent probes continue
        // scanning until publication. Bound work between query cancellation checks.
        const int batchSize = 4096;
        var index = _index ??= new HashSet<T>(Math.Min(items.Length, 16384));
        var end = _indexed + Math.Min(batchSize, items.Length - _indexed);
        for (var i = _indexed; i < end; i++)
            index.Add(items[i]);

        Volatile.Write(ref _indexed, end);
        if (end < items.Length)
            Volatile.Write(ref _remainingScans, 1);
    }
}
