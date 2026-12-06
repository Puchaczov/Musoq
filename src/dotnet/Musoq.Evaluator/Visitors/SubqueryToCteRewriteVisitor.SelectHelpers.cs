using Musoq.Parser.Nodes;

namespace Musoq.Evaluator.Visitors;

public partial class SubqueryToCteRewriteVisitor
{
    private static QueryNode GetLeftmostQuery(Node node)
    {
        var current = node;

        while (current is CteExpressionNode cteExpression)
            current = cteExpression.OuterExpression;

        while (current is SingleSetNode singleSet)
            current = singleSet.Query;

        while (current is SetOperatorNode setOp)
        {
            current = setOp.Left;
            while (current is CteExpressionNode cteExpression)
                current = cteExpression.OuterExpression;
            while (current is SingleSetNode singleSet)
                current = singleSet.Query;
        }

        return (QueryNode)current;
    }

    private static string GetSubqueryOutputColumnName(FieldNode field)
    {
        if (field.HasExplicitFieldName)
            return field.FieldName;

        return field.Expression switch
        {
            AccessColumnNode accessColumn => accessColumn.Name,
            DotNode { Root: IdentifierNode, Expression: IdentifierNode column } => column.Name,
            _ => field.FieldName,
        };
    }

    private static bool ShouldRenameSubqueryOutput(FieldNode field) =>
        field
            is { HasExplicitFieldName: false, Expression: DotNode or AccessColumnNode { Alias: not null and not "" } };

    private static QueryNode RenameSelectColumn(QueryNode query, string newAlias)
    {
        FieldNode[] newFields = [.. query.Select.Fields];
        var field = newFields[0];
        newFields[0] = new FieldNode(field.Expression, field.FieldOrder, newAlias, field.Span);

        return new QueryNode(
            new SelectNode(newFields, query.Select.IsDistinct),
            query.From,
            query.Where,
            query.GroupBy,
            query.OrderBy,
            query.Skip,
            query.Take,
            query.Window,
            query.Qualify,
            default
        );
    }
}
