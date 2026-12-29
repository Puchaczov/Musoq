using System.Collections.Generic;
using Musoq.Schema;

namespace Musoq.Evaluator.IR.Execution;

internal sealed record SharedDecimalUpdates(
    ExecutionFieldRead Input,
    IReadOnlyList<ExecutionAggregateSet> Sets,
    ExecutionAggregateSet? Total
)
{
    // Resolve the final loop after local extraction. The serial loop is kept intact for replay.
    internal static SharedDecimalUpdates? FromLoop(ExecutionForEach loop)
    {
        if (loop.PartitionedAggregate is null)
            return null;

        var locals = new Dictionary<ExecutionVariable, ExecutionFieldRead>();
        var sets = new List<ExecutionAggregateSet>();
        ExecutionFieldRead? input = null;
        ExecutionAggregateSet? total = null;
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
                        kernel.UnderlyingResultType != typeof(decimal)
                        || kind
                            is not (
                                AggregateInlineKind.Min
                                or AggregateInlineKind.Max
                                or AggregateInlineKind.Sum
                                or AggregateInlineKind.Avg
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
                    input = field;
                    sets.Add(set);
                    if (set.RequiresDecimalMergeProof)
                        total ??= set;
                    break;
                default:
                    return null;
            }
        }
        return input is not null && sets.Count > 1 ? new(input, sets, total) : null;
    }
}
