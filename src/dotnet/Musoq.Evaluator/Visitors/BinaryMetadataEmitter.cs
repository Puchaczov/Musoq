using System.Globalization;
using System.Text;
using Musoq.Evaluator.IR.Planning;

namespace Musoq.Evaluator.Visitors;

internal static class BinaryMetadataEmitter
{
    internal static string Generate(InterpretationFieldReaderPlan reader)
    {
        var type = InterpretationCSharpNames.Identifier(reader.SchemaName);
        var builder = new StringBuilder();
        builder.AppendLine($"internal sealed class {type}");
        builder.AppendLine("{");
        builder.AppendLine("    public int BytesConsumed { get; private set; }");
        builder.AppendLine("    public int BitOffset => 0;");
        builder.AppendLine("    public string? ErrorField { get; private set; }");
        builder.AppendLine("    public bool IsSuccess => ErrorField is null;");
        builder.AppendLine(
            $"    internal {type} {InterpretationFieldReaderPlan.ReadMetadata}(ReadOnlySpan<byte> data)"
        );
        builder.AppendLine("    {");
        builder.AppendLine("        ErrorField = null;");
        builder.AppendLine("        BytesConsumed = 0;");
        foreach (var step in reader.BinaryMetadata)
        {
            var end = step.LengthOffset is int at
                ? $"{step.Offset} + data[{at}]"
                : (step.Offset + step.Size).ToString(CultureInfo.InvariantCulture);
            builder.AppendLine($"        if (data.Length < {end})");
            builder.AppendLine("        {");
            builder.AppendLine(
                $"            ErrorField = \"{InterpretationStringLiterals.EscapeCSharpString(step.Name)}\";"
            );
            builder.AppendLine("            return this;");
            builder.AppendLine("        }");
            builder.AppendLine($"        BytesConsumed = {end};");
        }
        builder.AppendLine("        return this;");
        builder.AppendLine("    }");
        return builder.AppendLine("}").ToString();
    }
}
