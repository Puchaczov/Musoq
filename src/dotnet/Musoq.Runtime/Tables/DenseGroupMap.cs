using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Musoq.Runtime.Tables;

/// <summary>
/// Serial grouped COUNT lookup for generated queries. The default value represents
/// an empty slot. Store either a group reference or a one-based ordinal into the
/// finalization list. The caller retains first-seen order and the SQL null group.
/// </summary>
public sealed class DenseGroupMap<TGroup>
{
    // 128 direct entries for either references or ordinals. The existing finalization
    // list tracks occupied slots. Neither capacity nor index depends on a range estimate.
    private const int Capacity = 1024 / sizeof(long);
    private readonly TGroup?[] _slots = new TGroup?[Capacity];
    private Dictionary<int, TGroup>? _overflow;

    /// <summary>Initialize an empty slot before the next lookup. Overflow dictionary growth invalidates the reference.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ref TGroup? Slot(int key)
    {
        // Unsigned comparison rejects both tails, including wrapped int.MaxValue.
        var index = unchecked((uint)(key + 16));
        if (index < Capacity)
            return ref _slots[index];

        return ref CollectionsMarshal.GetValueRefOrAddDefault(_overflow ??= new(), key, out _);
    }
}
