using Musoq.Evaluator.Visitors.Helpers.Subqueries;
using Musoq.Parser.Nodes;

namespace Musoq.Evaluator.Visitors;

public partial class BuildMetadataAndInferTypesVisitor
{
    internal void BindSubqueryScope(Action bind) => _semanticState.Subqueries.BindSubqueryScope(bind);

    internal bool TryBindOuterLiteralIndex(IdentifierNode indexed, string? alias = null)
    {
        if (indexed is not (AccessObjectArrayNode or AccessObjectKeyNode))
            return false;
        if (alias is null)
        {
            if (IsCurrentContextColumn(indexed.Name))
                return false;
            alias = _semanticState.Subqueries.ResolveUnqualifiedSubqueryOuterAlias(
                new AccessColumnNode(indexed.Name, string.Empty, indexed.Span)
            );
        }
        if (alias is null || _semanticState.Subqueries.ResolveSubqueryOuterTable(alias) is not { } table)
            return false;

        Node index;
        Type? element;
        if (indexed is AccessObjectArrayNode array)
        {
            index = new IntegerNode(array.Token.Index);
            element = _columnPropertyBindingService.TryCreateColumnArrayAccess(table, alias, array)?.ReturnType;
        }
        else
        {
            var key = (AccessObjectKeyNode)indexed;
            if (key.DestinationKind == AccessObjectKeyNode.Destination.Variable)
            {
                Visit(key);
                return true;
            }
            index = new StringNode(key.Token.Key, key.Span);
            element = _columnPropertyBindingService.TryCreateColumnKeyAccess(table, alias, key)?.ReturnType;
        }

        if (element is null)
        {
            var message = $"Column '{alias}.{indexed.Name}' does not support this index.";
            if (!TryReportNoIndexer(message, indexed))
                throw new Exceptions.ObjectDoesNotImplementIndexerException(message, indexed.SpanOrEmpty());
            PushSemanticNode(new IdentifierNode(indexed.Name, typeof(object), indexed.SpanOrEmpty()));
            return true;
        }

        Visit(new AccessColumnNode(indexed.Name, alias, indexed.Span));
        var receiver = PopSemanticNode();
        PushSemanticNode(new ArrayIndexNode(receiver, index, element).CopySpansFrom(indexed));
        return true;
    }

    public override void Visit(ScalarSubqueryNode node)
    {
        var query = PopSemanticNode();
        var operand = node is SubqueryApplyNode { Operand: not null } ? PopSemanticNode() : null;
        var result = _semanticState.Subqueries.BindResult(
            node,
            query,
            operand,
            (left, right, kind, context) => ValidateBinaryOperatorOperands(left, right, kind, context)
        );
        if (
            result.Kind == SubqueryApplyKind.Scalar
            && TryGetEnumExpressionType(SubqueryBindingScope.GetSubqueryFields(query)[0].Expression, out var descriptor)
        )
            MarkEnumExpression(result, descriptor);
        PushSemanticNode(result);
    }
}
