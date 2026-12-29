using System.Linq;
using System.Text;
using Musoq.Evaluator.IR.Planning;
using Musoq.Parser.Nodes.InterpretationSchema;

namespace Musoq.Evaluator.Visitors;

public partial class InterpreterCodeGenerator
{
    // Only the scalar columns escape this reader. A failed parse returns no
    // row, and every field is assigned again on the next successful read.
    private void AppendScalarRowReader(StringBuilder builder, string type, string schema, BoundTextField[] fields)
    {
        BeginStatusMethod(type);
        _statusNames.UnionWith(fields.Select(field => field.LocalVariableName));
        _statusFailureLabel = "__musoqFailed";
        builder.AppendLine(
            $"internal {type}? {InterpretationFieldReaderPlan.ReadScalarRow}(string? text, global::Musoq.Runtime.QueryRunContext? context)"
        );
        builder.AppendLine("{");
        builder.AppendLine("if (context is not null)");
        builder.AppendLine(
            $"    return global::Musoq.Runtime.TolerantInterpretation.TryParse(this, text, context, \"{InterpretationStringLiterals.EscapeCSharpString(schema)}\");"
        );
        builder.AppendLine("var data = text.AsSpan();");
        builder.AppendLine($"var __parsedValue = ({type})this;");
        builder.AppendLine("ParsePosition = 0;");
        builder.AppendLine($"{InterpretationFieldReaderPlan.OwnTextFlag} = false;");
        var needsLabel = false;
        foreach (var field in fields)
        {
            var property = $"__parsedValue.{field.PropertyName}";
            var parameter = field.Source.PrimaryValue!;
            switch (field.Source.FieldType)
            {
                case TextFieldType.Chars:
                    builder.AppendLine($"if ((uint)({parameter}) > (uint)(data.Length - ParsePosition)) return null;");
                    builder.AppendLine($"{property} = data.Slice(ParsePosition, {parameter}).ToString();");
                    builder.AppendLine($"ParsePosition += {parameter};");
                    break;
                case TextFieldType.Until:
                    var remaining = NextStatusName("__musoqRemaining");
                    var index = NextStatusName("__musoqDelimiter");
                    var delimiter = InterpretationStringLiterals.EscapeCSharpString(parameter);
                    builder.AppendLine($"var {remaining} = data[ParsePosition..];");
                    builder.AppendLine($"var {index} = {remaining}.IndexOf(\"{delimiter}\".AsSpan());");
                    builder.AppendLine($"if ({index} < 0) return null;");
                    builder.AppendLine($"{property} = {remaining}[..{index}].ToString();");
                    builder.AppendLine(
                        System.Globalization.CultureInfo.InvariantCulture,
                        $"ParsePosition += {index} + {parameter.Length};"
                    );
                    break;
                case TextFieldType.Rest:
                    builder.AppendLine($"{property} = data[ParsePosition..].ToString();");
                    builder.AppendLine("ParsePosition = data.Length;");
                    break;
                default:
                    var required = (field.Source.Modifiers & TextFieldModifier.Optional) == 0;
                    if (required && field.Source.FieldType == TextFieldType.Between)
                    {
                        var open = InterpretationStringLiterals.EscapeCSharpString(parameter);
                        builder.AppendLine($"if (!base.LookaheadMatches(data, \"{open}\")) return null;");
                    }
                    needsLabel |= required;
                    builder.AppendLine(GenerateTextFieldReadCode(field.Source, field.LocalVariableName, false));
                    builder.AppendLine($"{property} = {field.LocalVariableName};");
                    break;
            }
        }
        builder.AppendLine("ParsePosition = 0;");
        builder.AppendLine("return __parsedValue;");
        if (needsLabel)
            builder.AppendLine("__musoqFailed: return null;");
        builder.AppendLine("}");
    }
}
