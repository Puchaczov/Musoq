using System.Collections.Generic;
using System.Linq;
using Musoq.Plugins;
using Musoq.Targets.Abstractions;

namespace Musoq.Evaluator.IR.Execution;

internal sealed record StoredNumericReduction(
    ExecutionAggregateSet Set,
    AggregateInlineKind Kind,
    NumericPredicate? Filter,
    NumericColumn? Input
)
{
    internal bool IsSum => Kind is AggregateInlineKind.Sum or AggregateInlineKind.Avg;
    internal bool IsCheckedSum => IsSum && Input?.Type.StableId is "primitive:int32" or "primitive:int64";
    internal bool IsCount => Kind is AggregateInlineKind.CountAll or AggregateInlineKind.CountNullable;
    internal bool NeedsValidity => Input?.Type.Descriptor.Kind == ExecutionPortableTypeKind.Nullable;
    internal bool UsesMaskedExtremum => !IsCount && (Filter != null || NeedsValidity);
}

internal sealed record StoredNumericAggregates(
    ExecutionEnsureAggregateGroup? GlobalGroup,
    IReadOnlyList<StoredNumericReduction> Reductions
) : StoredNumericConsumer
{
    internal static StoredNumericAggregates? FromLoop(ExecutionBlock body, StoredNumericBindings bindings)
    {
        var reductions = new List<StoredNumericReduction>();
        ExecutionVariable? group = null;
        ExecutionEnsureAggregateGroup? global = null;
        bool canReduceInBlocks = true;
        foreach (var node in body.Nodes)
        {
            switch (node)
            {
                case ExecutionLet let when bindings.Bind(let):
                    continue;
                case ExecutionEnsureAggregateGroup ensure when group == null:
                    global = ensure;
                    group = ensure.CurrentGroup;
                    continue;
                case ExecutionGetOrAddSingleKeyAggregateGroup keyed
                    when group == null
                        && bindings.Operand(keyed.Key) is NumericColumn { Type.StableId: "primitive:int32" }:
                    group = keyed.Group;
                    continue;
                case ExecutionAggregateSet set
                    when set.Group.Name == group?.Name && set.Accumulator is { ParentDepth: 0, OwnerFieldName: null }:
                    var filter = set.FilterPredicate == null ? null : bindings.Predicate(set.FilterPredicate);
                    if (set.FilterPredicate != null && filter == null)
                        return null;
                    var kind = AggregateInlinePolicy.Resolve(set.Accumulator.Kernel);
                    var arguments = AggregateKernelArgumentSelector.SelectValueArgumentsAfterGroup(set.Arguments);
                    NumericColumn? input = null;
                    if (kind == AggregateInlineKind.CountAll)
                    {
                        if (arguments.Length != 0 || set.AccumulatorInput != null)
                            return null;
                    }
                    else
                    {
                        var expression = arguments.Length == 1 ? arguments[0] : set.AccumulatorInput;
                        if (
                            arguments.Length > 1
                            || expression == null
                            || bindings.Operand(expression) is not NumericColumn column
                        )
                            return null;
                        if (kind is AggregateInlineKind.Sum or AggregateInlineKind.Avg)
                        {
                            if (global == null || filter != null || !CanSum(set, column, kind))
                                return null;
                        }
                        else if (
                            kind
                                is not (
                                    AggregateInlineKind.Min
                                    or AggregateInlineKind.Max
                                    or AggregateInlineKind.CountNullable
                                )
                            || column.Type.StableId
                                is not (
                                    "primitive:int32"
                                    or "primitive:int64"
                                    or "nullable<primitive:int32>"
                                    or "nullable<primitive:int64>"
                                )
                        )
                            return null;
                        input = column;
                        canReduceInBlocks &=
                            filter == null && column.Type.Descriptor.Kind != ExecutionPortableTypeKind.Nullable;
                    }
                    reductions.Add(new(set, kind, filter, input));
                    break;
                default:
                    return null;
            }
        }
        if (group == null || reductions.Count is < 1 or > 8)
            return null;
        // Nullable counts can share their input validity with other reductions in the same segment.
        var useBlocks = canReduceInBlocks || reductions.Exists(r => r.Kind == AggregateInlineKind.CountNullable);
        // Preserve the first failure if multiple ordered accumulators could overflow.
        if (reductions.Exists(r => r.IsSum) && (!useBlocks || reductions.Count(r => r.IsCheckedSum) > 1))
            return null;
        return new(useBlocks ? global : null, ExecutionIrCollections.Freeze(reductions));
    }

    private static bool CanSum(ExecutionAggregateSet set, NumericColumn input, AggregateInlineKind kind)
    {
        if (input.Type.StableId is "primitive:int32" or "primitive:int64")
            return kind == AggregateInlineKind.Sum;
        return input.Type.StableId is "primitive:float32" or "primitive:float64"
            && (set.Accumulator.Kernel.ExecutionPermissions & FunctionExecutionPermissions.ReassociatedPartialMerge)
                != 0;
    }
}
