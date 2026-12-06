using System.Collections.Generic;
using System.Linq;
using Musoq.Evaluator.Helpers;
using Musoq.Evaluator.Utils.Symbols;
using Musoq.Parser.Nodes;

namespace Musoq.Evaluator.Visitors;

public sealed partial class RewriteQueryVisitor
{
    private Dictionary<AccessMethodNode, AccessMethodNode>? _rewrittenRefreshMethods;

    internal void RewriteAggregateRefresh(AccessMethodNode refresh, RewriteQueryTraverseVisitor traversal)
    {
        _rewrittenRefreshMethods ??= new(ReferenceEqualityComparer.Instance);
        if (_rewrittenRefreshMethods.ContainsKey(refresh))
            return;

        refresh.Accept(traversal);
        _rewrittenRefreshMethods.Add(refresh, (AccessMethodNode)Nodes.Pop());
    }

    private void LoadRefreshMethods(QueryRewriteContext context)
    {
        if (
            !Scope.ScopeSymbolTable.SymbolIsOfType<RefreshMethodsSymbol>(
                context.From.Alias.ToRefreshMethodsSymbolName()
            )
        )
        {
            return;
        }

        var methods = Scope
            .ScopeSymbolTable.GetSymbol<RefreshMethodsSymbol>(context.From.Alias.ToRefreshMethodsSymbolName())
            .RefreshMethods;
        context.UsedRefreshMethods = _rewrittenRefreshMethods is null
            ? methods
            : methods.Select(method => _rewrittenRefreshMethods.GetValueOrDefault(method, method)).ToArray();
    }
}
