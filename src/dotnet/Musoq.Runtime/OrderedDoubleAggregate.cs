using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;
using Musoq.Schema.DataSources;

namespace Musoq.Runtime;

/// <summary>Generated operations for an ordered reduction over one stable floating-point column.</summary>
public interface IOrderedDoubleOperations<TRow, TKey, TGroup>
{
    TKey ReadKey(scoped in TRow row);
    double? ReadValue(scoped in TRow row);
    TGroup Create(TKey key);

    /// <summary>
    /// Fold non-null values in order. The first call per group and partition carries its
    /// entire row count, including nulls. Continuation pages carry zero additional rows.
    /// </summary>
    void Apply(TGroup group, scoped ReadOnlySpan<double> values, long rows);
}

// A buffer cannot be published as a result, even for the first occurrence of a key.
internal interface IPartitionBufferFactory<TGroup> : IReusablePartitionGroups<TGroup>
    where TGroup : class
{
    long BufferBudget { get; }
    TGroup CreateBuffer(TGroup? firstInPartition);
}

/// <summary>Collect non-null values in workers, then fold them in source order for each key.</summary>
public static class OrderedDoubleAggregate<TRow, TKey, TGroup>
    where TGroup : class
{
    public static bool TryRun<TOperations>(
        RowSource<TRow> source,
        IEnumerable<IReadOnlyList<TRow>> chunks,
        QueryRunContext? context,
        CancellationToken token,
        string sourceId,
        int degree,
        long groupBytes,
        Func<TKey, long>? variableBytes,
        List<TGroup> output,
        TOperations operations
    )
        where TOperations : struct, IOrderedDoubleOperations<TRow, TKey, TGroup>
    {
        if (groupBytes <= 0)
            return false;

        var groups = new List<Group>();
        if (
            !PartitionReduction<TRow, TKey, Group, Operations<TOperations>>.TryRun(
                source,
                chunks,
                context,
                token,
                sourceId,
                degree,
                true,
                false,
                groupBytes,
                variableBytes,
                groups,
                new Operations<TOperations>(operations, new Pages(), token)
            )
        )
            return false;
        foreach (var group in groups)
            output.Add(group.State!);
        return true;
    }

    private const int PageSize = 128;
    private const long PageBudget = 48L * 1024 * 1024;

    [InlineArray(PageSize)]
    private struct PageValues
    {
        private double _element0;
    }

    private sealed class Page
    {
        public Page? Next;
        public PageValues Values;
    }

    private sealed class Pages
    {
        // Count every allocation against this scan, including pages held by idle reusable groups.
        private int _remaining = (int)(PageBudget / (PageSize * sizeof(double) + 96));

        public Page? Allocate() => Interlocked.Decrement(ref _remaining) >= 0 ? new Page() : null;
    }

    // The entire buffer is leased to one worker. Recycle pages across keys in the
    // same lease so changing key frequencies do not accumulate per-key high water marks.
    private sealed class PartitionPages(Pages budget)
    {
        private Page? _free;

        public Page? Rent()
        {
            if (_free is not { } page)
                return budget.Allocate();
            _free = page.Next;
            page.Next = null;
            return page;
        }

        public void Return(Page head, Page tail)
        {
            tail.Next = _free;
            _free = head;
        }
    }

    private sealed class Group(TGroup? state, PartitionPages? storage = null)
    {
        public readonly TGroup? State = state;
        public readonly PartitionPages? Storage = storage;
        public Page? Head;
        public Page? Tail;
        public int Used;
        public long Rows;
    }

    private readonly struct Operations<TOperations>(TOperations operations, Pages pages, CancellationToken token)
        : IPartitionedAggregateOperations<TRow, TKey, Group>,
            IPartitionBufferFactory<Group>
        where TOperations : struct, IOrderedDoubleOperations<TRow, TKey, TGroup>
    {
        public long BufferBudget => PageBudget;

        public Group CreateBuffer(Group? firstInPartition) =>
            new(null, firstInPartition?.Storage ?? new PartitionPages(pages));

        public TKey ReadKey(scoped in TRow row) => operations.ReadKey(in row);

        public Group Create(TKey key) => new(operations.Create(key));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Accumulate(scoped in TRow row, Group group, ref DecimalAggregationBounds bounds)
        {
            var value = operations.ReadValue(in row);
            if (group.State is { } state)
                return ApplySerial(state, value);

            group.Rows++;
            if (!value.HasValue)
                return true;

            var page = group.Tail;
            var index = group.Used;
            if (page is null || (uint)index >= PageSize)
                return AppendPage(group, value.GetValueOrDefault());

            page.Values[index] = value.GetValueOrDefault();
            group.Used = index + 1;
            return true;
        }

        private bool ApplySerial(TGroup state, double? value)
        {
            operations.Apply(state, value.HasValue ? [value.Value] : [], 1);
            return true;
        }

        private static bool AppendPage(Group group, double value)
        {
            var page = group.Storage!.Rent();
            if (page is null)
                return false;
            if (group.Tail is null)
                group.Head = page;
            else
                group.Tail.Next = page;
            group.Tail = page;
            page.Values[0] = value;
            group.Used = 1;
            return true;
        }

        public void Merge(Group target, Group partial)
        {
            // Count all input rows once, even when no non-null readings reach the fold.
            var rows = partial.Rows;
            if (partial.Tail is null)
            {
                token.ThrowIfCancellationRequested();
                operations.Apply(target.State!, [], rows);
                return;
            }
            for (var page = partial.Head!; ; page = page.Next!)
            {
                token.ThrowIfCancellationRequested();
                var last = page == partial.Tail;
                operations.Apply(target.State!, page.Values[..(last ? partial.Used : PageSize)], rows);
                if (last)
                    return;
                rows = 0;
            }
        }

        public void ResetPartial(Group group)
        {
            if (group.Tail is { } tail)
                group.Storage!.Return(group.Head!, tail);
            group.Head = null;
            group.Tail = null;
            group.Rows = 0;
            group.Used = 0;
        }
    }
}
