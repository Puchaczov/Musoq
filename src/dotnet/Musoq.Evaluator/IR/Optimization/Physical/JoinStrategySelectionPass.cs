using Musoq.Evaluator.IR.Logical.Nodes;
using Musoq.Evaluator.IR.Physical;
using Musoq.Evaluator.IR.Physical.Nodes;
using Musoq.Evaluator.IR.Physical.Rewriting;
using Musoq.Evaluator.IR.Planning.Cardinality;

namespace Musoq.Evaluator.IR.Optimization.Physical;

internal sealed class JoinStrategySelectionPass : IPhysicalOptimizationPass
{
    public string Name => "JoinStrategySelection";

    public OptimizationResult<PhysicalNode> Optimize(PhysicalNode plan, OptimizationContext context)
    {
        ArgumentNullException.ThrowIfNull(plan);
        var state = PhysicalOptimizationState.From(context);
        var rewritten = state.HasCandidate(PhysicalPlanningCandidates.Join) ? Rewrite(plan, state) : plan;

        return ReferenceEquals(plan, rewritten)
            ? OptimizationResult<PhysicalNode>.NoChange(plan, "No join candidates were present in the physical plan.")
            : OptimizationResult<PhysicalNode>.Changed(
                rewritten,
                "Selected concrete join strategies for join candidates."
            );
    }

    private static PhysicalNode Rewrite(PhysicalNode node, PhysicalOptimizationState state)
    {
        if (node is PhysicalJoinCandidateNode join)
            return SelectJoinStrategy(join, state);

        return PhysicalPlanRewriter.RewriteChildren(node, child => Rewrite(child, state));
    }

    private static PhysicalNode SelectJoinStrategy(PhysicalJoinCandidateNode join, PhysicalOptimizationState state)
    {
        var left = Rewrite(join.Left, state);
        var right = Rewrite(join.Right, state);
        var strategy = PhysicalStrategyRules.ChooseJoinStrategy(
            join.Kind,
            join.OnPredicate,
            left,
            right,
            state.CompilationOptions,
            state.Facts.CardinalityFacts
        );
        var strategyKind = join.WithOrdinality ? JoinStrategyKind.NestedLoop : strategy.Kind;
        var reason = join.WithOrdinality
            ? "Physical planning selected nested-loop because APPLY WITH ORDINALITY requires right-source enumeration order."
            : strategy.Reason;
        if (strategyKind == JoinStrategyKind.HashJoin)
        {
            ValidateFlatJoinSource(left, state);
            ValidateFlatJoinSource(right, state);
        }
        if (
            !join.WithOrdinality
            && strategyKind == JoinStrategyKind.SortMergeJoin
            && RequiresNestedLoopForSortMergeProbe(right, state)
        )
        {
            strategyKind = JoinStrategyKind.NestedLoop;
            reason =
                "Physical planning selected nested-loop because the range probe source does not support indexed access.";
        }

        PairedRangeCandidate? indexed = null;
        if (
            !join.WithOrdinality
            && PhysicalStrategyRules.SelectPairedRange(
                join.OnPredicate,
                left,
                right,
                state.Facts.CardinalityFacts,
                state.CompilationOptions.UseSortMergeJoin,
                strategyKind,
                join.Kind
                    is JoinKind.Inner
                        or JoinKind.LeftSemi
                        or JoinKind.LeftAntiSemi
                        or JoinKind.LeftOuter
                        or JoinKind.RightOuter
                        or JoinKind.FullOuter
                    && !RequiresNestedLoopForSortMergeProbe(join.Kind == JoinKind.RightOuter ? left : right, state),
                join.Kind == JoinKind.FullOuter,
                out indexed
            )
                is { } paired
        )
            state.AddDecision(paired);

        if (indexed is not null)
        {
            strategyKind = JoinStrategyKind.SortMergeJoin;
            reason =
                indexed.LeftPartitions.Length == 0
                    ? "Paired range index enforces both comparison bounds."
                    : "Partitioned range index enforces both bounds within each equality partition.";
        }
        state.AddDecision(
            new PlanningDecision(
                PlanningDecisionCategory.JoinStrategy,
                "JoinStrategySelection",
                join.Kind.ToString(),
                strategyKind.ToString(),
                PlanningConfidence.High,
                reason
            )
        );

        if (strategyKind == JoinStrategyKind.NestedLoop)
            state.AddDecision(
                NestedLoopJoinRiskAdvisor.CreateRiskDecision(join.Kind, left, right, state.Facts.CardinalityFacts)
            );

        return strategyKind switch
        {
            JoinStrategyKind.HashJoin => SelectHashJoin(
                new PhysicalHashJoinNode(
                    join.Kind,
                    strategy.HashJoin!.BuildKeys,
                    strategy.HashJoin.ProbeKeys,
                    strategy.HashJoin.Residual,
                    left,
                    right
                )
                {
                    GroupMaximum = GroupMaximumSelection.Select(join.Kind, right, strategy.HashJoin),
                },
                state
            ),
            JoinStrategyKind.SortMergeJoin => new PhysicalSortMergeJoinNode(
                join.Kind,
                indexed?.Keys.Upper.LeftKey ?? strategy.SortMergeJoin!.LeftKey,
                indexed?.Keys.Upper.RightKey ?? strategy.SortMergeJoin!.RightKey,
                indexed?.Keys.Upper.ComparisonKind ?? strategy.SortMergeJoin!.ComparisonKind,
                indexed?.IndexedResidual ?? strategy.SortMergeJoin!.Residual,
                left,
                right
            )
            {
                SecondaryRange = indexed?.Keys.Lower,
                ValidateIntervals = indexed?.ValidateIntervals == true,
                LeftPartitionKeys = indexed?.LeftPartitions ?? strategy.SortMergeJoin!.LeftPartitionKeys,
                RightPartitionKeys = indexed?.RightPartitions ?? strategy.SortMergeJoin!.RightPartitionKeys,
            },
            JoinStrategyKind.NestedLoop => new PhysicalNestedLoopJoinNode(
                join.Kind,
                join.OnPredicate,
                left,
                right,
                join.TieBreak,
                join.WithOrdinality
            ),
            _ => throw UnsupportedShape.Of($"Join strategy '{strategy.Kind}'"),
        };
    }

    private static PhysicalHashJoinNode SelectHashJoin(PhysicalHashJoinNode join, PhysicalOptimizationState state)
    {
        var filter = ProbeFilterSelection.Select(join, state.Facts.SourceRewrite.SourcePlanResultsBySourceId);
        return filter == null ? join : join with { ProbeFilter = filter };
    }

    private static bool RequiresNestedLoopForSortMergeProbe(PhysicalNode right, PhysicalOptimizationState state)
    {
        var source = UnwrapFilterInput(right);
        if (source is PhysicalSchemaScanNode scan)
        {
            var shape = state.ShapeResolver.ResolveSourceShape(scan);
            return !CanUseRangeProbeSource(shape);
        }

        return source is PhysicalValuesScanNode or PhysicalPropertySourceNode or PhysicalAccessMethodSourceNode;
    }

    private static void ValidateFlatJoinSource(PhysicalNode node, PhysicalOptimizationState state)
    {
        if (UnwrapFilterInput(node) is PhysicalSchemaScanNode scan)
            _ = state.ShapeResolver.ResolveSourceShape(scan);
    }

    private static PhysicalNode UnwrapFilterInput(PhysicalNode node)
    {
        while (node is PhysicalFilterNode filter)
            node = filter.Input;

        return node;
    }

    private static bool CanUseRangeProbeSource(PlanningRowShape sourceShape)
    {
        return sourceShape.Kind is PlanningRowShapeKind.SourceEntity or PlanningRowShapeKind.TableRow
            && !sourceShape.RuntimeType.IsValueType
            && !DynamicEntityBoundary.IsDynamicMetaObjectProvider(sourceShape.RuntimeType);
    }
}
