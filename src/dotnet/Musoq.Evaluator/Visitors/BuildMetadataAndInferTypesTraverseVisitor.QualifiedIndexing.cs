using Musoq.Evaluator.Utils.Symbols;
using Musoq.Parser.Nodes;

namespace Musoq.Evaluator.Visitors;

public partial class BuildMetadataAndInferTypesTraverseVisitor
{
    private bool TryVisitQualifiedArray(DotNode node, IdentifierNode identifier)
    {
        if (node.Expression is not AccessObjectArrayNode array)
            return false;

        var table = Scope.ScopeSymbolTable.GetSymbol<TableSymbol>(identifier.Name);
        var column = table?.GetColumnByAliasAndName(identifier.Name, array.ObjectName);
        if (column == null)
            return false;

        var intendedType = column.IntendedTypeName;
        var elementType = intendedType?.EndsWith("[]", StringComparison.Ordinal) == true ? intendedType[..^2] : null;
        var access = new AccessObjectArrayNode(array.Token, column.ColumnType, identifier.Name, elementType);
        access.Accept(Visitor);
        return true;
    }

    private bool TryVisitNamedObjectKey(DotNode node, IdentifierNode identifier)
    {
        if (node.Expression is not AccessObjectKeyNode key)
            return false;

        var table = Scope.ScopeSymbolTable.GetSymbol<TableSymbol>(identifier.Name);
        var column = table?.GetColumnByAliasAndName(identifier.Name, key.ObjectName, key.SpanOrEmpty());
        if (column == null)
            return false;

        var access = new AccessObjectKeyNode(key.Token, column.ColumnType, identifier.Name)
        {
            DestinationKind = key.DestinationKind,
        };
        access.Accept(Visitor);
        return true;
    }
}
