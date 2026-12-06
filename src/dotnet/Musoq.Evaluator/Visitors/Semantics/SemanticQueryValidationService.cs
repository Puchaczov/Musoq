using System.Collections.Generic;
using System.Linq;
using Musoq.Evaluator.Exceptions;
using Musoq.Evaluator.Helpers;
using Musoq.Evaluator.Visitors.Helpers.Subqueries;
using Musoq.Parser;
using Musoq.Parser.Nodes;
using static Musoq.Evaluator.Visitors.BuildMetadataAndInferTypesVisitorUtilities;

namespace Musoq.Evaluator.Visitors;

internal sealed class SemanticQueryValidationService(
    SemanticDiagnosticReporter diagnosticReporter,
    CompilationOptions? compilationOptions = null
)
{
    private readonly CompilationOptions _compilationOptions = compilationOptions ?? new CompilationOptions();

    public void ValidateExpressionIsBoolean(Node expression, string context)
    {
        var expressionType = BinaryOperatorTypeRules.NormalizeOperandType(expression.ReturnType);
        if (BinaryOperatorTypeRules.CanSkipStaticTypeValidation(expressionType))
            return;

        if (expressionType == typeof(bool))
            return;

        var message = SemanticExpressionDiagnosticFacts.CreateBooleanContextTypeMismatchMessage(
            expression,
            expressionType,
            context
        );

        if (diagnosticReporter.TryReportTypeMismatch(message, expression))
            return;

        throw new TypeMismatchException(
            typeof(bool),
            expressionType,
            expression.HasSpan ? expression.Span : TextSpan.Empty
        );
    }

    public void ValidateSelectFieldsArePrimitive(FieldNode[] fields, string context)
    {
        if (!_compilationOptions.UsePrimitiveTypeValidation)
            return;

        foreach (var field in fields)
        {
            var returnType = field.Expression.ReturnType;
            if (IsValidQueryExpressionType(returnType))
                continue;

            if (diagnosticReporter.TryReportInvalidExpressionType(field, returnType, context, field.Expression))
                continue;

            throw new InvalidQueryExpressionTypeException(field, returnType, context);
        }
    }

    public void ValidateExpressionIsPrimitive(Node expression, string context)
    {
        if (!_compilationOptions.UsePrimitiveTypeValidation)
            return;

        var returnType = expression.ReturnType;
        if (IsValidQueryExpressionType(returnType))
            return;

        if (diagnosticReporter.TryReportInvalidExpressionType(expression.ToString(), returnType, context, expression))
            return;

        throw new InvalidQueryExpressionTypeException(expression.ToString(), returnType, context);
    }

    public void ValidateGroupBySemantics(SelectNode select, GroupByNode groupBy, bool hasExplicitGroupBy)
    {
        var groupByExpressions = groupBy.Fields.ToLookup(
            static field => field.Expression.ToString(),
            static field => field.Expression,
            StringComparer.OrdinalIgnoreCase
        );
        var groupByColumns = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var field in groupBy.Fields)
            CollectColumnNames(field.Expression, groupByColumns);

        var groupByNames = groupBy.Fields.Select(f => f.Expression.ToString()).ToArray();
        var groupByFields = groupBy
            .Fields.Select(field => (field.Expression, GetExpressionSpan(field.Expression)))
            .ToArray();

        foreach (var field in select.Fields)
        {
            if (!hasExplicitGroupBy && ContainsAggregateFunction(field.Expression))
                continue;

            var column = FindUngroupedColumn(field.Expression, groupByExpressions, groupByColumns);
            if (column == null)
                continue;

            var location = column.HasSpan ? (Node)column : field;
            if (
                diagnosticReporter.TryReportNonAggregatedColumnInSelect(
                    column.Name,
                    groupByNames,
                    groupByFields,
                    field,
                    location
                )
            )
                continue;

            throw new NonAggregatedColumnInSelectException(column.Name, groupByNames, location.SpanOrEmpty());
        }
    }

    private static AccessColumnNode? FindUngroupedColumn(
        Node expression,
        ILookup<string, Node> keys,
        IReadOnlySet<string> groupedColumns
    )
    {
        if (
            expression is AccessMethodNode aggregate && aggregate.IsAggregateMethod()
            || expression is WindowFunctionNode or ScalarSubqueryNode or ExistsQueryNode
            || keys[expression.ToString()]
                .Any(key => GroupingExpressionEquality.HasSameStructureAndValues(key, expression))
        )
            return null;

        if (expression is AccessColumnNode column)
            return groupedColumns.Contains(column.ToString()) ? null : column;

        // Subquery bodies own their own grouping scopes. Outer operands still belong to this projection.
        if (expression is InQueryNode membership)
            return FindUngroupedColumn(membership.Left, keys, groupedColumns);
        if (expression is QuantifiedSubqueryNode quantified)
            return FindUngroupedColumn(quantified.Left, keys, groupedColumns);
        if (expression is SubqueryApplyNode { IsBound: false } apply)
            return apply.Operand == null ? null : FindUngroupedColumn(apply.Operand, keys, groupedColumns);

        foreach (var child in ParserNodeChildTraversal.EnumerateChildren(expression))
        {
            if (FindUngroupedColumn(child, keys, groupedColumns) is { } ungrouped)
                return ungrouped;
        }

        return null;
    }

    private static TextSpan GetExpressionSpan(Node expression)
    {
        if (expression.HasSpan)
            return expression.Span;

        var childSpans = ParserNodeTraversalRegistry
            .EnumerateChildren(expression)
            .Select(GetExpressionSpan)
            .Where(static span => !span.IsEmpty)
            .ToArray();
        if (childSpans.Length == 0)
            return TextSpan.Empty;

        return childSpans[0].Through(childSpans[^1]);
    }
}
