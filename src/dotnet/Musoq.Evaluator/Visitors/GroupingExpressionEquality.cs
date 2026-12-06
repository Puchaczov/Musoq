using Musoq.Parser.Nodes;

namespace Musoq.Evaluator.Visitors;

internal static class GroupingExpressionEquality
{
    internal static bool Matches(Node left, Node right) =>
        string.Equals(left.ToString(), right.ToString(), StringComparison.OrdinalIgnoreCase)
        && HasSameStructureAndValues(left, right);

    internal static bool HasSameStructureAndValues(Node left, Node right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left.GetType() != right.GetType() || CaseSensitiveValue(left) != CaseSensitiveValue(right))
            return false;

        if (left is AccessColumnNode a && right is AccessColumnNode b)
            return string.Equals(a.Name, b.Name, StringComparison.OrdinalIgnoreCase)
                && string.Equals(a.Alias, b.Alias, StringComparison.OrdinalIgnoreCase);

        using var leftChildren = ParserNodeChildTraversal.EnumerateChildren(left).GetEnumerator();
        using var rightChildren = ParserNodeChildTraversal.EnumerateChildren(right).GetEnumerator();
        while (leftChildren.MoveNext())
        {
            if (!rightChildren.MoveNext() || !HasSameStructureAndValues(leftChildren.Current, rightChildren.Current))
                return false;
        }
        return !rightChildren.MoveNext();
    }

    private static string? CaseSensitiveValue(Node expression) =>
        expression switch
        {
            ConstantValueNode { ObjValue: string value } => value,
            AccessObjectKeyNode { DestinationKind: AccessObjectKeyNode.Destination.Constant } key => key.Token.Key,
            ParameterReferenceNode parameter => parameter.Name,
            ScriptVariableReferenceNode variable => variable.Name,
            _ => null,
        };
}
