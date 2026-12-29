using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Musoq.Runtime;

internal sealed partial class PartitionReduction<TRow, TKey, TGroup, TOperations>
{
    // A direct string dictionary can use the runtime's optimized ordinal comparer.
    // The null group still participates in first-seen ordering through the caller.
    private sealed class GroupIndex
    {
        private readonly Dictionary<string, TGroup>? _strings;
        private readonly Dictionary<ValueTuple<TKey>, TGroup>? _other;
        private TGroup? _nullGroup;

        internal GroupIndex()
        {
            if (typeof(TKey) == typeof(string))
                _strings = [];
            else
                _other = [];
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal ref TGroup? FindOrAdd(TKey key)
        {
            if (_strings is null)
                return ref CollectionsMarshal.GetValueRefOrAddDefault(_other!, ValueTuple.Create(key), out _);
            if (key is not string text)
                return ref _nullGroup;
            return ref CollectionsMarshal.GetValueRefOrAddDefault(_strings, text, out _);
        }

        internal void EnsureCapacity(int capacity)
        {
            _strings?.EnsureCapacity(capacity);
            _other?.EnsureCapacity(capacity);
        }

        internal void Clear()
        {
            _strings?.Clear();
            _other?.Clear();
            _nullGroup = null;
        }
    }
}
