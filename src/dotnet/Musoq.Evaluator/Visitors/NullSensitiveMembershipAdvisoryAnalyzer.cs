using System.Collections.Generic;
using System.Linq;
using Musoq.Parser.Diagnostics;
using Musoq.Parser.Nodes;
using Musoq.Parser.Nodes.From;

namespace Musoq.Evaluator.Visitors;

internal static class NullSensitiveMembershipAdvisoryAnalyzer
{
    public static void Analyze(SemanticAdvisoryContext context)
    {
        var resolver = new PredicateConstantResolver(context.Query);
        VisitStructure(
            context.Query,
            node => ReportNullMember(context, node, FindNullListMember(node, resolver)),
            new HashSet<Node>(ReferenceEqualityComparer.Instance)
        );
        VisitStructure(
            context.AuthoredQuery,
            node => ReportNullMember(context, node, FindGuaranteedNullResult(node, resolver)),
            new HashSet<Node>(ReferenceEqualityComparer.Instance)
        );
    }

    private static void VisitStructure(Node node, Action<Node> analyze, HashSet<Node> visited)
    {
        if (!visited.Add(node))
            return;

        switch (node)
        {
            case WhereNode where:
                AnalyzePredicate(where.Expression, analyze);
                break;
            case HavingNode having:
                AnalyzePredicate(having.Expression, analyze);
                break;
            case QualifyNode qualify:
                AnalyzePredicate(qualify.Expression, analyze);
                break;
            case JoinFromNode join:
                AnalyzePredicate(join.Expression, analyze);
                break;
            case JoinSourcesTableFromNode join:
                AnalyzePredicate(join.Expression, analyze);
                break;
            case JoinInMemoryWithSourceTableFromNode join:
                AnalyzePredicate(join.Expression, analyze);
                break;
            case AccessMethodNode method when method.FilterExpression is { } filter:
                AnalyzePredicate(filter, analyze);
                break;
        }

        foreach (var child in ParserNodeTraversalRegistry.EnumerateChildren(node))
            VisitStructure(child, analyze, visited);
    }

    private static void AnalyzePredicate(Node predicate, Action<Node> analyze)
    {
        VisitPredicate(predicate, analyze, new HashSet<Node>(ReferenceEqualityComparer.Instance));
    }

    private static void VisitPredicate(Node node, Action<Node> analyze, HashSet<Node> visited)
    {
        if (!visited.Add(node))
            return;

        analyze(node);
        foreach (var child in ParserNodeTraversalRegistry.EnumerateChildren(node))
            VisitPredicate(child, analyze, visited);
    }

    private static NullNode? FindNullListMember(Node node, PredicateConstantResolver resolver) =>
        node is NotNode { Expression: InNode { Right: ArgsListNode args } }
            ? args.Args.Select(resolver.Resolve).OfType<NullNode>().FirstOrDefault()
            : null;

    private static NullNode? FindGuaranteedNullResult(Node node, PredicateConstantResolver resolver)
    {
        // Only a nonempty inline source with no row-removing clauses proves that the NULL is present.
        return
            node
                is NotNode
                {
                    Expression: InQueryNode
                    {
                        Subquery: QueryNode
                        {
                            From: ExpressionFromNode { Expression: ValuesFromNode { Rows.Count: > 0 } },
                            Where: null,
                            GroupBy: null,
                            Qualify: null,
                            Skip: null,
                            Take: null,
                        } query,
                    },
                }
            && query.Select.Fields is [{ Expression: var projection }]
            ? resolver.Resolve(projection) as NullNode
            : null;
    }

    private static void ReportNullMember(SemanticAdvisoryContext context, Node node, NullNode? nullValue)
    {
        if (nullValue is null)
            return;

        var membership = ((NotNode)node).Expression;
        context.Report(
            DiagnosticCode.MQ5024_NullSensitiveNotIn,
            ErrorCatalog.GetMessage(DiagnosticCode.MQ5024_NullSensitiveNotIn),
            nullValue.HasSpan ? nullValue.Span : membership.Span
        );
    }
}
