using System.Collections.Generic;
using Musoq.Evaluator.IR.Expressions;
using Musoq.Evaluator.IR.Logical.Nodes;
using Musoq.Evaluator.IR.Physical;
using Musoq.Evaluator.IR.Physical.Nodes;
using Musoq.Schema;
using Musoq.Schema.Optimization;

namespace Musoq.Evaluator.IR.Planning;

internal sealed record ProbeFilterSelection(string SourceId, string Column)
{
    internal static ProbeFilterSelection? Select(
        PhysicalHashJoinNode join,
        IReadOnlyDictionary<string, SourcePlanResult> plans
    )
    {
        if (
            join.Kind != JoinKind.Inner
            || join.GroupMaximum != null
            || join.ProbeKeys is not [ColumnRef { Stability: ColumnStability.Stable } probe]
            || join.BuildKeys is not [ColumnRef { Stability: ColumnStability.Stable } build]
            || !IsInteger(probe)
            || !IsInteger(build)
        )
            return null;

        var scan = FindScan(join.Left, probe) ?? FindScan(join.Right, probe);
        if (
            scan?.SourceContextId is not { } id
            || !plans.TryGetValue(id, out var plan)
            || !string.Equals(plan.Int32ProbeFilterColumn, probe.ColumnName, StringComparison.Ordinal)
            || !Unsliced(plan)
            || plan.AcceptedPredicate != null
            || plan.ResidualPredicate != null
            || plan.AcceptedComputedProjections.Count != 0
        )
            return null;
        return new(id, probe.ColumnName);
    }

    internal static bool Unsliced(SourcePlanResult plan) =>
        plan.AcceptedSkip == null
        && plan.AcceptedTake == null
        && plan.ResidualSkip == null
        && plan.ResidualTake == null
        && plan.ExecutionPlan.AcceptedSkip == null
        && plan.ExecutionPlan.AcceptedTake == null;

    private static PhysicalSchemaScanNode? FindScan(PhysicalNode input, ColumnRef probe) =>
        input is PhysicalSchemaScanNode { PushedPredicates.Length: 0 } scan && scan.Alias == probe.Alias ? scan : null;

    private static bool IsInteger(ColumnRef column) =>
        column.ReturnType == typeof(int) || column.ReturnType == typeof(int?);
}
