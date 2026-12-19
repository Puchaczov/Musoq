using System.Collections.Generic;
using Musoq.Evaluator.IR.Bindings;
using Musoq.Evaluator.IR.Expressions;
using Musoq.Evaluator.IR.Logical.Nodes;
using Musoq.Evaluator.IR.Physical;
using Musoq.Evaluator.IR.Physical.Nodes;
using Musoq.Evaluator.IR.Physical.Rewriting;

namespace Musoq.Evaluator.IR.Optimization.Physical;

/// <summary>Runs after source acceptance so eliminating a local sort never accepts provider paging.</summary>
internal sealed class RedundantSortElimination(IReadOnlyDictionary<string, SourcePlanResult> sources)
{
    private readonly Dictionary<PhysicalNode, GlobalOrdering> _orders = new(ReferenceEqualityComparer.Instance);
    private Dictionary<IntermediateProducerId, GlobalOrdering?> _intermediates = [];
    private Dictionary<string, GlobalOrdering?> _stored = new(StringComparer.OrdinalIgnoreCase);

    public string? Reason { get; private set; }

    public PhysicalNode Rewrite(PhysicalNode node)
    {
        if (node is PhysicalCteNode cte)
            return RewriteCte(cte);
        if (node is PhysicalMultiStatementNode { IntermediateProducers.Length: > 0 } statements)
            return RewriteStatements(statements);

        var current = PhysicalPlanRewriter.RewriteChildren(node, Rewrite);
        var order = current switch
        {
            PhysicalSchemaScanNode { SourceContextId: { } id } scan when sources.TryGetValue(id, out var result) =>
                GlobalOrdering.FromSource(scan, result),
            PhysicalCteRefNode { IntermediateProducerId: { } id } => _intermediates.GetValueOrDefault(id),
            PhysicalHashJoinNode
            {
                Kind: JoinKind.Inner or JoinKind.LeftOuter or JoinKind.LeftSemi or JoinKind.LeftAntiSemi
            } join => ProbeOrder(join),
            PhysicalCteRefNode { IntermediateProducerId: null } reference => _stored
                .GetValueOrDefault(reference.CteName)
                ?.Bind(reference.Alias),
            PhysicalProjectNode { IsDistinct: false }
            or PhysicalFilterNode
            or PhysicalQualifyFilterNode
            or PhysicalMaterializeNode
            or PhysicalTakeNode
            or PhysicalSkipNode
            or PhysicalComputeNode
            or PhysicalWindowNode
            or PhysicalMultiStatementNode { Statements.Length: 1 }
            or PhysicalNestedLoopApplyNode
            or PhysicalNestedLoopJoinNode { Kind: JoinKind.Inner or JoinKind.LeftOuter or JoinKind.Cross } => OrderOf(
                current.Children[0]
            ),
            _ => null,
        };
        return current switch
        {
            PhysicalProjectNode project when order is not null => Remember(
                OrderedWindowSelection.Select(project, order, sources),
                order
            ),
            PhysicalSortNode sort => RewriteSort(sort, sort.Input, sort.Keys),
            PhysicalTopNNode top => RewriteSort(top, top.Input, top.Keys),
            PhysicalTopOffsetNode page => RewriteSort(page, page.Input, page.Keys),
            _ => Remember(current, order),
        };
    }

    // Hash joins emit in probe order. Only transfer a fact from an unambiguous
    // direct probe key. A build-side key, or a full join's unmatched tail, cannot prove it.
    private GlobalOrdering? ProbeOrder(PhysicalHashJoinNode join)
    {
        if (join.ProbeKeys is not [ColumnRef probe, ..])
            return null;
        var left = OrderOf(join.Left);
        var right = OrderOf(join.Right);
        var fromLeft = left?.Keys[0].Matches(probe) == true;
        var fromRight = right?.Keys[0].Matches(probe) == true;
        if (fromLeft == fromRight)
            return null;
        return fromLeft ? left : right;
    }

    private PhysicalNode RewriteStatements(PhysicalMultiStatementNode statements)
    {
        var outer = _intermediates;
        _intermediates = new(outer);
        var index = 0;
        var rewritten = PhysicalPlanRewriter.RewriteChildren(
            statements,
            child =>
            {
                var result = Rewrite(child);
                foreach (var producer in statements.IntermediateProducers)
                {
                    if (producer.StatementIndex == index)
                        _intermediates[producer.Source.ProducerId] = OrderOf(result)?.Store(result, intermediate: true);
                }
                index++;
                return result;
            }
        );
        _intermediates = outer;
        return Remember(rewritten, OrderOf(rewritten.Children[^1]));
    }

    private PhysicalNode RewriteCte(PhysicalCteNode cte)
    {
        var outer = _stored;
        _stored = new Dictionary<string, GlobalOrdering?>(outer, StringComparer.OrdinalIgnoreCase);
        var index = 0;
        var rewritten = PhysicalPlanRewriter.RewriteChildren(
            cte,
            child =>
            {
                var result = Rewrite(child);
                if (index < cte.Definitions.Length)
                    _stored[cte.Definitions[index++].Name] = OrderOf(result)?.Store(result);
                return result;
            }
        );
        _stored = outer;
        return Remember(rewritten, OrderOf(rewritten.Children[^1]));
    }

    private PhysicalNode RewriteSort(PhysicalNode node, PhysicalNode input, OrderField[] keys)
    {
        var existing = OrderOf(input);
        if (existing == null || !existing.Satisfies(keys))
        {
            Reason ??= "Retained ordering because no stable global key prefix satisfies the requested order.";
            return Remember(node, GlobalOrdering.FromSort(keys));
        }

        Reason = $"Removed redundant ordering using {existing.Origin} with a matching stable global key prefix.";
        var replacement = node switch
        {
            PhysicalTopNNode top => new PhysicalTakeNode(top.N, input),
            PhysicalTopOffsetNode page => new PhysicalTakeNode(page.Take, new PhysicalSkipNode(page.Skip, input)),
            _ => input,
        };
        return Remember(replacement, existing);
    }

    private GlobalOrdering? OrderOf(PhysicalNode node) => _orders.GetValueOrDefault(node);

    private PhysicalNode Remember(PhysicalNode node, GlobalOrdering? ordering)
    {
        if (ordering != null)
            _orders[node] = ordering;
        return node;
    }
}
