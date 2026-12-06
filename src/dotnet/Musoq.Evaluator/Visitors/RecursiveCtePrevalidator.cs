using Musoq.Evaluator.Exceptions;
using Musoq.Evaluator.Visitors.Helpers.CteDependencyGraph;
using Musoq.Parser.Diagnostics;
using Musoq.Parser.Nodes;

namespace Musoq.Evaluator.Visitors;

public static class RecursiveCtePrevalidator
{
    public static void Validate(Node root)
    {
        ArgumentNullException.ThrowIfNull(root);
        ValidateNode(root);
    }

    private static void ValidateNode(Node node)
    {
        if (node is CteExpressionNode cte)
        {
            ValidateColumnNames(cte);
            _ = new RecursiveCteShapeAnalyzer().AnalyzeRawSyntax(cte);
            ValidateDependencyCycles(cte);
        }

        foreach (var child in ParserNodeChildTraversal.EnumerateChildren(node))
            ValidateNode(child);
    }

    private static void ValidateDependencyCycles(CteExpressionNode cte)
    {
        if (cte.IsRecursive)
            return;

        var graph = new CteDependencyGraphBuilder().Build(cte);
        var cycle = graph.ReachableDependencyCycle;
        if (cycle.Count == 0)
            return;

        throw new RecursiveCteValidationException(
            DiagnosticCode.MQ3016_CircularReference,
            $"A reachable CTE has a circular dependency involving {string.Join(" -> ", cycle)}.",
            graph.GetCte(cycle[0]).AstNode?.NameSpan ?? cte.Span
        );
    }

    private static void ValidateColumnNames(CteExpressionNode cte)
    {
        foreach (var definition in cte.InnerExpression)
        {
            if (!CteColumnListValidator.TryFindDuplicate(definition, out var failure))
                continue;

            throw new CteColumnListValidationException(
                DiagnosticCode.MQ3078_DuplicateCteColumnName,
                failure.Message,
                failure.Span
            );
        }
    }
}
