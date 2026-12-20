using System.Collections.Generic;
using System.Linq;
using Musoq.Evaluator.Exceptions;
using Musoq.Evaluator.Resources;
using Musoq.Evaluator.Utils.Symbols;
using Musoq.Parser;
using Musoq.Parser.Diagnostics;
using Musoq.Parser.Nodes;
using Musoq.Schema;

namespace Musoq.Evaluator.Visitors;

public partial class BuildMetadataAndInferTypesVisitor
{
    public override void Visit(AccessRawIdentifierNode node)
    {
        ArgumentNullException.ThrowIfNull(node);
        PushSemanticNode(new AccessRawIdentifierNode(node.Name, node.ReturnType));
    }

    public override void Visit(AccessColumnNode node)
    {
        ArgumentNullException.ThrowIfNull(node);
        if (TryBindSetResultModifierColumn(node.Name, node.Alias, node))
            return;

        if (!string.IsNullOrEmpty(node.Alias) && _enumBinding.QueryLocalTypes.TryGetValue(node.Alias, out var enumType))
        {
            ReportEnumSemanticError(
                DiagnosticCode.MQ3110_UnsupportedEnumOperator,
                $"Static enum member syntax '{node.Alias}.{node.Name}' is not supported. Use the exact quoted member name '{node.Name}' in an enum context.",
                node
            );
            var recovery = CreateEnumCarrierLiteral(EnumScalarValue.FromRaw(enumType.UnderlyingKind, 0), node.Span);
            MarkEnumExpression(recovery, enumType);
            PushSemanticNode(recovery);
            return;
        }

        var hasProcessedQueryId = _semanticState.Subqueries.HasCurrentProcessedQueryId();
        var primaryIdentifier = hasProcessedQueryId
            ? _sourceBinding.CurrentScope[MetaAttributes.ProcessedQueryId]
            : _sourceBinding.Identifier;
        var identifier = string.IsNullOrEmpty(primaryIdentifier) ? node.Alias : primaryIdentifier;

        if (
            DiagnosticContext?.HasErrors == true
            && _diagnosticRecoveryAliases.Contains(string.IsNullOrEmpty(node.Alias) ? identifier : node.Alias)
        )
        {
            PushSemanticNode(new AccessColumnNode(node.Name, node.Alias, typeof(object), node.Span));
            return;
        }

        if (string.IsNullOrEmpty(identifier))
            throw VisitorException.CreateForProcessingFailure(
                VisitorName,
                VisitorOperationNames.VisitAccessColumnNode,
                "No valid identifier found for column access",
                "Ensure the query has proper FROM clause and table aliases are correctly specified."
            );

        var tableSymbol = _sourceBinding.CurrentScope.ScopeSymbolTable.TryGetSymbol<TableSymbol>(
            identifier,
            out var resolvedTableSymbol
        )
            ? resolvedTableSymbol
            : null;
        var isOuterReference = false;
        if (
            !string.IsNullOrEmpty(node.Alias)
            && (tableSymbol is null || !tableSymbol.ContainsAlias(node.Alias))
            && _semanticState.Subqueries.ResolveSubqueryOuterTable(node.Alias) is { } outerTable
        )
        {
            tableSymbol = outerTable;
            identifier = node.Alias;
            isOuterReference = true;
        }
        if (tableSymbol == null)
        {
            var missingAlias = !string.IsNullOrEmpty(node.Alias) ? node.Alias : identifier;
            if (DiagnosticContext?.HasErrors == true)
            {
                PushSemanticNode(new AccessColumnNode(node.Name, node.Alias, typeof(string), node.Span));
                return;
            }

            if (TryReportUnknownAlias(missingAlias, GetVisibleAliases(), node))
            {
                PushSemanticNode(new AccessColumnNode(node.Name, node.Alias, typeof(string), node.Span));
                return;
            }
        }

        if (tableSymbol is null)
            throw new UnknownAliasException(identifier, node.SpanOrEmpty(), GetVisibleAliases());

        if (!string.IsNullOrEmpty(node.Alias) && !tableSymbol.ContainsAlias(node.Alias))
        {
            if (TryReportUnknownAlias(node.Alias, tableSymbol.CompoundTables, node))
            {
                PushSemanticNode(new AccessColumnNode(node.Name, node.Alias, typeof(object), node.Span));
                return;
            }

            throw VisitorException.CreateForProcessingFailure(
                VisitorName,
                VisitorOperationNames.VisitAccessColumnNode,
                $"Unknown alias '{node.Alias}'",
                "Verify that the alias is defined in the FROM or JOIN clause."
            );
        }

        var tuple = !string.IsNullOrEmpty(node.Alias)
            ? tableSymbol.GetTableByAlias(node.Alias)
            : tableSymbol.GetTableByColumnName(node.Name, node.SpanOrEmpty());

        if (
            tuple.Table is null
            && string.IsNullOrEmpty(node.Alias)
            && _semanticState.Subqueries.ResolveUnqualifiedSubqueryOuterAlias(node) is { } outerAlias
        )
        {
            tuple = _semanticState.Subqueries.ResolveSubqueryOuterTable(outerAlias)!.GetTableByAlias(outerAlias);
            isOuterReference = true;
        }

        var matchingColumns = tuple.Table?.GetColumnsByName(node.Name) ?? [];
        if (matchingColumns.Length > 1)
            throw new AmbiguousColumnException(
                node.Name,
                tuple.TableName ?? identifier,
                tuple.TableName ?? identifier,
                node.SpanOrEmpty()
            );

        ISchemaColumn? column;
        try
        {
            column = tuple.Table?.GetColumnByName(node.Name);
        }
        catch (KeyNotFoundException)
        {
            column = null;
        }
        catch (Exception exception)
        {
            throw new SchemaProviderFailureException(exception);
        }

        if (column == null)
        {
            if (IsQualifiedOrderByProjectionAlias(node))
            {
                var guidance =
                    $"Use the SELECT alias {DiagnosticSafety.QuoteForDisplay(node.Name)} without a source qualifier in ORDER BY.";
                var failure = new UnknownColumnOrAliasException(node.Name, guidance, node.SpanOrEmpty());
                if (DiagnosticContext == null)
                    throw failure;

                DiagnosticContext.ReportException(failure, node.SpanOrEmpty());
                PushSemanticNode(new AccessColumnNode(node.Name, node.Alias, typeof(object), node.Span));
                return;
            }

            var diagnosticTable = tuple.Table ?? (tableSymbol.IsCompoundTable ? null : tableSymbol.FullTable);
            if (TryReportOrThrowUnknownColumn(node.Name, tuple.Table?.Columns ?? [], node, diagnosticTable))
                PushSemanticNode(new AccessColumnNode(node.Name, node.Alias, typeof(object), node.Span));
            return;
        }

        if (tuple.TableName == null)
        {
            if (TryReportOrThrowUnknownColumn(node.Name, tuple.Table?.Columns ?? [], node))
                PushSemanticNode(new AccessColumnNode(node.Name, node.Alias, typeof(object), node.Span));
            return;
        }

        AddAssembly(column.ColumnType.Assembly);
        node.ChangeReturnType(column.ColumnType);

        var usedColumns = ResolveUsedSourceColumns(tuple.TableName, isOuterReference);
        if (usedColumns is not null && column is not ApplyOrdinalityColumn)
            if (usedColumns.All(c => c.ColumnName != column.ColumnName))
                usedColumns.Add(column);

        var accessColumn = StructuralProjectionColumns.CreateAccess(column, tuple.TableName, node.Span);
        accessColumn.WithFullSpan(node.FullSpan);
        if (column is ScalarEnumResultColumn wrapped)
            _enumBinding.WrappedScalarElements[accessColumn] = wrapped.ElementType;
        if (column.EnumType != null)
            MarkEnumExpression(accessColumn, column.EnumType);
        RegisterNullableInterpretationColumn(accessColumn, column, tableSymbol.CanAliasBeMissing(tuple.TableName));
        PushSemanticNode(
            isOuterReference
                ? _semanticState.Subqueries.CaptureOuterValue(accessColumn, accessColumn.Alias, column.EnumType)
                : accessColumn
        );
    }

    public override void Visit(AllColumnsNode node)
    {
        ArgumentNullException.ThrowIfNull(node);

        if (AggregateWildcardArgumentScope.IsActive)
        {
            PushSemanticNode(node);
            return;
        }

        var identifier = _sourceBinding.Identifier;
        var tableSymbol = _sourceBinding.CurrentScope.ScopeSymbolTable.GetSymbol<TableSymbol>(identifier);

        Node[]? inferredReplaceExpressions = null;
        if (node.ReplaceItems is { Length: > 0 })
        {
            inferredReplaceExpressions = new Node[node.ReplaceItems.Length];
            for (var i = node.ReplaceItems.Length - 1; i >= 0; i--)
                inferredReplaceExpressions[i] = PopSemanticNode("Visit(AllColumnsNode).ReplaceItem");
        }

        var columns =
            tableSymbol.IsCompoundTable && string.IsNullOrWhiteSpace(node.Alias)
                ? ProcessCompoundTable(node, tableSymbol, inferredReplaceExpressions)
                : ProcessSingleTable(
                    node,
                    tableSymbol,
                    ResolveSingleTableStarIdentifier(node, tableSymbol, identifier),
                    inferredReplaceExpressions
                );
        _resultShapeBindingService.BindStar(node, columns);
        PushSemanticNode(node);
    }

    private List<ISchemaColumn>? ResolveUsedSourceColumns(string alias, bool isOuterReference)
    {
        if (!isOuterReference && _sourceBinding.AliasToSchemaFromNodeMap.TryGetValue(alias, out var source))
            return _sourceBinding.UsedColumns.GetValueOrDefault(source);

        var queryKey = isOuterReference
            ? _semanticState.Subqueries.ResolveOuterSubquerySourceKey(alias)
            : _sourceBinding.SchemaFromKey;
        return _sourceBinding
            .UsedColumns.FirstOrDefault(entry => entry.Key.Alias == alias && entry.Key.QueryId == queryKey)
            .Value;
    }

    private static string ResolveSingleTableStarIdentifier(
        AllColumnsNode node,
        TableSymbol tableSymbol,
        string identifier
    )
    {
        return string.IsNullOrWhiteSpace(node.Alias) && tableSymbol.CompoundTables.Length == 1
            ? tableSymbol.CompoundTables[0]
            : identifier;
    }

    public override void Visit(IdentifierNode node)
    {
        ArgumentNullException.ThrowIfNull(node);
        if (TryBindSetResultModifierColumn(node.Name, string.Empty, node))
            return;

        if (_queryState.QueryPart is not (QueryPart.From or QueryPart.AsOfTieBreak))
        {
            if (
                _queryState.QueryPart == QueryPart.OrderBy
                && _resultShape.SelectFieldAliases.TryGetValue(node.Name, out var aliasExpression)
            )
            {
                PushSemanticNode(aliasExpression);
                return;
            }

            var tableSymbol = _sourceBinding.CurrentScope.ScopeSymbolTable.GetSymbol<TableSymbol>(
                _sourceBinding.Identifier
            );
            var binding = _columnPropertyBindingService.ResolveIdentifier(tableSymbol, node.Name, node.SpanOrEmpty());
            if (binding.Kind == SemanticIdentifierBindingKind.Column)
            {
                var column =
                    binding.Column
                    ?? throw VisitorException.CreateForProcessingFailure(
                        VisitorName,
                        VisitorOperationNames.VisitAccessColumnNode,
                        $"Column binding for '{node.Name}' did not include a column."
                    );
                Visit(
                    new AccessColumnNode(
                        column.ColumnName,
                        binding.SourceAlias ?? string.Empty,
                        column.ColumnType,
                        node.Span,
                        column.IntendedTypeName
                    )
                );
                return;
            }

            if (binding.Kind == SemanticIdentifierBindingKind.Identifier)
            {
                PushSemanticNode(new IdentifierNode(node.Name));
                return;
            }

            if (
                _semanticState.Subqueries.ResolveUnqualifiedSubqueryOuterAlias(
                    new AccessColumnNode(node.Name, string.Empty, node.ReturnType ?? typeof(object), node.Span)
                ) is
                { } outerAlias
            )
            {
                Visit(new AccessColumnNode(node.Name, outerAlias, node.ReturnType ?? typeof(object), node.Span));
                return;
            }

            if (
                binding.Kind == SemanticIdentifierBindingKind.UnknownAlias
                && TryReportUnknownAlias(binding.UnknownAlias!, binding.AvailableAliases, node)
            )
            {
                PushSemanticNode(new IdentifierNode(node.Name));
                return;
            }

            var diagnosticTable = tableSymbol.IsCompoundTable ? null : tableSymbol.FullTable;
            if (TryReportOrThrowUnknownColumn(node.Name, binding.AvailableColumns, node, diagnosticTable))
            {
                PushSemanticNode(new IdentifierNode(node.Name, typeof(object), node.SpanOrEmpty()));
                return;
            }

            throw VisitorException.CreateForProcessingFailure(
                VisitorName,
                VisitorOperationNames.VisitAccessColumnNode,
                $"Column '{node.Name}' could not be resolved.",
                "Verify that the column exists in the current query scope."
            );
        }

        PushSemanticNode(new IdentifierNode(node.Name, null, node.Span));
    }
}
