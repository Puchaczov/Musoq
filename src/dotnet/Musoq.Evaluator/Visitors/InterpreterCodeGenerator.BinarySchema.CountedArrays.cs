using System.Text;
using Musoq.Evaluator.IR.Planning;
using Musoq.Parser.Nodes;
using Musoq.Parser.Nodes.InterpretationSchema;

namespace Musoq.Evaluator.Visitors;

public partial class InterpreterCodeGenerator
{
    private string GenerateArrayReadCode(string localVar, string fieldName, ArrayTypeNode arrayType)
    {
        var count = $"_{localVar}_count";
        var index = $"_{localVar}_i";
        var item = $"_{localVar}_elem";
        var list = $"_{localVar}_list";
        var array = $"_{localVar}_array";
        var type = GetBinaryValueClrTypeName(fieldName, arrayType.ElementType);
        var width = CountedArrayLayout.ElementWidth(arrayType.ElementType, _registry, _currentTypeParameters);
        var builder = new StringBuilder(StatusSizeDeclaration(count, arrayType.SizeExpression));
        var empty = $"System.Array.Empty<{type}>()";
        var listType = $"System.Collections.Generic.List<{type}>";
        // Small literal counts are bounded by the schema, even when a generic or
        // variable-size child prevents proving an exact width from the input.
        if (
            width == 0
            && arrayType.SizeExpression is IntegerNode literal
            && BinaryMetadataField.TrySize(literal, out var length)
            && length <= 32
        )
        {
            AppendGeneratedLine(
                builder,
                $"var {localVar} = {count} == 0 ? {empty} : global::System.GC.AllocateArray<{type}>({count});"
            );
            AppendGeneratedLine(builder, $"for (int {index} = 0; {index} < {count}; {index}++)");
            builder.AppendLine("{");
            builder.Append(Indent(GenerateBinaryValueRead(item, fieldName, arrayType.ElementType), 1));
            AppendGeneratedLine(builder, $"    {localVar}[{index}] = {item};");
            builder.AppendLine("}");
            return builder.ToString();
        }

        if (width > 0)
        {
            // Dividing the available input avoids overflowing count * width on malformed data.
            AppendGeneratedLine(
                builder,
                $"var {array} = {count} == 0 ? {empty} : base.BitOffset == 0 && {count} <= (data.Length - base.ParsePosition) / {width} ? new {type}[{count}] : null;"
            );
            AppendGeneratedLine(builder, $"var {list} = {array} is null ? new {listType}() : null;");
        }
        else
        {
            AppendGeneratedLine(builder, $"var {list} = {count} == 0 ? null : new {listType}();");
        }

        AppendGeneratedLine(builder, $"for (int {index} = 0; {index} < {count}; {index}++)");
        builder.AppendLine("{");
        builder.Append(Indent(GenerateBinaryValueRead(item, fieldName, arrayType.ElementType), 1));
        if (width > 0)
            AppendGeneratedLine(
                builder,
                $"    if ({array} is not null) {array}[{index}] = {item}; else {list}!.Add({item});"
            );
        else
            AppendGeneratedLine(builder, $"    {list}!.Add({item});");
        builder.AppendLine("}");
        var result = width > 0 ? $"{array} ?? {list}!.ToArray()" : $"{list}?.ToArray() ?? {empty}";
        AppendGeneratedLine(builder, $"var {localVar} = {result};");
        return builder.ToString();
    }
}
