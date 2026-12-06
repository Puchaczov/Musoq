using System.Collections.Generic;
using System.Linq;
using Musoq.Evaluator.Exceptions;
using Musoq.Evaluator.Resources;
using Musoq.Evaluator.Utils.Symbols;
using Musoq.Parser;
using Musoq.Parser.Nodes;

namespace Musoq.Evaluator.Visitors;

public partial class BuildMetadataAndInferTypesVisitor
{
    private readonly Stack<(Dictionary<string, FieldNode> Aliases, SelectNode Projection)> _selectAliasScopes = new();

    internal void PrecollectCurrentQuerySelectAliases(SelectNode select)
    {
        ArgumentNullException.ThrowIfNull(select);

        var aliases = new Dictionary<string, FieldNode>(StringComparer.OrdinalIgnoreCase);
        foreach (var field in select.Fields)
        {
            if (field.Expression is AllColumnsNode)
                continue;

            var alias = field.FieldName;
            if (string.IsNullOrWhiteSpace(alias))
                continue;

            if (string.Equals(alias, field.Expression.ToString(), StringComparison.Ordinal))
                continue;

            aliases.TryAdd(alias, field);
        }

        _selectAliasScopes.Push((aliases, select));
    }

    internal void EndCurrentQuerySelectAliasScope()
    {
        if (_selectAliasScopes.Count > 0)
            _selectAliasScopes.Pop();
    }

    internal FieldNode? ResolveSelectAliasForCurrentClause(string identifier)
    {
        if (
            !CanCurrentClauseUseSelectAlias()
            || !_selectAliasScopes.TryPeek(out var scope)
            || !scope.Aliases.TryGetValue(identifier, out var field)
            || IsCurrentSourceColumnForSelectAlias(identifier)
        )
            return null;

        return field;
    }

    private bool CanCurrentClauseUseSelectAlias()
    {
        return _queryState.QueryPart is QueryPart.Where or QueryPart.GroupBy or QueryPart.Having or QueryPart.Qualify;
    }

    private bool IsQualifiedOrderByProjectionAlias(AccessColumnNode node)
    {
        if (
            _queryState.QueryPart != QueryPart.OrderBy
            || string.IsNullOrEmpty(node.Alias)
            || _selectAliasScopes.Count == 0
        )
            return false;

        var (aliases, projection) = _selectAliasScopes.Peek();
        return aliases.ContainsKey(node.Name)
            && projection.Fields.Count(field =>
                string.Equals(field.FieldName, node.Name, StringComparison.OrdinalIgnoreCase)
            ) == 1;
    }

    private bool IsCurrentSourceColumnForSelectAlias(string name)
    {
        if (string.IsNullOrEmpty(name))
            return false;

        var hasProcessedQueryId = _semanticState.Subqueries.HasCurrentProcessedQueryId();
        var identifier = hasProcessedQueryId
            ? _sourceBinding.CurrentScope[MetaAttributes.ProcessedQueryId]
            : _sourceBinding.Identifier;

        if (string.IsNullOrEmpty(identifier))
            return false;

        if (!_sourceBinding.CurrentScope.ScopeSymbolTable.TryGetSymbol<TableSymbol>(identifier, out var tableSymbol))
            return false;

        try
        {
            if (tableSymbol.GetColumnByAliasAndName(identifier, name) != null)
                return true;
        }
        catch (KeyNotFoundException) { }
        catch (InvalidOperationException) { }

        try
        {
            var (_, table, _) = tableSymbol.GetTableByColumnName(name);
            return table != null;
        }
        catch (AmbiguousColumnException)
        {
            return true;
        }
    }

    internal static Node CloneExpression(Node expression)
    {
        var cloneVisitor = new SelectAliasCloneVisitor();
        var cloneTraverser = new CloneTraverseVisitor(cloneVisitor);
        expression.Accept(cloneTraverser);
        return cloneVisitor.ClonedNode;
    }

    private sealed class SelectAliasCloneVisitor : CloneQueryVisitor
    {
        public Node ClonedNode => Nodes.Peek();
    }
}
