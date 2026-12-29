using System.Buffers;
using System.Numerics;

namespace Musoq.Runtime.Helpers;

public sealed class WindowIntOrderBuilder(int rowCount)
{
    private readonly int[] _indices = new int[rowCount];
    private readonly int[] _orderKeys = new int[rowCount];
    private int _addedCount;
    private WindowPartitionSet? _sortedPartitions;
    private bool _hasSortedPartitions;
    private bool _sortedDescending;

    public int[] OrderKeys => _orderKeys;

    public void Add(int orderKey, int rowIndex)
    {
        _orderKeys[rowIndex] = orderKey;
        _indices[_addedCount++] = rowIndex;
    }

    public WindowPartitionSet ToSortedPartitionSet(bool descending)
    {
        EnsureComplete();

        if (_hasSortedPartitions && _sortedDescending == descending && _sortedPartitions != null)
            return _sortedPartitions;

        var indices = (int[])_indices.Clone();
        var partitions = new WindowPartitionSet(rowCount, indices, [0], [rowCount]);
        if (!IsStrictlyOrdered(indices, _orderKeys, descending))
            Sort(partitions, descending);
        _sortedPartitions = partitions;
        _sortedDescending = descending;
        _hasSortedPartitions = true;
        return partitions;
    }

    // A paired sort can permute equal keys. Only skip it for strictly ordered,
    // contiguous input, even when the caller supplied positions out of order.
    private static bool IsStrictlyOrdered(ReadOnlySpan<int> positions, ReadOnlySpan<int> keys, bool descending)
    {
        if (positions.Length <= 1)
            return true;
        if (positions[0] != 0)
            return false;

        var index = 1;
        if (Vector.IsHardwareAccelerated)
        {
            var width = Vector<int>.Count;
            var expected = Vector<int>.Indices + Vector<int>.One;
            for (; index <= positions.Length - width; index += width)
            {
                if (new Vector<int>(positions[index..]) != expected)
                    return false;
                var previous = new Vector<int>(keys[(index - 1)..]);
                var current = new Vector<int>(keys[index..]);
                if (descending ? !Vector.GreaterThanAll(previous, current) : !Vector.LessThanAll(previous, current))
                    return false;
                expected += new Vector<int>(width);
            }
        }

        for (; index < positions.Length; index++)
            if (
                positions[index] != index
                || (descending ? keys[index - 1] <= keys[index] : keys[index - 1] >= keys[index])
            )
                return false;
        return true;
    }

    private void Sort(WindowPartitionSet partitions, bool descending)
    {
        var indices = partitions.Indices;
        var sortKeys = ArrayPool<uint>.Shared.Rent(indices.Length);
        try
        {
            for (var index = 0; index < indices.Length; index++)
            {
                var sortKey = (uint)(_orderKeys[indices[index]] ^ int.MinValue);
                sortKeys[index] = descending ? ~sortKey : sortKey;
            }

            Array.Sort(sortKeys, indices, 0, indices.Length);
        }
        finally
        {
            ArrayPool<uint>.Shared.Return(sortKeys);
        }
    }

    private void EnsureComplete()
    {
        if (_addedCount != rowCount)
            throw new InvalidOperationException("Window int order builder must receive exactly rowCount rows.");
    }
}
