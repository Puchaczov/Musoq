using Musoq.Evaluator.IR.Physical;
using Musoq.Evaluator.IR.Physical.SourcePlanning;

namespace Musoq.Evaluator.IR.Optimization.Physical;

internal sealed class SourcePlanPhysicalRewritePass : IPhysicalOptimizationPass
{
    public string Name => "SourcePlanPhysicalRewrite";

    public OptimizationResult<PhysicalNode> Optimize(PhysicalNode plan, OptimizationContext context)
    {
        ArgumentNullException.ThrowIfNull(plan);
        var state = PhysicalOptimizationState.From(context);
        var rewriteResult = SourcePlanPhysicalRewriter.Rewrite(
            plan,
            state.Facts.SourceRewrite.SourcePlanResultsBySourceId
        );
        state.Facts = state.Facts with
        {
            SourceRewrite = state.Facts.SourceRewrite.WithSourcePlanResults(rewriteResult.SourcePlanResultsBySourceId),
        };

        var ordering = new RedundantSortElimination(rewriteResult.SourcePlanResultsBySourceId);
        var rewritten = ordering.Rewrite(rewriteResult.PhysicalPlan);
        return ReferenceEquals(plan, rewritten)
            ? OptimizationResult<PhysicalNode>.NoChange(
                rewritten,
                ordering.Reason ?? "No source-local order or slice operations were removed from the physical plan."
            )
            : OptimizationResult<PhysicalNode>.Changed(
                rewritten,
                (ReferenceEquals(rewritten, rewriteResult.PhysicalPlan) ? null : ordering.Reason)
                    ?? "Removed source-local order or slice operations accepted by source planning."
            );
    }
}
