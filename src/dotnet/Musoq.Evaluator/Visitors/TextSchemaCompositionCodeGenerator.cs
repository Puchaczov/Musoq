using System.Globalization;
using System.Linq;
using System.Text;
using Musoq.Parser.Nodes.InterpretationSchema;

namespace Musoq.Evaluator.Visitors;

public partial class InterpreterCodeGenerator
{
    private string GenerateSchemaReferenceCode(TextFieldDefinitionNode field, string localVar, bool isDiscard)
    {
        var schemaName =
            field.PrimaryValue
            ?? throw new InvalidOperationException("Text schema reference field must specify a schema name");
        var child = RequireTextSchema(field, schemaName);
        var width = FixedTextWidth(child);

        var variableName = localVar == "_" ? $"discard{_discardCounter++}" : localVar.TrimStart('_');
        var interpreterVar = $"_interp_{variableName}";
        var resultVar = $"_result_{variableName}";

        var builder = new StringBuilder();
        var typeName = EscapeCSharpIdentifier(schemaName);
        if (width > 0)
        {
            if (!isDiscard)
                builder.AppendLine($"{typeName} {localVar};");
            builder.AppendLine(FixedTextRangeCheck(width));
            builder.AppendLine("{");
            if (!isDiscard)
            {
                builder.AppendLine($"    {localVar} = new {typeName}();");
                var offset = 0;
                foreach (var member in child.Fields)
                {
                    var length = int.Parse(member.PrimaryValue!, CultureInfo.InvariantCulture);
                    if (!member.IsDiscard)
                        builder.AppendLine(
                            CultureInfo.InvariantCulture,
                            $"    {localVar}.{EscapeCSharpIdentifier(member.Name)} = data.Slice(ParsePosition + {offset}, {length}).ToString();"
                        );
                    offset += length;
                }
            }
            builder.AppendLine(CultureInfo.InvariantCulture, $"    ParsePosition += {width};");
            builder.AppendLine("}");
            builder.AppendLine("else");
            builder.AppendLine("{");
        }
        builder.AppendLine(
            System.Globalization.CultureInfo.InvariantCulture,
            $"var {interpreterVar} = new {EscapeCSharpIdentifier(schemaName)}();"
        );
        builder.Append(
            StatusRead(
                resultVar,
                $"base.ParseNestedStatus({interpreterVar}, ref {_textInputName}, \"{InterpretationStringLiterals.EscapeCSharpString(GetTextFieldDiagnosticName(field))}\")"
            )
        );

        if (isDiscard)
            builder.AppendLine(System.Globalization.CultureInfo.InvariantCulture, $"_ = {resultVar};");
        else
            builder.AppendLine($"{(width > 0 ? "" : "var ")}{localVar} = {resultVar};");
        if (width > 0)
            builder.AppendLine("}");

        return builder.ToString();
    }

    // A sequence of unmodified fixed-width reads cannot fail when the whole
    // range is present. For short input the status reader owns the exact field
    // path, cursor and error. Unknown widths and modifiers also stay there.
    private static int FixedTextWidth(TextSchemaNode child)
    {
        if (!string.IsNullOrEmpty(child.Extends))
            return 0;
        var width = 0;
        foreach (var member in child.Fields)
        {
            if (
                member.FieldType != TextFieldType.Chars
                || member.Modifiers != TextFieldModifier.None
                || !int.TryParse(member.PrimaryValue, NumberStyles.None, CultureInfo.InvariantCulture, out var length)
                || length <= 0
                || length > int.MaxValue - width
            )
                return 0;
            width += length;
        }
        return width;
    }

    private static string FixedTextRangeCheck(int width) =>
        FormattableString.Invariant(
            $"if ((uint)ParsePosition <= (uint)data.Length && {width} <= data.Length - ParsePosition)"
        );

    private TextSchemaNode RequireTextSchema(
        TextFieldDefinitionNode field,
        string schemaName,
        string context = "schema reference"
    )
    {
        var registration = _registry.Schemas.FirstOrDefault(s =>
            string.Equals(s.Name, schemaName, StringComparison.OrdinalIgnoreCase)
        );
        if (registration?.Node is TextSchemaNode textNode)
            return textNode;

        throw new InvalidOperationException(
            $"Text {context} field '{field.Name}' references '{schemaName}', which is not a registered text schema."
        );
    }
}
