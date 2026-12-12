using Musoq.Evaluator.Helpers;

namespace Musoq.Targets.CSharpClr;

internal static class QueryRowMaterializerSyntax
{
    public static string CreateReadExpression(ExecutionQueryRowField field)
    {
        var fieldType = field.FieldType.RequireClrType();
        var sourceReadType = field.SourceReadType.RequireClrType();
        var read = $"reader.Read<{Musoq.Runtime.RuntimeTypeNames.GetCastableType(sourceReadType)}>({field.Slot})";

        return fieldType == sourceReadType
            ? read
            : $"({Musoq.Runtime.RuntimeTypeNames.GetCastableType(fieldType)}){read}";
    }
}
