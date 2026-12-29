using System.Linq;
using System.Text;
using Musoq.Evaluator.IR.Planning;
using Musoq.Parser.Nodes.InterpretationSchema;

namespace Musoq.Evaluator.Visitors;

public partial class InterpreterCodeGenerator
{
    // Only the scalar columns escape this reader. A failed parse returns no
    // row, and every field is assigned again on the next successful read.
    private void AppendScalarRowReader(
        StringBuilder builder,
        string type,
        string schema,
        BoundTextField[] fields,
        InterpretationFieldReaderPlan? projection
    )
    {
        BeginStatusMethod(type);
        _statusNames.UnionWith(fields.Select(field => field.LocalVariableName));
        _statusFailureLabel = "__musoqFailed";
        string? values = null;
        if (
            projection is not null
            && fields.Any(field =>
                projection.Demand(field.Name) == InterpretationFieldDemand.Value
                && field.Source.FieldType is TextFieldType.Until or TextFieldType.Chars or TextFieldType.Rest
            )
        )
        {
            _statusNames.UnionWith(fields.Select(field => field.Name));
            _statusNames.Add(schema);
            values = NextStatusName("__musoqSlices");
            builder.AppendLine($"private global::Musoq.Runtime.TextSliceCache {values};");
        }

        void AssignSlice(string property, string slice)
        {
            var value = values is null ? $"{slice}.ToString()" : $"this.{values}.Materialize({slice})";
            builder.AppendLine($"{property} = {value};");
        }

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
            var discard = projection?.Demand(field.Name) == InterpretationFieldDemand.Discard;
            var parameter = field.Source.PrimaryValue!;
            switch (field.Source.FieldType)
            {
                case TextFieldType.Chars:
                    builder.AppendLine($"if ((uint)({parameter}) > (uint)(data.Length - ParsePosition)) return null;");
                    if (!discard)
                        AssignSlice(property, $"data.Slice(ParsePosition, {parameter})");
                    builder.AppendLine($"ParsePosition += {parameter};");
                    break;
                case TextFieldType.Until:
                    var remaining = NextStatusName("__musoqRemaining");
                    var index = NextStatusName("__musoqDelimiter");
                    var delimiter = InterpretationStringLiterals.EscapeCSharpString(parameter);
                    builder.AppendLine($"var {remaining} = data[ParsePosition..];");
                    builder.AppendLine($"var {index} = {remaining}.IndexOf(\"{delimiter}\".AsSpan());");
                    builder.AppendLine($"if ({index} < 0) return null;");
                    if (!discard)
                        AssignSlice(property, $"{remaining}[..{index}]");
                    builder.AppendLine(
                        System.Globalization.CultureInfo.InvariantCulture,
                        $"ParsePosition += {index} + {parameter.Length};"
                    );
                    break;
                case TextFieldType.Rest:
                    if (!discard)
                        AssignSlice(property, "data[ParsePosition..]");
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
                    builder.AppendLine(GenerateTextFieldReadCode(field.Source, field.LocalVariableName, discard));
                    if (!discard)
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
