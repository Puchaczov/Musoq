using System.Text;
using Musoq.Evaluator.IR.Planning;

namespace Musoq.Evaluator.Visitors;

internal static class TextPartialMetadataEmitter
{
    internal static void AppendMembers(StringBuilder builder, string typeName)
    {
        builder.AppendLine("public int BytesConsumed => CharsConsumed;");
        builder.AppendLine("public int BitOffset => 0;");
        builder.AppendLine("public string? ErrorField { get; private set; }");
        builder.AppendLine("public bool IsSuccess => ErrorField is null;");
        builder.AppendLine($"internal {typeName} {InterpretationFieldReaderPlan.ReadMetadata}(string? text)");
        builder.AppendLine("{");
        builder.AppendLine("    ErrorField = null;");
        builder.AppendLine(
            "    var attempt = global::Musoq.Schema.Interpreters.InterpretationStatus.ReadAt(this, text.AsSpan(), 0);"
        );
        builder.AppendLine(
            "    ErrorField = attempt.Succeeded ? null : (attempt.Failure!.FieldName ?? ErrorField ?? \"Unknown\");"
        );
        builder.AppendLine("    return this;");
        builder.AppendLine("}");
    }
}
