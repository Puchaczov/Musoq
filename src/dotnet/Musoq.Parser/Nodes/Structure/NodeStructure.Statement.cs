namespace Musoq.Parser.Nodes.Structure;

internal readonly partial struct NodeStructure<TSink>
{
    private void VisitStatement(Node node)
    {
        switch (node)
        {
            case SetOperatorNode item:
                sink.Add(item.Left, nameof(item.Left));
                sink.Add(item.Right, nameof(item.Right));
                sink.Add(item.ResultOrderBy, nameof(item.ResultOrderBy));
                sink.Add(item.ResultSkip, nameof(item.ResultSkip));
                sink.Add(item.ResultTake, nameof(item.ResultTake));
                return;
            case BinaryNode item:
                sink.Add(item.Left, nameof(item.Left));
                sink.Add(item.Right, nameof(item.Right));
                return;
            case CteExpressionNode item:
                sink.AddRange(item.InnerExpression, nameof(item.InnerExpression));
                sink.Add(item.OuterExpression, nameof(item.OuterExpression));
                return;
            case CteInnerExpressionNode item:
                sink.Add(item.Value, nameof(item.Value));
                return;
            case SingleSetNode item:
                sink.Add(item.Query, nameof(item.Query));
                return;
            case StatementNode item:
                sink.Add(item.Node, nameof(item.Node));
                return;
            case StatementsArrayNode item:
                sink.AddRange(item.Statements, nameof(item.Statements));
                return;
            case MultiStatementNode item:
                sink.AddRange(item.Nodes, nameof(item.Nodes));
                return;
            case QueryScope item:
                sink.AddRange(item.Statements, nameof(item.Statements));
                return;
            case DescNode item:
                sink.Add(item.From, nameof(item.From));
                sink.Add(item.Column, nameof(item.Column));
                sink.Add(item.Query, nameof(item.Query));
                return;
            case CoupleNode item:
                sink.Add(item.SchemaMethodNode, nameof(item.SchemaMethodNode));
                return;
            case EnumDeclarationNode item:
                sink.AddRange(item.Members, nameof(item.Members));
                return;
            case CreateTransformationTableNode item:
                sink.AddRange(item.Fields, nameof(item.Fields));
                return;
            case TranslatedSetOperatorNode item:
                sink.AddRange(item.CreateTableNodes, nameof(item.CreateTableNodes));
                sink.Add(item.FQuery, nameof(item.FQuery));
                sink.Add(item.SQuery, nameof(item.SQuery));
                return;
            case TranslatedSetTreeNode item:
                sink.AddRange(item.Nodes, nameof(item.Nodes));
                return;
            case RefreshNode item:
                sink.AddRange(item.Nodes, nameof(item.Nodes));
                return;
            case ParameterBlockNode item:
                sink.AddRange(item.Parameters, nameof(item.Parameters));
                return;
            case ParameterDeclarationNode item:
                sink.Add(item.TypeSyntax, nameof(item.TypeSyntax));
                sink.Add(item.DefaultValue, nameof(item.DefaultValue));
                return;
            case ScriptVariableDeclarationNode item:
                sink.Add(item.TypeSyntax, nameof(item.TypeSyntax));
                sink.Add(item.Initializer, nameof(item.Initializer));
                return;
            case StructuralTypeSyntaxNode item:
                for (var i = 0; i < item.Fields.Count; i++)
                {
                    var field = sink.At(nameof(item.Fields), i);
                    field.Add(item.Fields[i].Type, nameof(StructuralTypeFieldSyntax.Type));
                    field.Add(item.Fields[i].DefaultValue, nameof(StructuralTypeFieldSyntax.DefaultValue));
                }
                sink.Add(item.ElementType, nameof(item.ElementType));
                return;
            default:
                VisitQuery(node);
                return;
        }
    }
}
