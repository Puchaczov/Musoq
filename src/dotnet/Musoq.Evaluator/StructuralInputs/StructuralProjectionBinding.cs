using Musoq.Evaluator.Exceptions;
using Musoq.Evaluator.Visitors;
using Musoq.Parser.Nodes;
using Musoq.Schema.StructuralInputs;

namespace Musoq.Evaluator;

internal static class StructuralProjectionBinding
{
    internal static StructuralPropertyValueNode? Property(Node? root, string name)
    {
        if (root is null || StructuralProjectionColumns.Describe(root) is not { Kind: StructuralTypeKind.Record } shape)
            return null;
        for (var index = 0; index < shape.Fields.Count; index++)
            if (string.Equals(shape.Fields[index].Name, name, StringComparison.OrdinalIgnoreCase))
                return new StructuralPropertyValueNode(name, shape.Fields[index].Type, index);
        throw new UnknownPropertyException(name, "native structural record", root.SpanOrEmpty());
    }

    internal static Type? IndexedElementType(Type? type) =>
        type == typeof(string) ? typeof(char)
        : type?.IsArray == true ? type.GetElementType()
        : null;

    internal static Node? IndexedProperty(Node? root, AccessObjectArrayNode node)
    {
        if (Property(root, node.ObjectName) is not { } member || IndexedElementType(member.ReturnType) is not { } type)
            return null;

        return new ArrayIndexNode(member, new IntegerNode(node.Token.Index, node.Span), type).CopySpansFrom(node);
    }

    internal static Node? Dot(Node root, Node expression, DotNode original)
    {
        if (expression is ArrayIndexNode { Array: StructuralPropertyValueNode member } indexed)
        {
            var receiver = new DotNode(root, member, original.IsTheMostInner, string.Empty, member.ReturnType);
            return new ArrayIndexNode(receiver, indexed.Index, indexed.ReturnType).CopySpansFrom(original);
        }
        return expression is IdentifierNode identifier && Property(root, identifier.Name) is { } property
            ? new DotNode(root, property, original.IsTheMostInner, string.Empty, property.ReturnType)
            : null;
    }

    internal static PropertyValueNode CloneProperty(PropertyValueNode node) =>
        node is StructuralPropertyValueNode structural
            ? new StructuralPropertyValueNode(node.Name, structural.Shape, structural.Index)
            : new PropertyValueNode(node.Name, node.PropertyInfo);
}
