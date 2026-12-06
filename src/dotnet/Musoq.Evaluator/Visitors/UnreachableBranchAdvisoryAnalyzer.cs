using System.Collections.Generic;
using System.Linq;
using System.Text;
using Musoq.Parser;
using Musoq.Parser.Diagnostics;
using Musoq.Parser.Nodes;

namespace Musoq.Evaluator.Visitors;

internal static class UnreachableBranchAdvisoryAnalyzer
{
    public static void Analyze(SemanticAdvisoryContext context)
    {
        var variables = context.Metadata.ScriptVariableDefinitions.ToDictionary(
            static definition => definition.Name,
            StringComparer.Ordinal
        );
        var resolver = context.Constants;

        Visit(context, context.Query, variables, resolver, new HashSet<Node>(ReferenceEqualityComparer.Instance));

        if (!ReferenceEquals(context.SourceQuery, context.Query))
        {
            Visit(
                context,
                context.SourceQuery,
                variables,
                resolver,
                new HashSet<Node>(ReferenceEqualityComparer.Instance)
            );
        }
    }

    private static void Visit(
        SemanticAdvisoryContext context,
        Node node,
        IReadOnlyDictionary<string, ScriptVariableDefinition> variables,
        PredicateConstantResolver resolver,
        HashSet<Node> visited
    )
    {
        if (!visited.Add(node))
            return;

        switch (node)
        {
            case CaseNode caseNode:
                AnalyzeCase(context, caseNode, variables, resolver);
                break;
            case CoalesceNode coalesce:
                AnalyzeCoalesce(context, coalesce, variables);
                break;
        }

        foreach (var child in ParserNodeTraversalRegistry.EnumerateChildren(node))
            Visit(context, child, variables, resolver, visited);
    }

    private static void AnalyzeCase(
        SemanticAdvisoryContext context,
        CaseNode caseNode,
        IReadOnlyDictionary<string, ScriptVariableDefinition> variables,
        PredicateConstantResolver resolver
    )
    {
        var seenDeterministicConditions = new HashSet<(string Expression, string SourceAliases)>();
        var sourceAliases = new StringBuilder();
        List<(NumericCondition Condition, Node When)>? earlierNumericBranches = null;
        var tailIsUnreachable = false;
        var tailWarningReported = false;

        for (var index = 0; index < caseNode.WhenThenPairs.Length; index++)
        {
            var pair = caseNode.WhenThenPairs[index];
            if (tailIsUnreachable)
            {
                if (!tailWarningReported)
                {
                    Report(context, pair.When, "A CASE branch follows a condition that is always true.");
                    tailWarningReported = true;
                }

                continue;
            }

            var condition = pair.When is WhenNode when ? when.Expression : pair.When;
            if (TryEvaluate(condition, variables, out var value))
            {
                if (value is not bool boolValue)
                {
                    continue;
                }

                if (boolValue)
                {
                    tailIsUnreachable = true;
                }
                else
                {
                    Report(context, pair.When, "A CASE WHEN condition is always false or UNKNOWN.");
                }

                continue;
            }

            sourceAliases.Clear();
            if (
                IsDeterministic(condition, sourceAliases)
                && !seenDeterministicConditions.Add((condition.Id, sourceAliases.ToString()))
            )
            {
                Report(context, pair.When, "A deterministic CASE WHEN condition is duplicated and cannot be selected.");
                continue;
            }

            if (
                AdvisoryNumericFacts.GetCondition(context, resolver, condition)
                is not { InDomain.IsEmpty: false } numeric
            )
                continue;
            earlierNumericBranches ??= [];
            ReportShadowedBranch(context, condition, numeric, earlierNumericBranches);
        }

        if (tailIsUnreachable && !tailWarningReported)
            Report(context, caseNode.Else, "A CASE ELSE branch follows a condition that is always true.");
    }

    private static void ReportShadowedBranch(
        SemanticAdvisoryContext context,
        Node when,
        NumericCondition numeric,
        List<(NumericCondition Condition, Node When)> earlier
    )
    {
        var current = numeric.InDomain;
        foreach (var (condition, previousWhen) in earlier)
        {
            if (
                !AdvisoryNumericFacts.SameColumn(numeric.Column, condition.Column)
                || condition.InDomain.Intersect(current) != current
            )
                continue;

            context.Report(
                DiagnosticCode.MQ5008_UnreachableCode,
                "This CASE WHEN cannot be selected because its matches are covered by an earlier condition.",
                when.Span,
                new AdvisoryGuidance(
                    "Move the more specific WHEN before the broader one if it should take precedence.",
                    Related: new AdvisoryRelatedSpan(previousWhen.Span, "Earlier matching CASE WHEN")
                )
            );
            return;
        }

        if (earlier.Count < 256)
            earlier.Add((numeric, when));
    }

    private static void AnalyzeCoalesce(
        SemanticAdvisoryContext context,
        CoalesceNode coalesce,
        IReadOnlyDictionary<string, ScriptVariableDefinition> variables
    )
    {
        if (!IsProvablyNonNull(coalesce.Left, variables))
            return;

        var span = coalesce.Right.HasSpan ? coalesce.Right.Span : coalesce.Span;
        context.Report(
            DiagnosticCode.MQ5008_UnreachableCode,
            ErrorCatalog.GetMessage(DiagnosticCode.MQ5008_UnreachableCode),
            span
        );
    }

    private static bool IsProvablyNonNull(
        Node expression,
        IReadOnlyDictionary<string, ScriptVariableDefinition> variables
    )
    {
        if (TryEvaluate(expression, variables, out var value))
            return value != null;

        if (expression is NullNode || expression.ReturnType is NullNode.NullType)
            return false;

        var type = expression.ReturnType;
        return type is { IsValueType: true } && Nullable.GetUnderlyingType(type) == null && type != typeof(void);
    }

    private static bool TryEvaluate(
        Node expression,
        IReadOnlyDictionary<string, ScriptVariableDefinition> variables,
        out object? value
    )
    {
        var result = ScriptVariableInitializerEvaluator.EvaluateStaticExpression(expression, variables);
        if (!result.Success)
        {
            value = null;
            return false;
        }

        value = result.Value;
        return true;
    }

    private static bool IsDeterministic(Node node, StringBuilder sourceAliases)
    {
        if (node is AccessMethodNode or CaseNode or CoalesceNode)
            return false;

        if (node is AccessColumnNode column)
        {
            sourceAliases.Append(column.Alias?.Length ?? 0).Append(':').Append(column.Alias);
            return true;
        }

        if (node is ConstantValueNode or NullNode or ScriptVariableReferenceNode or ParameterReferenceNode)
            return true;

        var hasChildren = false;
        foreach (var child in ParserNodeTraversalRegistry.EnumerateChildren(node))
        {
            if (!IsDeterministic(child, sourceAliases))
                return false;
            hasChildren = true;
        }

        return hasChildren;
    }

    private static void Report(SemanticAdvisoryContext context, Node node, string message)
    {
        if (!node.HasSpan && !ReferenceEquals(context.SourceQuery, context.Query))
            return;

        var span = node.HasSpan ? node.Span : TextSpan.Empty;
        context.Report(DiagnosticCode.MQ5008_UnreachableCode, message, span);
    }
}
