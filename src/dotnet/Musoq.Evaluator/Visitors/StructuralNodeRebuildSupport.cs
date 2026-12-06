using System.Linq;
using Musoq.Parser.Nodes;

namespace Musoq.Evaluator.Visitors;

internal static class StructuralNodeRebuildSupport
{
    public static CteInnerExpressionNode RebuildCte(CteInnerExpressionNode node, Node body) =>
        new(body, node.Name, node.Columns, node.IsRecursiveDefinition) { NameSpan = node.NameSpan };

    public static ParameterDeclarationNode RebuildParameter(ParameterDeclarationNode node, Node? defaultValue)
    {
        return node.TypeSyntax is { } typeSyntax
            ? new ParameterDeclarationNode(node.Name, typeSyntax, defaultValue, node.Span)
            : new ParameterDeclarationNode(node.Name, node.TypeName, node.IsNullable, defaultValue, node.Span);
    }

    public static ScriptVariableDeclarationNode RebuildScriptVariable(
        ScriptVariableDeclarationNode node,
        Node initializer
    )
    {
        if (node.IsInferred)
            return new ScriptVariableDeclarationNode(node.Name, initializer, node.Span) { NameSpan = node.NameSpan };

        if (node.TypeSyntax is { } typeSyntax)
            return new ScriptVariableDeclarationNode(node.Name, typeSyntax, initializer, node.Span)
            {
                NameSpan = node.NameSpan,
            };

        return new ScriptVariableDeclarationNode(node.Name, node.TypeName, node.IsNullable, initializer, node.Span)
        {
            NameSpan = node.NameSpan,
        };
    }

    public static ArgsListNode Rebuild(ArgsListNode node, Node[] arguments, bool bindArrayType = false)
    {
        ArgumentNullException.ThrowIfNull(node);
        ArgumentNullException.ThrowIfNull(arguments);

        if (node is ArrayLiteralNode array)
        {
            var type = array.ReturnType;
            if (bindArrayType && type is null)
            {
                var element = StructuralArrayTypeInference.ElementType(arguments);
                if (element != typeof(object))
                    type = element.MakeArrayType();
            }
            return new ArrayLiteralNode(arguments, node.Span, type);
        }

        if (node is RecordLiteralNode record)
        {
            var fields = record
                .Fields.Select(
                    (field, index) => new RecordFieldNode(field.Name, arguments[index], field.NameSpan, field.Span)
                )
                .ToArray();
            return new RecordLiteralNode(fields, node.Span);
        }

        return new ArgsListNode(arguments, node.ArgumentNames, node.Span);
    }
}
