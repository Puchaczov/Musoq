using System.Linq;
using System.Text;
using Musoq.Evaluator.IR.Expressions;
using Musoq.Evaluator.IR.Physical;
using Musoq.Evaluator.IR.Physical.Nodes;
using Musoq.Evaluator.IR.Physical.Rewriting;
using Musoq.Evaluator.IR.SourcePlanning;

namespace Musoq.Evaluator.IR.Planning.Printing;

internal static class SourcePredicateInspection
{
    internal static string PrintPhysical(PhysicalNode plan, PlanningResult? result)
    {
        var physical = PhysicalPlanPrinter.Print(plan);
        if (result == null)
            return physical;

        var builder = new StringBuilder(physical).AppendLine();
        Append(builder, result);
        return builder.ToString().TrimEnd();
    }

    internal static void Append(StringBuilder builder, PlanningResult result)
    {
        var facts = result.Facts.SourcePlanning;
        foreach (
            var source in facts.SourcesById.Values.OrderBy(
                static source => source.SourceContextId,
                StringComparer.Ordinal
            )
        )
        {
            var id = source.SourceContextId;
            facts.SourcePlanRequestsBySourceId.TryGetValue(id, out var request);
            facts.SourcePlanResultsBySourceId.TryGetValue(id, out var response);
            if (source.PushedPredicates.Length == 0 && request?.Predicate == null)
                continue;

            facts.SourcePredicatePlansBySourceId.TryGetValue(id, out var candidates);
            var offered = Format(ProviderRequest(facts, id)?.Predicate, candidates);
            var accepted = Format(response?.ExecutionPlan.AcceptedPredicate, candidates);
            builder.AppendLine(
                System.Globalization.CultureInfo.InvariantCulture,
                $"    Source [{id}] {source.Alias} | offered: {offered} | accepted: {accepted}"
            );
        }

        AppendRetained(builder, result.PhysicalArtifacts.OptimizedPhysicalPlan);
    }

    internal static SourcePlanRequest? ProviderRequest(SourcePlanningFacts facts, string sourceId)
    {
        if (!facts.SourcePlanRequestsBySourceId.TryGetValue(sourceId, out var request))
            return null;

        if (request.Predicate == null || !facts.SourceDescriptorsBySourceId.TryGetValue(sourceId, out var descriptor))
            return request;

        return SourcePredicateCapabilityNegotiator.Negotiate(request, descriptor.PredicateCapabilities).ProviderRequest;
    }

    private static string Format(SourcePredicateExpression? predicate, SourcePredicatePlan? candidates)
    {
        if (predicate == null)
            return "none";

        if (predicate is SourcePredicateLogical { Operator: SourcePredicateLogicalOperator.And } and)
            return $"{Format(and.Left, candidates)}, {Format(and.Right, candidates)}";

        if (candidates != null)
        {
            var matches = SourcePredicateConjunctMatcher.MatchAcceptedConjuncts(
                predicate,
                candidates,
                allowWholePredicateMatch: true
            );
            if (matches.Count > 0)
                return IrExpressionPrinter.Print(matches[0]);
        }

        return predicate.ToString();
    }

    private static void AppendRetained(StringBuilder builder, PhysicalNode node)
    {
        var guard = node switch
        {
            PhysicalFilterNode filter => filter.Predicate,
            PhysicalHashJoinNode hash => hash.Residual,
            PhysicalSortMergeJoinNode merge => merge.Residual,
            PhysicalNestedLoopJoinNode nested => nested.OnPredicate,
            _ => null,
        };
        if (guard != null)
        {
            if (
                node is PhysicalFilterNode filterNode
                && PhysicalPlanRewriter.TryResolveDirectSchemaScan(filterNode.Input, out var scan)
            )
                builder.Append("    Source [").Append(scan.SourceContextId).Append("] ").Append(scan.Alias);
            var label = node is PhysicalFilterNode ? "Core filter" : "Core join guard";
            builder.Append("    ").Append(label).Append(": ").AppendLine(IrExpressionPrinter.Print(guard));
        }

        foreach (var child in node.Children)
            AppendRetained(builder, child);
    }
}
