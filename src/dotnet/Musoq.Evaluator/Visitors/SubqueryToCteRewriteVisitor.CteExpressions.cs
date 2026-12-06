using System.Collections.Generic;
using System.Linq;
using Musoq.Parser.Nodes;

namespace Musoq.Evaluator.Visitors;

public partial class SubqueryToCteRewriteVisitor
{
    public override void Visit(CteExpressionNode node) => RebuildCteExpression(node, Nodes);

    private static void RebuildCteExpression(CteExpressionNode node, Stack<Node> nodes)
    {
        ArgumentNullException.ThrowIfNull(node);
        var sets = new CteInnerExpressionNode[node.InnerExpression.Length];

        for (var i = node.InnerExpression.Length - 1; i >= 0; --i)
            sets[i] = (CteInnerExpressionNode)nodes.Pop();

        sets = FlattenNestedCteDefinitions(sets);
        var outer = nodes.Pop();

        if (outer is CteExpressionNode innerCte)
        {
            var mergedSets = sets.Concat(innerCte.InnerExpression).ToArray();
            nodes.Push(
                new CteExpressionNode(
                    mergedSets,
                    innerCte.OuterExpression,
                    node.IsRecursive || innerCte.IsRecursive
                ).CopySpansFrom(node)
            );
        }
        else
        {
            nodes.Push(new CteExpressionNode(sets, outer, node.IsRecursive).CopySpansFrom(node));
        }
    }
}
