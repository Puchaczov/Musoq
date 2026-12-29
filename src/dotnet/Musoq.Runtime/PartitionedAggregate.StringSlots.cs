using System.Buffers;
using System.Collections.Generic;
using System.Threading;

namespace Musoq.Runtime;

internal sealed partial class PartitionReduction<TRow, TKey, TGroup, TOperations>
{
    // Providers join their workers before returning, including when a partition was
    // rejected or a worker failed. Only outstanding rentals need scan-wide tracking.
    private List<Partial>? _hinted;

    private void RetireOutstandingHints()
    {
        while (_hinted is { Count: > 0 } active)
            active[^1].Retire();
    }

    private sealed partial class Partial
    {
        private const int SlotCount = 4096;
        private StringSlot[]? _stringSlots;
        private bool _skipHints;

        public bool AcceptsStringKeyHints => typeof(TKey) == typeof(string);

        private TGroup? FindByHint(TKey key, string text, int hint)
        {
            if (_stringSlots is null && (_skipHints || !TryRentStringSlots()))
                return FindGroup(key);

            // Pool slots can collide or be reused. Only the same immutable string can bypass
            // the dictionary. A different instance, including an equal one, uses ordinary equality.
            ref var entry = ref _stringSlots![hint & (SlotCount - 1)];
            if (ReferenceEquals(text, entry.Text))
                return entry.Group;

            var group = FindGroup(key);
            if (group is not null)
                entry = new StringSlot(text, group);
            return group;
        }

        private bool TryRentStringSlots()
        {
            var slots = ArrayPool<StringSlot>.Shared.Rent(SlotCount);
            if (!ReserveBytes(64L + 2L * IntPtr.Size * slots.Length))
            {
                ArrayPool<StringSlot>.Shared.Return(slots, clearArray: true);
                _skipHints = true;
                return false;
            }
            Array.Clear(slots);
            _stringSlots = slots;
            var active = LazyInitializer.EnsureInitialized(ref owner._hinted);
            lock (active)
                active.Add(this);
            return true;
        }

        private void ReleaseStringSlots()
        {
            if (_stringSlots is null)
                return;
            var active = owner._hinted!;
            lock (active)
                active.Remove(this);
            ArrayPool<StringSlot>.Shared.Return(_stringSlots, clearArray: true);
            _stringSlots = null;
        }

        private readonly record struct StringSlot(string Text, TGroup Group);
    }
}
