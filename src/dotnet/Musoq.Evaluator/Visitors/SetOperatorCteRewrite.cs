using System.Collections.Generic;
using System.Linq;
using Musoq.Evaluator.Visitors.Helpers.Subqueries;
using Musoq.Parser.Nodes;

namespace Musoq.Evaluator.Visitors;

public partial class SubqueryToCteRewriteVisitor
{
    private bool _hasComputedSetOrder;

    internal RootNode NormalizeSetOrderAfterCorrelation(SubqueryToCteRewriteTraverseVisitor traversal)
    {
        if (!_hasComputedSetOrder)
            return Root;

        var ordering = new SetResultOrderRewriter(set => CreateOrderedSetResult(set, traversal));
        Root.Accept(new CloneTraverseVisitor(ordering));
        return ordering.Root;
    }

    private void RewriteSetOperator(SetOperatorNode node)
    {
        _hasComputedSetOrder |= NeedsSetResultQuery(node);
        RebuildSetOperator(node, Nodes, null);
    }

    private static bool NeedsSetResultQuery(SetOperatorNode node) =>
        node.ResultOrderBy?.Fields.Any(field =>
            field.Expression is not IdentifierNode || field.Expression is AccessObjectArrayNode or AccessObjectKeyNode
        ) == true;

    private static void RebuildSetOperator(
        SetOperatorNode node,
        Stack<Node> nodes,
        Func<SetOperatorNode, Node>? orderResult
    )
    {
        var take = node.ResultTake != null ? nodes.Pop() as TakeNode : null;
        var skip = node.ResultSkip != null ? nodes.Pop() as SkipNode : null;
        var orderBy = node.ResultOrderBy != null ? nodes.Pop() as OrderByNode : null;
        var right = nodes.Pop();
        var left = nodes.Pop();

        var cteDefinitions = new List<CteInnerExpressionNode>();
        left = UnwrapSetOperandCtes(left, cteDefinitions);
        right = UnwrapSetOperandCtes(right, cteDefinitions);

        var set = RecreateSetOperator(node, left, right, orderBy, skip, take);
        var result =
            orderResult != null && NeedsSetResultQuery(set)
                ? UnwrapSetOperandCtes(orderResult(set), cteDefinitions)
                : set;
        nodes.Push(cteDefinitions.Count == 0 ? result : new CteExpressionNode(cteDefinitions.ToArray(), result));
    }

    private Node CreateOrderedSetResult(SetOperatorNode set, SubqueryToCteRewriteTraverseVisitor traversal)
    {
        var name = CreateUniqueDerivedTableName();
        var rows = new CteInnerExpressionNode(RecreateSetOperator(set, set.Left, set.Right, null, null, null), name);
        var resultQuery = new QueryNode(
            new SelectNode([new FieldNode(new AllColumnsNode(name), 0, null)]),
            new Parser.ExpressionFromNode(new Parser.InMemoryTableFromNode(name, name)),
            null,
            null,
            set.ResultOrderBy,
            set.ResultSkip,
            set.ResultTake
        );
        resultQuery.Accept(traversal);
        List<CteInnerExpressionNode> definitions = [rows];
        var outer = UnwrapSetOperandCtes(Nodes.Pop(), definitions);
        return new CteExpressionNode(definitions.ToArray(), outer);
    }

    private sealed class SetResultOrderRewriter(Func<SetOperatorNode, Node> orderResult) : CloneQueryVisitor
    {
        public override void Visit(UnionNode node) => RebuildSetOperator(node, Nodes, orderResult);

        public override void Visit(UnionAllNode node) => RebuildSetOperator(node, Nodes, orderResult);

        public override void Visit(ExceptNode node) => RebuildSetOperator(node, Nodes, orderResult);

        public override void Visit(IntersectNode node) => RebuildSetOperator(node, Nodes, orderResult);

        public override void Visit(CteExpressionNode node) => RebuildCteExpression(node, Nodes);
    }

    private static Node UnwrapSetOperandCtes(Node operand, List<CteInnerExpressionNode> definitions)
    {
        while (operand is CteExpressionNode cteExpression)
        {
            definitions.AddRange(cteExpression.InnerExpression);
            operand = cteExpression.OuterExpression;
        }

        return operand;
    }

    private static SetOperatorNode RecreateSetOperator(SetOperatorNode node, Node left, Node right) =>
        RecreateSetOperator(node, left, right, node.ResultOrderBy, node.ResultSkip, node.ResultTake);

    private static SetOperatorNode RecreateSetOperator(
        SetOperatorNode node,
        Node left,
        Node right,
        OrderByNode? orderBy,
        SkipNode? skip,
        TakeNode? take
    )
    {
        return node switch
        {
            UnionNode => new UnionNode(
                node.ResultTableName,
                node.Keys,
                left,
                right,
                node.IsNested,
                node.IsTheLastOne,
                orderBy,
                skip,
                take
            )
            {
                KeySpans = node.KeySpans,
            },
            UnionAllNode => new UnionAllNode(
                node.ResultTableName,
                node.Keys,
                left,
                right,
                node.IsNested,
                node.IsTheLastOne,
                orderBy,
                skip,
                take
            )
            {
                KeySpans = node.KeySpans,
            },
            ExceptNode => new ExceptNode(
                node.ResultTableName,
                node.Keys,
                left,
                right,
                node.IsNested,
                node.IsTheLastOne,
                orderBy,
                skip,
                take
            )
            {
                KeySpans = node.KeySpans,
            },
            IntersectNode => new IntersectNode(
                node.ResultTableName,
                node.Keys,
                left,
                right,
                node.IsNested,
                node.IsTheLastOne,
                orderBy,
                skip,
                take
            )
            {
                KeySpans = node.KeySpans,
            },
            _ => throw SubqueryDiagnosticFactory.InvalidSubquery(
                "EXISTS subquery projection",
                $"Unsupported set operator {node.GetType().Name} in EXISTS subquery.",
                node
            ),
        };
    }
}
