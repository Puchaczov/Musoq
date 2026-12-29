using System.Collections.Generic;
using System.Linq;
using Musoq.Schema;

namespace Musoq.Evaluator.IR.Execution;

internal sealed record SharedNumericUpdates(
    ExecutionFieldRead Input,
    ExecutionAggregateSet Numeric,
    IReadOnlyList<ExecutionAggregateSet> Sets,
    ExecutionAggregateSet? Total
)
{
    // Extrema over one stable input are initialized by the same first present value.
    // Keep totals on their separate checked arithmetic and decimal proof path.
    internal bool ShareExtremaInitialization =>
        Total is null
        && Sets.Count(set =>
            AggregateInlinePolicy.Resolve(set.Accumulator.Kernel) is AggregateInlineKind.Min or AggregateInlineKind.Max
        ) > 1;

    // Resolve the final loop after local extraction. The serial loop is kept intact for replay.
    internal static SharedNumericUpdates? FromLoop(ExecutionForEach loop)
    {
        if (loop.PartitionedAggregate is null)
            return null;

        var locals = new Dictionary<ExecutionVariable, ExecutionFieldRead>();
        var sets = new List<ExecutionAggregateSet>();
        ExecutionFieldRead? input = null;
        ExecutionAggregateSet? total = null;
        ExecutionAggregateSet? numeric = null;
        foreach (var node in loop.Body.Nodes)
        {
            switch (node)
            {
                case ExecutionGetOrAddSingleKeyAggregateGroup
                or ExecutionGetOrAddValueTupleAggregateGroup
                or ExecutionEnsureAggregateGroup:
                    continue;
                case ExecutionLet { Value: ExecutionFieldRead { Stability: ColumnStability.Stable } read } let:
                    locals[let.Variable] = read;
                    continue;
                case ExecutionAggregateSet { FilterPredicate: null, Accumulator.ParentDepth: 0 } set:
                    var kernel = set.Accumulator.Kernel;
                    var kind = AggregateInlinePolicy.Resolve(kernel);
                    if (kind == AggregateInlineKind.CountAll)
                        continue;
                    if (
                        kind
                        is not (
                            AggregateInlineKind.Min
                            or AggregateInlineKind.Max
                            or AggregateInlineKind.Sum
                            or AggregateInlineKind.Avg
                            or AggregateInlineKind.CountNullable
                        )
                    )
                        return null;

                    var field = set.AccumulatorInput switch
                    {
                        ExecutionFieldRead direct => direct,
                        ExecutionVariableRead local => locals.GetValueOrDefault(local.Variable),
                        _ => null,
                    };
                    if (field is not { Stability: ColumnStability.Stable } || input != null && input != field)
                        return null;
                    if (sets.Count > 0 && sets[0].Group != set.Group)
                        return null;
                    if (kind != AggregateInlineKind.CountNullable)
                    {
                        // Require identical arithmetic types. An integral average can widen to decimal.
                        var type = field.ReturnType.ResolveClrType();
                        if ((Nullable.GetUnderlyingType(type) ?? type) != kernel.UnderlyingResultType)
                            return null;
                        numeric ??= set;
                    }
                    input = field;
                    sets.Add(set);
                    if (kind is AggregateInlineKind.Sum or AggregateInlineKind.Avg)
                        total ??= set;
                    break;
                default:
                    return null;
            }
        }
        // A lone ordered total still needs the field binding for its value buffer.
        if (input is null || numeric is null || (sets.Count == 1 && !loop.PartitionedAggregate.OrderedDouble))
            return null;
        return new(input, numeric, sets, total);
    }
}
