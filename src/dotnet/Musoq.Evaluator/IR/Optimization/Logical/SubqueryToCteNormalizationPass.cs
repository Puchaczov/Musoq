using System.Linq;
using Musoq.Evaluator.IR.Optimization.Logical.Subqueries;
using Musoq.Evaluator.Visitors;
using Musoq.Parser.Nodes;

namespace Musoq.Evaluator.IR.Optimization.Logical;

internal sealed class SubqueryToCteNormalizationPass : IPreLogicalNormalizationPass
{
    public string Name => "SubqueryToCteNormalization";

    internal static SubqueryToCteRewriteVisitor CreateSpecializationProbe() => new SubqueryToCteRewriteVisitor();

    public OptimizationResult<RootNode> Optimize(RootNode plan, OptimizationContext context)
    {
        ArgumentNullException.ThrowIfNull(plan);

        var before = plan.ToString();
        var subqueryRewriter = new SubqueryToCteRewriteVisitor
        {
            MixedKeyScalarSubqueries = context.State.MixedKeyScalarSubqueries,
        };
        var subqueryTraverser = new SubqueryToCteRewriteTraverseVisitor(subqueryRewriter);
        plan.Accept(subqueryTraverser);
        var normalized = subqueryRewriter.NormalizeSetOrderAfterCorrelation(subqueryTraverser);

        var rewriteRequests = subqueryRewriter.RewriteRequests;
        var decisions = rewriteRequests
            .Select(request =>
                subqueryRewriter.FallbackReasons.TryGetValue(request.Node, out var reason)
                    ? new CorrelatedSubqueryDecision(request, CorrelatedSubqueryStrategyKind.Apply, reason)
                    : CorrelatedSubqueryStrategyPlanner.Decide(request)
            )
            .ToArray();
        context.AnalysisFacts.Set(CorrelatedSubqueryPlanningFacts.RewriteRequests, rewriteRequests);
        context.AnalysisFacts.Set(CorrelatedSubqueryPlanningFacts.Decisions, decisions);

        var changed = !string.Equals(before, normalized.ToString(), StringComparison.Ordinal);

        return changed
            ? OptimizationResult<RootNode>.Changed(
                normalized,
                $"Selected {subqueryRewriter.FallbackReasons.Count} typed Apply fallback(s). {CreateChangedReason(normalized)}"
            )
            : OptimizationResult<RootNode>.NoChange(
                normalized,
                "No supported subquery forms required pre-logical normalization."
            );
    }

    private static string CreateChangedReason(RootNode normalized)
    {
        var facts = LogicalSubqueryOwnershipFactCollector.Collect(normalized);
        if (facts.Count == 0)
            return "Converted supported subquery forms into CTE/join-compatible pre-logical shapes.";

        var summary = string.Join(
            ", ",
            facts
                .GroupBy(static fact => fact.Kind)
                .OrderBy(static group => group.Key)
                .Select(static group => $"{group.Key}={group.Count()}")
        );

        return $"Converted supported subquery forms into CTE/join-compatible pre-logical shapes ({summary}).";
    }
}
