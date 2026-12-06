using System.Collections.Generic;
using System.Dynamic;
using System.Linq;
using System.Reflection;
using Musoq.Evaluator.Utils.Symbols;
using Musoq.Parser;
using Musoq.Parser.Nodes;
using Musoq.Plugins.Attributes;
using Musoq.Schema;
using Musoq.Schema.DataSources;
using static Musoq.Evaluator.Visitors.BuildMetadataAndInferTypesVisitorUtilities;

namespace Musoq.Evaluator.Visitors;

internal sealed class SemanticColumnPropertyBindingService(
    SourceBindingState sourceBinding,
    ResultShapeState resultShape,
    Action<AccessObjectArrayNode, ISchemaColumn>? registerArrayElement = null
)
{
    public SemanticIdentifierBinding ResolveIdentifier(
        TableSymbol tableSymbol,
        string identifierName,
        TextSpan? span = null
    )
    {
        if (!string.IsNullOrEmpty(sourceBinding.Identifier) && !tableSymbol.ContainsAlias(sourceBinding.Identifier))
            return SemanticIdentifierBinding.ForUnknownAlias(sourceBinding.Identifier, tableSymbol.CompoundTables);

        ISchemaColumn? column;
        try
        {
            column = tableSymbol.GetColumnByAliasAndName(sourceBinding.Identifier, identifierName, span);
        }
        catch (KeyNotFoundException)
        {
            return SemanticIdentifierBinding.ForUnknownAlias(sourceBinding.Identifier, tableSymbol.CompoundTables);
        }

        if (column != null)
            return SemanticIdentifierBinding.ForColumn(column, string.Empty);

        if (tableSymbol.IsCompoundTable)
        {
            var (_, table, sourceAlias) = tableSymbol.GetTableByColumnName(identifierName, span);
            if (table != null && sourceAlias != null)
            {
                var singleColumn = table.GetColumnsByName(identifierName)[0];
                return SemanticIdentifierBinding.ForColumn(singleColumn, sourceAlias);
            }

            if (
                identifierName != sourceBinding.Identifier
                && TryResolveSingleColumnAlias(tableSymbol, identifierName, out var aliasBinding)
            )
            {
                return aliasBinding;
            }
        }

        if (identifierName == sourceBinding.Identifier)
            return SemanticIdentifierBinding.ForIdentifier();

        return SemanticIdentifierBinding.ForUnknown(tableSymbol.GetColumns());
    }

    public ExpandoObjectPropertyInfo ResolveDynamicProperty(
        Type parentType,
        string propertyName,
        Type mostInnerIdentifierType,
        Type fallbackType
    )
    {
        foreach (var typeHint in GetCachedTypeHintAttributes(parentType))
        {
            if (typeHint.Name == propertyName)
                return new ExpandoObjectPropertyInfo(propertyName, typeHint.Type);
        }

        var defaultTypeHint = parentType.GetCustomAttribute<DynamicObjectPropertyDefaultTypeHintAttribute>();
        if (defaultTypeHint != null)
            return new ExpandoObjectPropertyInfo(propertyName, defaultTypeHint.Type);

        Type type;
        try
        {
            type =
                parentType.GetProperty(propertyName)?.PropertyType
                ?? ResolveDynamicFallback(propertyName, mostInnerIdentifierType, fallbackType);
        }
        catch (Exception ex) when (ex is AmbiguousMatchException or ArgumentException)
        {
            type = ResolveDynamicFallback(propertyName, mostInnerIdentifierType, fallbackType);
        }

        return new ExpandoObjectPropertyInfo(propertyName, type);
    }

    public static PropertyInfo? TryResolveTypedProperty(Type parentType, string propertyName, out Exception? error)
    {
        try
        {
            error = null;
            var property = parentType.GetProperty(propertyName);
            if (property is not null)
                return property;
            return GetStringDictionaryValueType(parentType) is { } valueType
                ? new ExpandoObjectPropertyInfo(propertyName, valueType)
                : null;
        }
        catch (Exception ex) when (ex is AmbiguousMatchException or ArgumentException)
        {
            error = ex;
            return null;
        }
    }

    internal static Type? GetStringDictionaryValueType(Type type)
    {
        foreach (var contract in type.GetInterfaces().Prepend(type))
        {
            if (!contract.IsGenericType)
                continue;
            var definition = contract.GetGenericTypeDefinition();
            if (definition != typeof(IReadOnlyDictionary<,>) && definition != typeof(IDictionary<,>))
                continue;
            var arguments = contract.GetGenericArguments();
            if (arguments[0] == typeof(string) && ConcreteValueShape.FindUnresolvedValueType(arguments[1]) is null)
                return arguments[1];
        }
        return null;
    }

    public bool HasTypedParentForArrayAccess(Node? parentNode)
    {
        var parentType = parentNode?.ReturnType;
        return parentNode != null
            && parentType != null
            && !parentType.IsAssignableTo(typeof(IDynamicMetaObjectProvider))
            && !IsRowSourceType(parentType)
            && !IsPrimitiveType(parentType);
    }

    public bool CanUseAsArrayOrIndexer(PropertyInfo? propertyInfo)
    {
        return propertyInfo?.PropertyType.IsArray == true || HasIndexer(propertyInfo?.PropertyType);
    }

    public bool CanUseAsIndexer(PropertyInfo? propertyInfo)
    {
        return HasIndexer(propertyInfo?.PropertyType);
    }

    public AccessObjectArrayNode? TryCreateColumnArrayAccess(
        TableSymbol? tableSymbol,
        string alias,
        AccessObjectArrayNode node,
        string? resultTableAlias = null
    )
    {
        var column = tableSymbol?.GetColumnByAliasAndName(alias, node.ObjectName);
        if (column == null || !IsIndexableType(column.ColumnType))
            return null;

        return CreateColumnArrayAccess(node, column, resultTableAlias ?? node.TableAlias ?? alias);
    }

    public AccessObjectArrayNode? TryCreateCurrentScopeArrayAccess(TableSymbol? tableSymbol, AccessObjectArrayNode node)
    {
        var column = tableSymbol?.GetColumnByAliasAndName(sourceBinding.Identifier, node.ObjectName);
        if (column == null || !IsIndexableType(column.ColumnType))
            return null;

        return CreateColumnArrayAccess(node, column, sourceBinding.Identifier);
    }

    public AccessObjectKeyNode? TryCreateColumnKeyAccess(
        TableSymbol? tableSymbol,
        string alias,
        AccessObjectKeyNode node
    )
    {
        var column = tableSymbol?.GetColumnByAliasAndName(alias, node.ObjectName, node.SpanOrEmpty());
        if (column == null)
            return null;

        var access = new AccessObjectKeyNode(node.Token, column.ColumnType, alias)
        {
            DestinationKind = node.DestinationKind,
        };
        if (access.ReturnType == null)
            return null;

        return access;
    }

    public DotNode CreateObjectBackedDotNode(Node root, Node expression, DotNode original)
    {
        var expressionNode = expression is IdentifierNode identNode
            ? new PropertyValueNode(identNode.Name, new ExpandoObjectPropertyInfo(identNode.Name, typeof(object)))
            : expression;

        return new DotNode(root, expressionNode, original.IsTheMostInner, string.Empty, expressionNode.ReturnType);
    }

    private AccessObjectArrayNode CreateColumnArrayAccess(
        AccessObjectArrayNode node,
        ISchemaColumn column,
        string? tableAlias
    )
    {
        var elementIntendedTypeName = GetArrayElementIntendedTypeName(column.IntendedTypeName);
        var result = new AccessObjectArrayNode(node.Token, column.ColumnType, tableAlias, elementIntendedTypeName);
        registerArrayElement?.Invoke(result, column);
        return result;
    }

    private bool TryResolveSingleColumnAlias(
        TableSymbol tableSymbol,
        string identifierName,
        out SemanticIdentifierBinding binding
    )
    {
        binding = default;
        if (!tableSymbol.ContainsAlias(identifierName))
            return false;

        if (!tableSymbol.TryGetColumns(identifierName, out var aliasColumns))
            return false;

        if (aliasColumns is not { Length: 1 })
            return false;

        binding = SemanticIdentifierBinding.ForColumn(aliasColumns[0], identifierName);
        return true;
    }

    private Type ResolveDynamicFallback(string propertyName, Type mostInnerIdentifierType, Type fallbackType)
    {
        return resultShape.TheMostInnerIdentifier?.Name == propertyName ? mostInnerIdentifierType : fallbackType;
    }

    private static bool IsRowSourceType(Type? type)
    {
        while (type != null)
        {
            if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(RowSource<>))
                return true;

            type = type.BaseType;
        }

        return false;
    }
}

internal readonly record struct SemanticIdentifierBinding(
    SemanticIdentifierBindingKind Kind,
    ISchemaColumn? Column,
    string? SourceAlias,
    ISchemaColumn[] AvailableColumns,
    string? UnknownAlias,
    string[] AvailableAliases
)
{
    public static SemanticIdentifierBinding ForColumn(ISchemaColumn column, string sourceAlias)
    {
        return new SemanticIdentifierBinding(SemanticIdentifierBindingKind.Column, column, sourceAlias, [], null, []);
    }

    public static SemanticIdentifierBinding ForIdentifier()
    {
        return new SemanticIdentifierBinding(SemanticIdentifierBindingKind.Identifier, null, null, [], null, []);
    }

    public static SemanticIdentifierBinding ForUnknown(ISchemaColumn[] availableColumns)
    {
        return new SemanticIdentifierBinding(
            SemanticIdentifierBindingKind.Unknown,
            null,
            null,
            availableColumns,
            null,
            []
        );
    }

    public static SemanticIdentifierBinding ForUnknownAlias(string alias, string[] availableAliases)
    {
        return new SemanticIdentifierBinding(
            SemanticIdentifierBindingKind.UnknownAlias,
            null,
            null,
            [],
            alias,
            availableAliases
        );
    }
}

internal enum SemanticIdentifierBindingKind
{
    Unknown,
    UnknownAlias,
    Identifier,
    Column,
}
