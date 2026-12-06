using System.Dynamic;
using Musoq.Evaluator.Exceptions;
using Musoq.Evaluator.Utils.Symbols;
using Musoq.Parser.Nodes;

namespace Musoq.Evaluator.Visitors;

public partial class BuildMetadataAndInferTypesVisitor
{
    public override void Visit(AccessObjectArrayNode node)
    {
        ArgumentNullException.ThrowIfNull(node);
        if (node.IsColumnAccess)
        {
            var tableSymbol = _sourceBinding.CurrentScope.ScopeSymbolTable.GetSymbol<TableSymbol>(
                string.IsNullOrEmpty(node.TableAlias) ? _sourceBinding.Identifier : node.TableAlias
            );

            if (tableSymbol == null)
            {
                if (TryReportUnknownProperty(node.TableAlias ?? _sourceBinding.Identifier, null, node))
                {
                    PushSemanticNode(new IdentifierNode(node.ObjectName, typeof(object), node.SpanOrEmpty()));
                    return;
                }
                var span = node.SpanOrEmpty();
                throw new UnknownPropertyException(node.TableAlias ?? _sourceBinding.Identifier, "unknown", span);
            }

            var columnAccess = _columnPropertyBindingService.TryCreateColumnArrayAccess(
                tableSymbol,
                string.IsNullOrEmpty(node.TableAlias) ? _sourceBinding.Identifier : node.TableAlias,
                node
            );

            if (columnAccess == null)
            {
                if (TryReportUnknownProperty(node.ObjectName, null, node))
                {
                    PushSemanticNode(new IdentifierNode(node.ObjectName, typeof(object), node.SpanOrEmpty()));
                    return;
                }
                var span = node.SpanOrEmpty();
                throw new UnknownPropertyException(node.ObjectName, "unknown", span);
            }

            PushSemanticNode(columnAccess);
            return;
        }

        var parentNode = TraversalFrame.NodeCount > 0 ? PeekSemanticNode("Visit(AccessObjectArrayNode).Parent") : null;
        if (StructuralProjectionBinding.IndexedProperty(parentNode, node) is { } indexed)
        {
            PushSemanticNode(indexed);
            return;
        }
        var parentNodeType = parentNode?.ReturnType;
        var intendedName = InterpretationPropertyBinding.GetIntendedTypeName(parentNode);
        if (
            intendedName is not null
            && ResolveSchemaFieldFromIntendedTypeName(intendedName, node.Name) is { } schemaProperty
            && schemaProperty.ClrType.IsArray
        )
        {
            PushSemanticNode(
                new AccessObjectArrayNode(node.Token, new ExpandoObjectPropertyInfo(node.Name, schemaProperty.ClrType))
            );
            return;
        }

        if (!_columnPropertyBindingService.HasTypedParentForArrayAccess(parentNode))
        {
            var currentTableSymbol = _sourceBinding.CurrentScope.ScopeSymbolTable.GetSymbol<TableSymbol>(
                _sourceBinding.Identifier
            );
            var columnAccessNode = _columnPropertyBindingService.TryCreateCurrentScopeArrayAccess(
                currentTableSymbol,
                node
            );
            if (columnAccessNode != null)
            {
                PushSemanticNode(columnAccessNode);
                return;
            }
            if (TryBindOuterLiteralIndex(node))
                return;
        }

        if (parentNodeType != null && parentNodeType.IsAssignableTo(typeof(IDynamicMetaObjectProvider)))
        {
            var propertyInfo = _columnPropertyBindingService.ResolveDynamicProperty(
                parentNodeType,
                node.Name,
                typeof(object[]),
                typeof(ExpandoObject[])
            );
            PushSemanticNode(new AccessObjectArrayNode(node.Token, propertyInfo));
        }
        else
        {
            var isNotRoot = parentNode is not AccessColumnNode;

            if (isNotRoot && parentNodeType != null)
            {
                var propertyAccess = SemanticColumnPropertyBindingService.TryResolveTypedProperty(
                    parentNodeType,
                    node.Name,
                    out var error
                );

                if (error != null)
                {
                    if (
                        TryReportObjectNotArray(
                            $"Failed to access property '{node.Name}' on object {parentNodeType.Name}: {error.Message}",
                            node
                        )
                    )
                    {
                        PushSemanticNode(new IdentifierNode(node.Name, typeof(object), node.SpanOrEmpty()));
                        return;
                    }
                    var nodeSpan = node.SpanOrEmpty();
                    throw new ObjectIsNotAnArrayException(
                        $"Failed to access property '{node.Name}' on object {parentNodeType.Name}: {error.Message}",
                        nodeSpan
                    );
                }

                if (!_columnPropertyBindingService.CanUseAsArrayOrIndexer(propertyAccess))
                {
                    if (
                        TryReportObjectNotArray(
                            $"Object {parentNodeType.Name} property '{node.Name}' is not an array or indexable type.",
                            node
                        )
                    )
                    {
                        PushSemanticNode(new IdentifierNode(node.Name, typeof(object), node.SpanOrEmpty()));
                        return;
                    }
                    var notArraySpan = node.SpanOrEmpty();
                    throw new ObjectIsNotAnArrayException(
                        $"Object {parentNodeType.Name} property '{node.Name}' is not an array or indexable type.",
                        notArraySpan
                    );
                }

                if (propertyAccess == null)
                {
                    if (TryReportUnknownProperty(node.Name, parentNodeType, node))
                    {
                        PushSemanticNode(new IdentifierNode(node.Name, typeof(object), node.SpanOrEmpty()));
                        return;
                    }
                    var propSpan = node.SpanOrEmpty();
                    throw new UnknownPropertyException(node.Name, parentNodeType.Name, propSpan);
                }

                PushSemanticNode(new AccessObjectArrayNode(node.Token, propertyAccess));

                return;
            }

            if (parentNodeType != null)
            {
                var property = SemanticColumnPropertyBindingService.TryResolveTypedProperty(
                    parentNodeType,
                    node.Name,
                    out var error
                );

                if (error != null)
                {
                    if (
                        TryReportObjectNotArray(
                            $"Failed to access property '{node.Name}' on object {parentNodeType.Name}: {error.Message}",
                            node
                        )
                    )
                    {
                        PushSemanticNode(new IdentifierNode(node.Name, typeof(object), node.SpanOrEmpty()));
                        return;
                    }
                    var exSpan = node.SpanOrEmpty();
                    throw new ObjectIsNotAnArrayException(
                        $"Failed to access property '{node.Name}' on object {parentNodeType.Name}: {error.Message}",
                        exSpan
                    );
                }

                if (!_columnPropertyBindingService.CanUseAsArrayOrIndexer(property))
                {
                    if (TryReportObjectNotArray($"Object {node.Name} is not an array or indexable type.", node))
                    {
                        PushSemanticNode(new IdentifierNode(node.Name, typeof(object), node.SpanOrEmpty()));
                        return;
                    }
                    var naSpan = node.SpanOrEmpty();
                    throw new ObjectIsNotAnArrayException(
                        $"Object {node.Name} is not an array or indexable type.",
                        naSpan
                    );
                }

                if (property == null)
                {
                    if (TryReportUnknownProperty(node.Name, parentNodeType, node))
                    {
                        PushSemanticNode(new IdentifierNode(node.Name, typeof(object), node.SpanOrEmpty()));
                        return;
                    }
                    var propSpan = node.SpanOrEmpty();
                    throw new UnknownPropertyException(node.Name, parentNodeType.Name, propSpan);
                }

                PushSemanticNode(new AccessObjectArrayNode(node.Token, property));
            }
            else
            {
                if (TryReportUnknownProperty(node.ObjectName, null, node))
                {
                    PushSemanticNode(new IdentifierNode(node.ObjectName, typeof(object), node.SpanOrEmpty()));
                    return;
                }
                var objSpan = node.SpanOrEmpty();
                throw new UnknownPropertyException(node.ObjectName, "unknown", objSpan);
            }
        }
    }
}
