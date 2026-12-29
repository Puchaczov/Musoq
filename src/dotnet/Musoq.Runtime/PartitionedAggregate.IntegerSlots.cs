using System.Numerics;
using System.Runtime.CompilerServices;

namespace Musoq.Runtime;

internal sealed partial class PartitionReduction<TRow, TKey, TGroup, TOperations>
{
    private sealed partial class Partial
    {
        private TGroup?[]? _integerGroups;
        private int _origin;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private ref TGroup? FindSlot(TKey key)
        {
            if (typeof(TKey) == typeof(int) && key is int value)
            {
                if (Rows == 0 && _capacityHint is >= 8 and <= 1024)
                    TryAllocateIntegerSlots(value);
                if (_integerGroups is { } groups)
                {
                    var offset = unchecked((uint)(value - _origin));
                    if (offset < (uint)groups.Length)
                        return ref groups[offset];
                }
            }

            return ref _local.FindOrAdd(key);
        }

        // Choose at most one aligned range on the first row. Never relocate it, so
        // a key cannot cross between the slots and the dictionary within a partition.
        private void TryAllocateIntegerSlots(int first)
        {
            var size = (int)BitOperations.RoundUpToPowerOf2((uint)_capacityHint);
            if (!ReserveBytes(64L + size * IntPtr.Size))
                return;
            _origin = first & -size;
            _integerGroups = new TGroup?[size];
        }
    }
}
