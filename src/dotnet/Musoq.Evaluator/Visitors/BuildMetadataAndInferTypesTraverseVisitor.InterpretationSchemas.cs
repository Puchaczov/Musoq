using Musoq.Parser.Nodes;

namespace Musoq.Evaluator.Visitors;

public partial class BuildMetadataAndInferTypesTraverseVisitor
{
    private void LoadQueryScope()
    {
        LoadScope("Query");
        Visitor.QueryBegins();
    }

    private void EndQueryScope()
    {
        Visitor.QueryEnds();
    }

    private void LoadScope(string name)
    {
        var newScope = Scope.AddScope(name);
        _scopes.Push(Scope);
        Scope = newScope;

        Visitor.SetScope(newScope);
    }

    private void RestoreScope()
    {
        Scope = _scopes.Pop();
        Visitor.SetScope(Scope);
    }

    private void TraverseSetOperatorWithScope(SetOperatorNode node, QueryNode? chainOutput = null)
    {
        node.Left.Accept(this);
        var bindingVisitor = Visitor as BuildMetadataAndInferTypesVisitor;
        if (node.Right is SetOperatorNode next && bindingVisitor != null)
        {
            // The syntax tree nests on the right, but every subsequent operator consumes
            // a left-associated result with the first operand's column names.
            LoadScope(bindingVisitor.GetSetOperatorName(next));
            TraverseSetOperatorWithScope(next, chainOutput ?? bindingVisitor.GetBoundSetOperand());
        }
        else
            node.Right.Accept(this);

        if (chainOutput != null && bindingVisitor != null)
            bindingVisitor.VisitSetOperationNode(node, bindingVisitor.GetSetOperatorName(node), chainOutput);
        else
            node.Accept(Visitor);

        if (node.ResultOrderBy != null || node.ResultSkip != null || node.ResultTake != null)
        {
            if (bindingVisitor == null)
                throw new InvalidOperationException(
                    "Set result modifiers require the metadata and type inference visitor."
                );
            bindingVisitor.BeginSetResultModifierBinding();
            try
            {
                node.ResultOrderBy?.Accept(this);
                node.ResultSkip?.Accept(this);
                node.ResultTake?.Accept(this);
                bindingVisitor.AttachSetResultModifiers(node);
            }
            finally
            {
                bindingVisitor.EndSetResultModifierBinding();
            }
        }

        RestoreScope();
    }
}
