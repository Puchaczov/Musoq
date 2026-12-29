using System.Buffers;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace Musoq.Runtime.Helpers;

internal static class IntegerRecordOrdering
{
    internal static void SortIfUnordered<T>(List<T> records, IComparer<T> comparer, Func<T, int> key, bool descending)
    {
        // Two entries per row, at most one 64 MiB rental. Small lists stay on the comparison path.
        if (records.Count is < 4096 or > 4_194_304)
        {
            EvaluationHelper.SortRecordsIfUnordered(records, comparer);
            return;
        }

        var values = CollectionsMarshal.AsSpan(records);
        var inversions = 0;
        for (var i = 1; i < values.Length; i++)
        {
            if (comparer.Compare(values[i - 1], values[i]) <= 0)
                continue;
            if (++inversions > 8)
            {
                Sort(values, key, descending);
                return;
            }
        }

        // Preserve the existing insertion repair for a handful of out-of-order records.
        if (inversions != 0)
            EvaluationHelper.SortRecordsIfUnordered(records, comparer);
    }

    private static void Sort<T>(Span<T> records, Func<T, int> key, bool descending)
    {
        var count = records.Length;
        var buffer = ArrayPool<ulong>.Shared.Rent(count * 2);
        try
        {
            var keys = buffer.AsSpan(0, count);
            var scratch = buffer.AsSpan(count, count);
            var sign = descending ? int.MaxValue : int.MinValue;
            uint varying = 0;
            for (var i = 0; i < count; ++i)
            {
                var value = unchecked((uint)(key(records[i]) ^ sign));
                keys[i] = ((ulong)value << 32) | (uint)i;
                varying |= value ^ (uint)(keys[0] >> 32);
            }

            // Stable least-significant-byte passes. Skip bytes shared by the whole range.
            for (var shift = 0; shift < 32; shift += 8)
            {
                if (((varying >> shift) & 255) == 0)
                    continue;
                Distribute(keys, scratch, shift + 32);
                var swap = keys;
                keys = scratch;
                scratch = swap;
            }

            ApplyPermutation(records, keys);
        }
        finally
        {
            ArrayPool<ulong>.Shared.Return(buffer);
        }
    }

    private static void Distribute(ReadOnlySpan<ulong> source, Span<ulong> target, int shift)
    {
        Span<int> offsets = stackalloc int[256];
        offsets.Clear();
        foreach (var item in source)
            offsets[(int)((item >> shift) & 255)]++;
        var start = 0;
        for (var i = 0; i < offsets.Length; i++)
        {
            var count = offsets[i];
            offsets[i] = start;
            start += count;
        }
        foreach (var item in source)
            target[offsets[(int)((item >> shift) & 255)]++] = item;
    }

    // Follow each cycle once, marking visited positions with the identity permutation.
    private static void ApplyPermutation<T>(Span<T> records, Span<ulong> positions)
    {
        for (var i = 0; i < positions.Length; i++)
        {
            var source = unchecked((int)positions[i]);
            if (source == i)
                continue;
            var saved = records[i];
            var destination = i;
            while (source != i)
            {
                records[destination] = records[source];
                positions[destination] = (uint)destination;
                destination = source;
                source = unchecked((int)positions[destination]);
            }
            records[destination] = saved;
            positions[destination] = (uint)destination;
        }
    }
}
