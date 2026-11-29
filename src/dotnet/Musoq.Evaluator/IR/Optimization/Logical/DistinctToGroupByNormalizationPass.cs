using Musoq.Evaluator.Visitors;
using Musoq.Parser.Nodes;

namespace Musoq.Evaluator.IR.Optimization.Logical;

internal sealed class DistinctToGroupByNormalizationPass : IPreLogicalNormalizationPass
{
    public string Name => "DistinctToGroupByNormalization";

    public OptimizationResult<RootNode> Optimize(RootNode plan, OptimizationContext context)
    {
        ArgumentNullException.ThrowIfNull(plan);
        if (!ContainsDistinctQuery(plan))
            return OptimizationResult<RootNode>.NoChange(
                plan,
                "No DISTINCT query forms required pre-logical normalization."
            );

        var before = plan.ToString();

        var distinctRewriter = new DistinctToGroupByVisitor();
        var distinctTraverser = new DistinctToGroupByTraverseVisitor(distinctRewriter);
        plan.Accept(distinctTraverser);
        var normalized = distinctTraverser.Root;
        var changed = !string.Equals(before, normalized.ToString(), StringComparison.Ordinal);

        return changed
            ? OptimizationResult<RootNode>.Changed(
                normalized,
                "Converted DISTINCT query forms into pre-logical GROUP BY-compatible shapes."
            )
            : OptimizationResult<RootNode>.NoChange(
                normalized,
                "No DISTINCT query forms required pre-logical normalization."
            );
    }

    private static bool ContainsDistinctQuery(Node node)
    {
        if (node is QueryNode { Select.IsDistinct: true })
            return true;

        foreach (var child in ParserNodeChildTraversal.EnumerateChildren(node))
            if (ContainsDistinctQuery(child))
                return true;

        return false;
    }
}
