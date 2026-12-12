using Musoq.Evaluator.Exceptions;
using Musoq.Evaluator.Helpers;
using Musoq.Parser.Diagnostics;
using Musoq.Parser.Nodes;

namespace Musoq.Evaluator.Visitors;

public partial class BuildMetadataAndInferTypesVisitor
{
    internal bool TryBindUnsupportedIndex(ArrayIndexNode node)
    {
        var array = PeekSemanticNode("ArrayIndex.Receiver");
        if (
            StructuralProjectionBinding.IndexedElementType(array.ReturnType) is not null
            || GetLiteralKeyValueType(array.ReturnType, node.Index) is not null
        )
            return false;

        var code = DiagnosticCode.MQ3018_NoIndexer;
        var message = $"Expression '{node.Array}' requires a collection and an integer index.";
        if (array.ReturnType?.IsAssignableTo(typeof(System.Collections.IDictionary)) == true)
        {
            code = DiagnosticCode.MQ3096_UnsupportedVariableKeyAccess;
            message = "Variable key access is not supported.";
        }
        else if (node.Array is DotNode { Expression: IdentifierNode property } && node.Index is IdentifierNode key)
        {
            code = DiagnosticCode.MQ3028_UnknownProperty;
            message = $"Unknown property '{property.Name}[{key.Name}]' on '{array.ReturnType?.Name}'.";
        }
        if (DiagnosticContext == null)
            throw new ConstructionNotYetSupported(message, code, node.SpanOrEmpty());
        DiagnosticContext.ReportError(code, message, node);
        PopSemanticNode("ArrayIndex.UnsupportedReceiver");
        PushSemanticNode(new ArrayIndexNode(array, node.Index).CopySpansFrom(node));
        return true;
    }

    public override void Visit(ArrayIndexNode node)
    {
        var index = PopSemanticNode("Visit(ArrayIndexNode).Index");
        var array = PopSemanticNode("Visit(ArrayIndexNode).Array");
        var elementType = StructuralProjectionBinding.IndexedElementType(array.ReturnType);
        if (elementType != null && index.ReturnType != typeof(int))
            ValidateIndexType(index, node.Index);
        elementType ??= GetLiteralKeyValueType(array.ReturnType, index);
        if (elementType == null)
        {
            var message = $"Expression '{array}' requires a collection and an integer index.";
            if (!TryReportNoIndexer(message, node))
                throw new ObjectDoesNotImplementIndexerException(message, node.SpanOrEmpty());

            PushSemanticNode(new ArrayIndexNode(array, index).CopySpansFrom(node));
            return;
        }

        PushSemanticNode(new ArrayIndexNode(array, index, elementType).CopySpansFrom(node));
    }

    private void ValidateIndexType(Node index, Node source)
    {
        if (DiagnosticContext?.HasErrors == true && DiagnosticRecovery.HasErrorsWithin(DiagnosticContext, source))
            return;

        var actualType = index.ReturnType ?? typeof(object);
        var displayType =
            actualType is NullNode.NullType ? "null" : Musoq.Runtime.RuntimeTypeNames.GetCastableType(actualType);
        var location = source.HasSpan ? source : index;
        if (TryReportTypeMismatch($"The index expression requires int, but received {displayType}.", location))
            return;

        throw new TypeMismatchException(typeof(int), actualType, location.SpanOrEmpty());
    }

    private static Type? GetLiteralKeyValueType(Type? type, Node index) =>
        type is not null
        && index is ConstantValueNode { ObjValue: string }
        && SemanticColumnPropertyBindingService.GetStringDictionaryValueType(type) is { } valueType
            ? PrimitiveTypeResolver.MakeNullable(valueType)
            : null;
}
