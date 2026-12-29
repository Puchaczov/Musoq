namespace Musoq.Runtime.Helpers;

public static partial class WindowFunctionHelpers
{
    public static WindowPartitionSet SortStructPartitionSet<T>(
        WindowPartitionSet partitions,
        T[] orderKeys,
        bool descending
    )
        where T : struct, IComparable<T>
    {
        ArgumentNullException.ThrowIfNull(partitions);
        var sorted = partitions.Copy();
        return SortStructPartitionSetInPlace(sorted, orderKeys, descending);
    }

    public static WindowPartitionSet SortStructPartitionSetInPlace<T>(
        WindowPartitionSet partitions,
        T[] orderKeys,
        bool descending
    )
        where T : struct, IComparable<T>
    {
        ArgumentNullException.ThrowIfNull(partitions);
        ArgumentNullException.ThrowIfNull(orderKeys);
        SortPartitionSetByStructKeys(partitions, orderKeys, descending);
        return partitions;
    }

    private static void SortPartitionSetByStructKeys<T>(WindowPartitionSet partitions, T[] orderKeys, bool descending)
        where T : struct, IComparable<T>
    {
        var indices = partitions.Indices;
        StructPartitionSortKey<T>[]? sortKeys = null;
        for (var partitionIndex = 0; partitionIndex < partitions.PartitionCount; partitionIndex++)
        {
            var count = partitions.GetLength(partitionIndex);
            if (count <= 1)
                continue;

            var positions = indices.AsSpan(partitions.GetStart(partitionIndex), count);
            if (IsStrictlyOrdered(positions, orderKeys, descending))
                continue;

            sortKeys ??= new StructPartitionSortKey<T>[LargestRemainingPartition(partitions, partitionIndex)];
            for (var index = 0; index < count; index++)
                sortKeys[index] = new StructPartitionSortKey<T>(orderKeys[positions[index]], descending);

            sortKeys.AsSpan(0, count).Sort(positions);
        }
    }

    internal static int LargestRemainingPartition(WindowPartitionSet partitions, int first)
    {
        var largest = partitions.GetLength(first);
        for (var index = first + 1; index < partitions.PartitionCount; index++)
            largest = Math.Max(largest, partitions.GetLength(index));

        return largest;
    }

    internal static bool IsStrictlyOrdered<T>(ReadOnlySpan<int> positions, T[] keys, bool descending)
        where T : struct, IComparable<T>
    {
        var previous = new StructPartitionSortKey<T>(keys[positions[0]], descending);
        for (var index = 1; index < positions.Length; index++)
        {
            var current = new StructPartitionSortKey<T>(keys[positions[index]], descending);
            // The paired sort can permute peers, which affects positional window functions.
            if (previous.CompareTo(current) >= 0)
                return false;
            previous = current;
        }

        return true;
    }

    private readonly struct StructPartitionSortKey<T>(T value, bool descending) : IComparable<StructPartitionSortKey<T>>
        where T : struct, IComparable<T>
    {
        private readonly T _value = value;
        private readonly bool _descending = descending;

        public int CompareTo(StructPartitionSortKey<T> other)
        {
            var comparison = _value.CompareTo(other._value);
            return _descending ? -comparison : comparison;
        }
    }
}
