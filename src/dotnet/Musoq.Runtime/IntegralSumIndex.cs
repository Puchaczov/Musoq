using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Musoq.Runtime;

// Allocate dense pages only after observing enough distinct keys in the corresponding range.
// The first-seen list includes null groups and groups that never receive a non-null input.
internal sealed class IntegralSumIndex
{
    private const int Width = 1024;
    private const int MaximumPages = 16 * 1024;
    private const int PromotionCount = Width / 8;
    private readonly Page[] _pages;
    private Dictionary<int, Cell>? _other;

    internal IntegralSumIndex(int modulus)
    {
        _pages = new Page[Math.Min((modulus - 1) / Width + 1, MaximumPages)];
        _pages[0].Dense = new Cell[Math.Min(Width, modulus)];
    }

    internal List<int> Keys { get; } = [];

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void Add(int key, bool present, long value)
    {
        ref var slot = ref Find(key);
        if (!slot.Seen)
        {
            Keys.Add(key);
            slot.Seen = true;
        }
        if (present)
        {
            slot.Value = checked(slot.Value + value);
            slot.Present = true;
        }
    }

    internal long? Total(int key)
    {
        ref var slot = ref Find(key);
        return slot.Present ? slot.Value : null;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private ref Cell Find(int key)
    {
        var index = (uint)key / Width;
        if (index >= _pages.Length)
            return ref CollectionsMarshal.GetValueRefOrAddDefault(_other ??= [], key, out _);
        ref var page = ref _pages[index];
        var offset = key & (Width - 1);
        if (page.Dense is { } cells)
            return ref cells[offset];
        return ref page.FindSparse(offset);
    }

    private struct Cell
    {
        internal long Value;
        internal bool Seen;
        internal bool Present;
    }

    private struct Page
    {
        internal Cell[]? Dense;
        private Dictionary<int, Cell>? _sparse;

        internal ref Cell FindSparse(int offset)
        {
            _sparse ??= [];
            if (_sparse.Count < PromotionCount)
                return ref CollectionsMarshal.GetValueRefOrAddDefault(_sparse, offset, out _);
            Dense = new Cell[Width];
            foreach (var pair in _sparse)
                Dense[pair.Key] = pair.Value;
            _sparse = null;
            return ref Dense[offset];
        }
    }
}
