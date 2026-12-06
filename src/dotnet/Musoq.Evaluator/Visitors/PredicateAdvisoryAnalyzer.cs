using System.Collections.Generic;
using System.Linq;
using Musoq.Parser.Diagnostics;
using Musoq.Parser.Nodes;
using Musoq.Parser.Nodes.From;

namespace Musoq.Evaluator.Visitors;

internal static partial class PredicateAdvisoryAnalyzer
{
    public static void Analyze(SemanticAdvisoryContext context)
    {
        var resolver = context.Constants;
        var variables = context.Metadata.ScriptVariableDefinitions.ToDictionary(
            static definition => definition.Name,
            StringComparer.Ordinal
        );
        VisitStructure(
            context,
            resolver,
            variables,
            context.Query,
            new HashSet<Node>(ReferenceEqualityComparer.Instance)
        );
    }

    private static void VisitStructure(
        SemanticAdvisoryContext context,
        PredicateConstantResolver resolver,
        IReadOnlyDictionary<string, ScriptVariableDefinition> variables,
        Node node,
        HashSet<Node> visited
    )
    {
        if (!visited.Add(node))
            return;

        switch (node)
        {
            case WhereNode where:
                AnalyzePredicate(context, resolver, variables, where.Expression, "WHERE");
                break;
            case HavingNode having:
                AnalyzePredicate(context, resolver, variables, having.Expression, "HAVING");
                break;
            case QualifyNode qualify:
                AnalyzePredicate(context, resolver, variables, qualify.Expression, "QUALIFY");
                break;
            case JoinFromNode join:
                AnalyzeJoinPredicate(context, resolver, variables, join.JoinType, join.Expression);
                break;
            case JoinSourcesTableFromNode join:
                AnalyzeJoinPredicate(context, resolver, variables, join.JoinType, join.Expression);
                break;
            case JoinInMemoryWithSourceTableFromNode join:
                AnalyzeJoinPredicate(context, resolver, variables, join.JoinType, join.Expression);
                break;
            case AccessMethodNode method when method.FilterExpression is { } filter:
                AnalyzePredicate(context, resolver, variables, filter, "FILTER");
                break;
        }

        foreach (var child in ParserNodeTraversalRegistry.EnumerateChildren(node))
            VisitStructure(context, resolver, variables, child, visited);
    }

    private static void AnalyzeJoinPredicate(
        SemanticAdvisoryContext context,
        PredicateConstantResolver resolver,
        IReadOnlyDictionary<string, ScriptVariableDefinition> variables,
        JoinType joinType,
        Node predicate
    )
    {
        if (joinType == JoinType.Cross)
            return;

        AnalyzePredicate(context, resolver, variables, predicate, "ON");
    }

    private static void AnalyzePredicate(
        SemanticAdvisoryContext context,
        PredicateConstantResolver resolver,
        IReadOnlyDictionary<string, ScriptVariableDefinition> variables,
        Node predicate,
        string clauseName
    )
    {
        var analyzed = new HashSet<Node>(ReferenceEqualityComparer.Instance);
        AnalyzePredicateNode(context, resolver, variables, predicate, analyzed, true, clauseName);
    }

    private static void AnalyzePredicateNode(
        SemanticAdvisoryContext context,
        PredicateConstantResolver resolver,
        IReadOnlyDictionary<string, ScriptVariableDefinition> variables,
        Node node,
        HashSet<Node> analyzed,
        bool reportGeneric,
        string clauseName
    )
    {
        if (!analyzed.Add(node))
            return;

        if (TryReportNullComparison(context, resolver, node))
            return;

        if (reportGeneric && TryReportSelfComparison(context, node))
            return;

        if (reportGeneric && TryReportNullTest(context, node))
            return;

        if (reportGeneric)
        {
            ReportConstantPredicate(context, variables, node, clauseName);
            TryReportNumericContradiction(context, resolver, node);
        }

        if (node is AndNode and)
        {
            ReportProvenAnd(context, resolver, and);
            AnalyzePredicateNode(context, resolver, variables, and.Left, analyzed, false, clauseName);
            AnalyzePredicateNode(context, resolver, variables, and.Right, analyzed, false, clauseName);
            return;
        }

        if (node is OrNode or)
        {
            AnalyzePredicateNode(context, resolver, variables, or.Left, analyzed, false, clauseName);
            AnalyzePredicateNode(context, resolver, variables, or.Right, analyzed, false, clauseName);
            return;
        }

        if (node is NotNode not)
        {
            AnalyzePredicateNode(context, resolver, variables, not.Expression, analyzed, false, clauseName);
            return;
        }
    }

    private static bool TryReportNullComparison(
        SemanticAdvisoryContext context,
        PredicateConstantResolver resolver,
        Node node
    )
    {
        if (!IsComparison(node) || !TryFindNullOperand(resolver, node, out var nullOperand))
            return false;

        var symbol = GetComparisonSymbol(node);
        var span = nullOperand.HasSpan ? nullOperand.Span : node.Span;
        context.Report(
            DiagnosticCode.MQ5017_NullComparison,
            ErrorCatalog.GetMessage(DiagnosticCode.MQ5017_NullComparison, symbol),
            span
        );
        return true;
    }

    private static void ReportConstantPredicate(
        SemanticAdvisoryContext context,
        IReadOnlyDictionary<string, ScriptVariableDefinition> variables,
        Node node,
        string clauseName
    )
    {
        if (!node.HasSpan || ContainsNullComparison(node, variables))
            return;

        var decisiveExpression =
            FindDominatingOperand(node, outcome: true) ?? FindDominatingOperand(node, outcome: false);
        bool value;
        if (decisiveExpression is BooleanNode { ObjValue: bool literal })
            value = literal;
        else
        {
            var result = ScriptVariableInitializerEvaluator.EvaluateStaticExpression(node, variables);
            if (!result.Success || result.Value is not bool proven)
                return;
            decisiveExpression = node;
            value = proven;
        }

        var code = value ? DiagnosticCode.MQ5010_TautologicalCondition : DiagnosticCode.MQ5011_ContradictoryCondition;
        if (value && clauseName == "ON")
        {
            context.Report(
                code,
                "ON clause always evaluates to true, so every row pair satisfies the join condition.",
                decisiveExpression.Span,
                new AdvisoryGuidance(
                    "Add the intended match predicate. For an inner join, use CROSS JOIN if every pair is intended.",
                    Explanation: "An ON condition that is always true imposes no restriction on matching rows."
                )
            );
            return;
        }
        var message = (value, clauseName) switch
        {
            (true, _) => $"{clauseName} clause always evaluates to true and has no effect.",
            (false, "ON") => "ON clause always evaluates to false, so no row pairs can match.",
            (false, "FILTER") => "FILTER clause always evaluates to false and excludes every row from this aggregate.",
            _ => $"{clauseName} clause always evaluates to false, so no rows pass this predicate.",
        };
        context.Report(code, message, decisiveExpression.Span);
    }

    internal static Node? FindDominatingOperand(Node expression, bool outcome)
    {
        return expression switch
        {
            BooleanNode { ObjValue: bool value, HasSpan: true } when value == outcome => expression,
            AndNode conjunction when !outcome => FindDominatingOperand(conjunction.Left, false)
                ?? FindDominatingOperand(conjunction.Right, false),
            OrNode disjunction when outcome => FindDominatingOperand(disjunction.Left, true)
                ?? FindDominatingOperand(disjunction.Right, true),
            _ => null,
        };
    }

    private static bool ContainsNullComparison(
        Node node,
        IReadOnlyDictionary<string, ScriptVariableDefinition> variables
    )
    {
        if (IsComparison(node) && HasNullConstant(node, variables))
            return true;

        if (node is not AndNode and not OrNode and not NotNode)
            return false;

        foreach (var child in ParserNodeTraversalRegistry.EnumerateChildren(node))
            if (ContainsNullComparison(child, variables))
                return true;

        return false;
    }

    private static bool IsComparison(Node node) =>
        node is EqualityNode or DiffNode or GreaterNode or GreaterOrEqualNode or LessNode or LessOrEqualNode;

    private static string GetComparisonSymbol(Node node) =>
        node switch
        {
            EqualityNode => "=",
            DiffNode => "<>",
            GreaterNode => ">",
            GreaterOrEqualNode => ">=",
            LessNode => "<",
            LessOrEqualNode => "<=",
            _ => "comparison",
        };

    private static bool IsStaticallyNonNullable(Type? type)
    {
        return type is { IsValueType: true } && Nullable.GetUnderlyingType(type) is null;
    }
}
