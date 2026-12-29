using System.Collections.Generic;
using System.Threading;

namespace Musoq.Runtime;

internal sealed partial class PartitionReduction<TRow, TKey, TGroup, TOperations>
{
    private readonly record struct GroupBuffer(GroupIndex Index, List<KeyValuePair<TKey, TGroup>> Slots);

    private readonly IReusablePartitionGroups<TGroup>? _resetPartial;
    private readonly Stack<GroupBuffer>? _buffers;
    private long _idleBytes;

    private Partial CreatePartial()
    {
        var previous = Volatile.Read(ref _lastGroupCount);
        var hint = Math.Min(previous, MinimumGroupSample);
        // A value buffer must be recycled from the first partition onward. Unlike a
        // mergeable group, it can never become an output group by ownership transfer.
        if (
            _buffers is null
            || ((previous is 0 or > MinimumGroupSample) && _resetPartial is not IPartitionBufferFactory<TGroup>)
        )
            return new Partial(this, hint, false, null);

        lock (_buffers)
        {
            if (_buffers.TryPop(out var buffer))
            {
                _idleBytes -= buffer.Slots.Count * _groupBytes;
                return new Partial(this, hint, true, buffer);
            }
        }
        return new Partial(this, hint, true, null);
    }

    private long ReturnBuffer(GroupIndex index, List<KeyValuePair<TKey, TGroup>> slots, int count, long rows)
    {
        if (count == 0 || count * 2L > rows || slots.Count > MinimumGroupSample)
            return 0;

        // Reset only active slots. Unused slots were cleared when their last lease ended.
        // Neither the lookup table nor the working states may retain keys or output objects.
        var bytes = slots.Count * _groupBytes;
        const long idleLimit = PartialStateBudget / 2;
        if (bytes > idleLimit)
            return 0;
        for (var i = 0; i < count; i++)
        {
            var group = slots[i].Value;
            _resetPartial!.ResetPartial(group);
            slots[i] = new(default!, group);
        }

        lock (_buffers!)
        {
            if (_idleBytes + bytes > idleLimit || _buffers.Count >= 64)
                return 0;
            _buffers.Push(new GroupBuffer(index, slots));
            _idleBytes += bytes;
        }
        // Keep the fixed allocation in the common reservation until the next lease ends.
        return bytes;
    }
}
