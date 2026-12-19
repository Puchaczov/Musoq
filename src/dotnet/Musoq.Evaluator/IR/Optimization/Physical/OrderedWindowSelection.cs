using System.Collections.Generic;
using System.Linq;
using Musoq.Evaluator.IR.Bindings;
using Musoq.Evaluator.IR.Expressions;
using Musoq.Evaluator.IR.Physical;
using Musoq.Evaluator.IR.Physical.Nodes;
using Musoq.Parser.Nodes;
using Musoq.Plugins;
using Musoq.Schema;

namespace Musoq.Evaluator.IR.Optimization.Physical;

internal static class OrderedWindowSelection
{
    private const int MaxLookback = 4096;
    private const int MaxAggregateLookback = 7;

    internal static PhysicalProjectNode Select(
        PhysicalProjectNode project,
        GlobalOrdering order,
        IReadOnlyDictionary<string, SourcePlanResult> sources
    )
    {
        if (
            project.IsDistinct
            || project.Input
                is not PhysicalWindowNode
                {
                    Input: PhysicalMaterializeNode { Input: PhysicalSchemaScanNode { SourceContextId: { } id } scan },
                    Registrations: { Length: > 0 } windows
                }
            || !sources.TryGetValue(id, out var result)
            || !result.GuaranteedOrderIsUnique
            || result.AcceptedOrderBy.Count != 0
            || order.Keys.Count != result.GuaranteedOrder.Count
            || project.Fields.Any(field =>
                field.Expression is not (ColumnRef { Stability: ColumnStability.Stable } or WindowFunctionRef)
            )
        )
            return project;

        // A prefix can satisfy ORDER BY while still containing peers. Positional windows need
        // the complete unique key so they never observe a different tie permutation.
        var selected = new WindowRegistration[windows.Length];
        for (var i = 0; i < windows.Length; i++)
        {
            var window = windows[i];
            if (
                window.PartitionKeys.Length != windows[0].PartitionKeys.Length
                || !MatchesOrder(window, order)
                || SelectOperation(window) is not { } operation
            )
                return project;

            selected[i] = window with { Streaming = operation };
        }

        return new PhysicalProjectNode(project.Fields, new PhysicalWindowNode(selected, scan));
    }

    private static bool MatchesOrder(WindowRegistration window, GlobalOrdering order)
    {
        var offset = window.PartitionKeys.Length;
        if (offset > 1 || window.OrderKeys.Length == 0 || offset + window.OrderKeys.Length != order.Keys.Count)
            return false;
        if (
            offset == 1
            && (
                window.PartitionKeys[0] is not ColumnRef key
                || !order.Keys[0].Matches(key)
                || !IsSupportedValue(key.ReturnType)
            )
        )
            return false;
        return new GlobalOrdering(order.Origin, order.Keys.Skip(offset).ToArray()).Satisfies(window.OrderKeys);
    }

    private static bool IsSupportedValue(Type type)
    {
        var value = Nullable.GetUnderlyingType(type) ?? type;
        return value == typeof(int) || value == typeof(long) || value == typeof(decimal);
    }

    private static StreamingWindow? SelectOperation(WindowRegistration window)
    {
        if (window.Function?.DeclaringType != typeof(LibraryBase) || window.FilterPredicate is not null)
            return null;

        var name = window.Function.Name;
        if (name == nameof(LibraryBase.RowNumber) && window.Frame is null && window.ValueArguments.Length == 0)
            return new(StreamingWindowKind.RowNumber, null);

        if (
            window.ValueArguments
                is not [ColumnRef { Stability: ColumnStability.Stable, IsNullSafePath: false } value, ..]
            || !IsSupportedValue(value.ReturnType)
        )
            return null;

        if (name == nameof(LibraryBase.Lag) && window.Frame is null)
        {
            var distance = window.ValueArguments switch
            {
                [_] => 1,
                [_, Literal { Value: int offset }] => offset,
                _ => -1,
            };
            return distance is >= 0 and <= MaxLookback ? new(StreamingWindowKind.Lag, distance) : null;
        }

        if (window.ValueArguments.Length != 1)
            return null;

        int? lookback = null;
        if (window.Frame is { } frame)
        {
            if (frame.End.BoundType != WindowFrameBoundType.CurrentRow)
                return null;
            lookback = frame.Start.BoundType switch
            {
                WindowFrameBoundType.UnboundedPreceding => null,
                WindowFrameBoundType.CurrentRow => 0,
                WindowFrameBoundType.OffsetPreceding when frame.FrameType == WindowFrameType.Rows => frame.Start.Offset,
                _ => -1,
            };
            if (lookback is < 0 or > MaxLookback)
                return null;
        }

        // Re-evaluate only small frames in source order. Subtracting the outgoing
        // value would change checked overflow, decimal rounding and null behavior.
        return name switch
        {
            nameof(LibraryBase.FirstValue) => new(StreamingWindowKind.FirstValue, lookback),
            nameof(LibraryBase.Count) when lookback is null or <= MaxAggregateLookback => new(
                StreamingWindowKind.Count,
                lookback
            ),
            nameof(LibraryBase.Sum) when lookback is null or <= MaxAggregateLookback => new(
                StreamingWindowKind.Sum,
                lookback
            ),
            _ => null,
        };
    }
}
