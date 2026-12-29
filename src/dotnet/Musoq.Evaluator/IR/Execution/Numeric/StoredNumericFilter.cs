using System.Collections.Generic;
using System.Linq;

namespace Musoq.Evaluator.IR.Execution;

internal abstract record StoredNumericConsumer
{
    // Separate validity avoids the padding of nullable 64-bit values.
    internal static bool UsesValidityBitmap(ExecutionTypeRef type) =>
        type.StableId is "nullable<primitive:int64>" or "nullable<primitive:float64>";

    internal static StoredNumericConsumer? TryPlan(ExecutionPlan plan, int tableIndex, GeneratedRowShape shape)
    {
        var loops = plan
            .Body.Nodes.OfType<ExecutionForEach>()
            .Where(node => node.Source is ExecutionStoredTableRows rows && rows.TableIndex == tableIndex)
            .ToArray();
        if (
            loops.Length == 0
            || shape.Fields.Count > 8
            || ExecutionIrAnalysis
                .CollectExpressions<ExecutionStoredTableRows>(plan.Body)
                .Count(read => read.TableIndex == tableIndex) != loops.Length
            || ExecutionIrAnalysis
                .CollectExpressions<ExecutionStoredTable>(plan.Body)
                .Any(read => read.TableIndex == tableIndex)
        )
            return null;

        var result = loops.Length == 1 ? PlanLoop(loops[0], shape) : PlanReaders(loops, shape);
        return
            result != null && StoredTableColumnarBufferEligibility.HasColumnarProducer(plan, tableIndex, shape, out _)
            ? result
            : null;
    }

    private static StoredNumericConsumer? PlanLoop(ExecutionForEach loop, GeneratedRowShape shape)
    {
        var last = loop.Body.Nodes.LastOrDefault();
        var bindings = new StoredNumericBindings(shape, loop.Item.Name, last is ExecutionIf);
        return last switch
        {
            ExecutionIf { Body.Nodes: [ExecutionAppendRow { Contexts.Count: 0 } append] } conditional =>
                StoredNumericFilter.FromLoop(loop.Body, conditional, append, bindings),
            ExecutionAggregateSet when shape.Fields.All(field => StoredNumericBindings.Supported(field.Type)) =>
                StoredNumericAggregates.FromLoop(loop.Body, bindings),
            _ => null,
        };
    }

    private static StoredNumericConsumers? PlanReaders(ExecutionForEach[] loops, GeneratedRowShape shape)
    {
        var readers = new List<StoredNumericReader>();
        var aliases = new HashSet<string>(StringComparer.Ordinal);
        foreach (var loop in loops)
        {
            if (!aliases.Add(loop.Item.Name) || PlanLoop(loop, shape) is not StoredNumericFilter filter)
                return null;
            readers.Add(new StoredNumericReader(loop.Item.Name, readers.Count, filter));
        }
        return new StoredNumericConsumers(ExecutionIrCollections.Freeze(readers));
    }
}

internal sealed record StoredNumericReader(string Alias, int Index, StoredNumericFilter Filter);

internal sealed record StoredNumericConsumers(IReadOnlyList<StoredNumericReader> Readers) : StoredNumericConsumer
{
    internal StoredNumericReader For(string alias) => Readers.Single(reader => reader.Alias == alias);
}

internal sealed record StoredNumericFilter(
    NumericPredicate Predicate,
    ExecutionBlock MatchedBody,
    IReadOnlyList<NumericParameter> Parameters
) : StoredNumericConsumer
{
    internal static StoredNumericFilter? FromLoop(
        ExecutionBlock body,
        ExecutionIf conditional,
        ExecutionAppendRow append,
        StoredNumericBindings bindings
    )
    {
        var prefix = body.Nodes.SkipLast(1).ToArray();
        if (!prefix.All(node => node is ExecutionLet let && bindings.Bind(let)))
            return null;
        return
            bindings.Predicate(conditional.Condition) is { } predicate
            && append.Values.All(value => bindings.SafeProjection(value.Value))
            ? new StoredNumericFilter(predicate, new ExecutionBlock([.. prefix, append]), bindings.Parameters)
            : null;
    }
}
