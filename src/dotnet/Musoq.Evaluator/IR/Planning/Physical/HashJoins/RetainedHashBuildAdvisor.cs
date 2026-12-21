using System.Collections.Generic;
using System.Linq;
using Musoq.Evaluator.IR.Expressions;
using Musoq.Evaluator.IR.Logical.Nodes;
using Musoq.Evaluator.IR.Optimization.Physical;
using Musoq.Evaluator.IR.Physical;
using Musoq.Evaluator.IR.Physical.Nodes;
using Musoq.Evaluator.IR.Planning.Cardinality;
using Musoq.Schema;
using Musoq.Schema.Optimization;

namespace Musoq.Evaluator.IR.Planning;

/// <summary>Refine a serial source join once source acceptance and the terminal payload are known.</summary>
internal static class RetainedHashBuildAdvisor
{
    public static PhysicalNode Refine(PhysicalNode root, PhysicalOptimizationState state)
    {
        if (
            root
                is not PhysicalMultiStatementNode
                {
                    Statements: [
                        PhysicalProjectNode { IsDistinct: false, Input: PhysicalHashJoinNode join } producer,
                        var consumer,
                    ]
                } statements
            || join
                is not {
                    Kind: JoinKind.Inner,
                    BuildFromProducer: false,
                    GroupMaximum: null,
                    Residual: null,
                    Left: PhysicalSchemaScanNode left,
                    Right: PhysicalSchemaScanNode right,
                    BuildKeys: [ColumnRef build],
                    ProbeKeys: [ColumnRef probe]
                }
            || !EligibleKey(build)
            || !EligibleKey(probe)
            || !TerminalProjection(statements, producer, consumer)
        )
            return root;

        var plans = state.Facts.SourceRewrite.SourcePlanResultsBySourceId;
        if (
            left.SourceContextId is not { } leftId
            || right.SourceContextId is not { } rightId
            || !plans.TryGetValue(leftId, out var leftPlan)
            || !plans.TryGetValue(rightId, out var rightPlan)
            || (leftPlan.KeyStatistics == null && rightPlan.KeyStatistics == null)
        )
            return root;

        var buildLeft = build.Alias == left.Alias;
        var leftKey = buildLeft ? build : probe;
        var rightKey = buildLeft ? probe : build;
        if (leftKey.Alias != left.Alias || rightKey.Alias != right.Alias)
            return root;

        var nullable = build.ReturnType != typeof(int) || probe.ReturnType != typeof(int);
        var leftCost = Cost(left, leftKey, leftPlan, producer, nullable, state);
        var rightCost = Cost(right, rightKey, rightPlan, producer, nullable, state);
        var (chooseLeft, reason) = Choose(
            leftCost,
            rightCost,
            buildLeft,
            leftPlan.GuaranteedOrder.Count != 0 || rightPlan.GuaranteedOrder.Count != 0
        );
        state.AddDecision(
            new PlanningDecision(
                PlanningDecisionCategory.JoinStrategy,
                "RetainedHash",
                join.Kind.ToString(),
                chooseLeft ? "BuildLeft" : "BuildRight",
                leftCost == null || rightCost == null ? PlanningConfidence.Low : PlanningConfidence.High,
                $"Left {Describe(leftPlan, leftCost)}, right {Describe(rightPlan, rightCost)}. {reason}"
            )
        );
        if (chooseLeft == buildLeft)
            return root;

        var swapped = join with { BuildKeys = join.ProbeKeys, ProbeKeys = join.BuildKeys };
        swapped = swapped with { ProbeFilter = ProbeFilterSelection.Select(swapped, plans) };
        return statements with { Statements = [new PhysicalProjectNode(producer.Fields, swapped), consumer] };
    }

    private static bool EligibleKey(ColumnRef key) =>
        key.Stability == ColumnStability.Stable && (key.ReturnType == typeof(int) || key.ReturnType == typeof(int?));

    private static bool TerminalProjection(
        PhysicalMultiStatementNode statements,
        PhysicalProjectNode producer,
        PhysicalNode consumer
    )
    {
        if (consumer is PhysicalSortNode sort)
        {
            if (sort.Keys.Any(key => key.Expression is not ColumnRef { Stability: ColumnStability.Stable }))
                return false;
            consumer = sort.Input;
        }
        if (consumer is not PhysicalProjectNode { IsDistinct: false } final)
            return false;

        // Core can retain a simple comparison above the intermediate even when
        // a source accepted it. This check never changes the build cardinality.
        var input = final.Input;
        if (
            input is PhysicalFilterNode { Predicate: BinaryOp comparison } filter
            && comparison.Kind
                is BinaryOpKind.Equal
                    or BinaryOpKind.NotEqual
                    or BinaryOpKind.LessThan
                    or BinaryOpKind.GreaterThan
                    or BinaryOpKind.GreaterOrEqual
                    or BinaryOpKind.LessOrEqual
            && comparison.Left is ColumnRef column
            && EligibleKey(column)
            && comparison.Right is Literal { Value: int }
        )
            input = filter.Input;

        return input is PhysicalCteRefNode reference
            && SingleConsumer.IsOnlyConsumer(statements, 0, reference)
            && producer.Fields.All(f => f.Expression is ColumnRef { Stability: ColumnStability.Stable })
            && final.Fields.All(f => f.Expression is ColumnRef { Stability: ColumnStability.Stable });
    }

    private static RetainedHashCost? Cost(
        PhysicalSchemaScanNode scan,
        ColumnRef key,
        SourcePlanResult source,
        PhysicalProjectNode projection,
        bool nullable,
        PhysicalOptimizationState state
    )
    {
        if (
            source.KeyStatistics is not { } stats
            || stats.ColumnName != key.ColumnName
            || source.ResidualPredicate != null
            || !ProbeFilterSelection.Unsliced(source)
            || source.AcceptedComputedProjections.Count != 0
            || scan.SourceTransferStrategy != null
            || scan.PushedPredicates.Length != 0 && source.AcceptedPredicate == null
            || source.Cardinality?.ExactRows is not long rows
            || !HasExactRows(state.Facts.CardinalityFacts, $"source:{scan.SourceContextId}", source.Cardinality)
            || state.ShapeResolver.ResolveSourceShape(scan) is not { Kind: PlanningRowShapeKind.SourceEntity } shape
            || shape.RuntimeType != stats.RowType
        )
            return null;
        var countOnly =
            !nullable && !projection.Fields.Any(f => f.Expression is ColumnRef column && column.Alias == scan.Alias);
        return RetainedHashCost.Estimate(rows, stats, nullable, countOnly);
    }

    internal static bool HasExactRows(IReadOnlyList<CardinalityFact> facts, string id, CardinalityEstimate? estimate)
    {
        if (
            estimate is not { Kind: CardinalityKind.Exact, ExactRows: long rows, Confidence: 1d }
            || estimate.LowerBound != rows
            || estimate.UpperBound != rows
        )
            return false;
        var matched = false;
        foreach (var fact in facts)
        {
            if (fact.TargetId != id)
                continue;
            if (
                fact.Kind != CardinalityKind.Exact
                || fact.Confidence != 1d
                || fact.ExactRows != rows
                || fact.LowerBound != rows
                || fact.UpperBound != rows
            )
                return false;
            matched = true;
        }
        return matched;
    }

    private static (bool Left, string Reason) Choose(
        RetainedHashCost? left,
        RetainedHashCost? right,
        bool initial,
        bool ordered
    )
    {
        if (left == null || right == null)
            return (initial, "Keep the original side because comparable exact row or key statistics are missing.");
        if (ordered)
            return (initial, "Keep the original probe ordering.");
        if (left.CountOnly || right.CountOnly)
            return (initial, "Keep the original side because final context pruning determines count-only storage.");
        if (left.ClearlyCheaperThan(right))
            return (true, "Left has materially lower retained bytes.");
        if (right.ClearlyCheaperThan(left))
            return (false, "Right has materially lower retained bytes.");
        return (initial, "Keep the original side because retained sizes are close.");
    }

    private static string Describe(SourcePlanResult source, RetainedHashCost? cost) =>
        cost == null
            ? $"{source.Cardinality?.Kind} rows, unknown bytes"
            : $"{cost.Rows} rows, {cost.Distinct} keys, {cost.SlotBytes} B slot, {cost.Bytes} B estimated";
}
