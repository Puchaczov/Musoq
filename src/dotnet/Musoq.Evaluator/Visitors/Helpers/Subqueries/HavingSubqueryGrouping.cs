using System.Linq;
using Musoq.Evaluator.Helpers;
using Musoq.Parser.Nodes;

namespace Musoq.Evaluator.Visitors.Helpers.Subqueries;

internal static class HavingSubqueryGrouping
{
    internal static bool RequiresProjectionBinding(GroupByNode groupBy) =>
        groupBy.IsAll || groupBy.Fields.Any(field => field.Expression is IntegerNode or IdentifierNode);

    internal static void ValidatePredicateInputs(Node expression, FieldNode[] keys)
    {
        if (expression is AccessMethodNode method && method.IsAggregateMethod())
            return;

        if (expression is SubqueryApplyNode apply)
        {
            if (
                apply.Kind
                is SubqueryApplyKind.Exists
                    or SubqueryApplyKind.In
                    or SubqueryApplyKind.Any
                    or SubqueryApplyKind.All
            )
            {
                if (
                    apply.Bindings.Any(input => !IsGroupExpression(input, keys))
                    || (apply.Operand is { } operand && !IsGroupExpression(operand, keys))
                )
                    throw SubqueryDiagnosticFactory.InvalidHavingGroupReference(apply);
            }
            return;
        }

        foreach (var child in ParserNodeChildTraversal.EnumerateChildren(expression))
            ValidatePredicateInputs(child, keys);
    }

    private static bool IsGroupExpression(Node expression, FieldNode[] keys)
    {
        if (
            expression is SubqueryParameterNode
            || keys.Any(key => GroupingExpressionEquality.Matches(key.Expression, expression))
        )
            return true;
        return expression switch
        {
            AccessColumnNode or RowPresenceNode => false,
            AccessMethodNode method when method.IsAggregateMethod() => true,
            SubqueryApplyNode apply => apply.Bindings.All(binding => IsGroupExpression(binding, keys))
                && (apply.Operand is null || IsGroupExpression(apply.Operand, keys)),
            _ => ParserNodeChildTraversal.EnumerateChildren(expression).All(child => IsGroupExpression(child, keys)),
        };
    }
}
