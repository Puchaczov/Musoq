using System.Linq;
using System.Text;

namespace Musoq.Abstractions.Diagnostics;

/// <summary>
///     Formats <see cref="MusoqErrorEnvelope" /> instances for display in CLI text or JSON form.
/// </summary>
public static class MusoqErrorEnvelopeFormatter
{
    /// <summary>
    ///     Formats an envelope in the spec-defined text format:
    ///     <code>
    ///     MQ3022 [error] [bind]
    ///     Message: ...
    ///     At: line L, column C
    ///     Snippet:
    ///       ...
    ///     Why: ...
    ///     Try:
    ///       1) ...
    ///     Docs: ...
    ///     Details: ...
    ///     </code>
    /// </summary>
    public static string FormatText(MusoqErrorEnvelope envelope)
    {
        ArgumentNullException.ThrowIfNull(envelope);
        var sb = new StringBuilder();

        var severity = envelope.Severity switch
        {
            DiagnosticSeverity.Error => "error",
            DiagnosticSeverity.Warning => "warning",
            DiagnosticSeverity.Info => "info",
            DiagnosticSeverity.Hint => "hint",
            _ => "error",
        };

        var phase = DiagnosticPhaseMapping.ToDisplayString(envelope.Phase);

        sb.AppendLine(
            System.Globalization.CultureInfo.InvariantCulture,
            $"{envelope.CodeString} [{severity}] [{phase}]"
        );
        sb.AppendLine(
            System.Globalization.CultureInfo.InvariantCulture,
            $"Message: {DiagnosticSafety.SanitizeForDisplay(envelope.Message)}"
        );

        if (envelope is { Line: not null, Column: not null })
            sb.AppendLine(
                System.Globalization.CultureInfo.InvariantCulture,
                $"At: line {envelope.Line.Value}, column {envelope.Column.Value}"
            );
        else if (envelope.Line.HasValue)
            sb.AppendLine(System.Globalization.CultureInfo.InvariantCulture, $"At: line {envelope.Line.Value}");
        else
            sb.AppendLine("At: runtime");

        if (envelope.SourceKind != DiagnosticSourceKind.Query)
            sb.AppendLine(
                System.Globalization.CultureInfo.InvariantCulture,
                $"Source: {FormatSourceKind(envelope.SourceKind)}"
            );

        if (envelope.Offset.HasValue)
        {
            sb.AppendLine(
                System.Globalization.CultureInfo.InvariantCulture,
                $"Span: offset {envelope.Offset.Value}, length {envelope.Length ?? 0}"
            );
        }

        if (!string.IsNullOrEmpty(envelope.Snippet))
        {
            sb.AppendLine("Snippet:");
            foreach (var line in envelope.Snippet.Split('\n'))
                sb.AppendLine(
                    System.Globalization.CultureInfo.InvariantCulture,
                    $"  {DiagnosticSafety.SanitizeForDisplay(line.TrimEnd('\r'))}"
                );
        }

        if (!string.IsNullOrEmpty(envelope.Explanation))
            sb.AppendLine(
                System.Globalization.CultureInfo.InvariantCulture,
                $"Why: {DiagnosticSafety.SanitizeForDisplay(envelope.Explanation)}"
            );

        if (envelope.SuggestedFixes.Count > 0)
        {
            sb.AppendLine("Try:");
            for (var i = 0; i < envelope.SuggestedFixes.Count; i++)
                sb.AppendLine(
                    System.Globalization.CultureInfo.InvariantCulture,
                    $"  {i + 1}) {DiagnosticSafety.SanitizeForDisplay(envelope.SuggestedFixes[i])}"
                );
        }

        if (envelope.Arguments.Count > 0)
        {
            sb.AppendLine("Facts:");
            foreach (var argument in envelope.Arguments.OrderBy(static pair => pair.Key, StringComparer.Ordinal))
                sb.AppendLine(
                    System.Globalization.CultureInfo.InvariantCulture,
                    $"  {DiagnosticSafety.SanitizeForDisplay(argument.Key)}: {DiagnosticSafety.SanitizeForDisplay(argument.Value)}"
                );
        }

        if (envelope.RelatedLocations.Count > 0)
        {
            sb.AppendLine("Related:");
            foreach (var related in envelope.RelatedLocations)
            {
                var message = string.IsNullOrEmpty(related.Message)
                    ? string.Empty
                    : $": {DiagnosticSafety.SanitizeForDisplay(related.Message)}";
                sb.AppendLine(
                    System.Globalization.CultureInfo.InvariantCulture,
                    $"  {DiagnosticSafety.SanitizeForDisplay(related.Location.ToString())}{message}"
                );
            }
        }

        if (envelope.Actions.Count > 0)
        {
            sb.AppendLine("Actions:");
            foreach (var action in envelope.Actions)
                sb.AppendLine(
                    System.Globalization.CultureInfo.InvariantCulture,
                    $"  {FormatActionKind(action.Kind)}: {DiagnosticSafety.SanitizeForDisplay(action.Title)}"
                );
        }

        if (!string.IsNullOrEmpty(envelope.DocsReference))
            sb.AppendLine(
                System.Globalization.CultureInfo.InvariantCulture,
                $"Docs: {DiagnosticSafety.SanitizeForDisplay(envelope.DocsReference)}"
            );

        if (!string.IsNullOrEmpty(envelope.Details))
        {
            sb.AppendLine(
                System.Globalization.CultureInfo.InvariantCulture,
                $"Details (Trusted verbose; may contain sensitive data): {DiagnosticSafety.SanitizeForDisplay(envelope.Details)}"
            );
        }

        return sb.ToString().TrimEnd('\r', '\n');
    }

    /// <summary>
    ///     Formats an envelope as JSON for IDE/server integrations.
    /// </summary>
    public static string FormatJson(MusoqErrorEnvelope envelope)
    {
        ArgumentNullException.ThrowIfNull(envelope);
        var sb = new StringBuilder();
        sb.Append('{');

        sb.Append(System.Globalization.CultureInfo.InvariantCulture, $"\"code\":\"{envelope.CodeString}\"");

        var severity = envelope.Severity switch
        {
            DiagnosticSeverity.Error => "error",
            DiagnosticSeverity.Warning => "warning",
            DiagnosticSeverity.Info => "info",
            DiagnosticSeverity.Hint => "hint",
            _ => "error",
        };
        sb.Append(System.Globalization.CultureInfo.InvariantCulture, $",\"severity\":\"{EscapeJson(severity)}\"");

        var phase = DiagnosticPhaseMapping.ToDisplayString(envelope.Phase);
        sb.Append(System.Globalization.CultureInfo.InvariantCulture, $",\"phase\":\"{EscapeJson(phase)}\"");

        sb.Append(
            System.Globalization.CultureInfo.InvariantCulture,
            $",\"message\":\"{EscapeJson(DiagnosticSafety.SanitizeForJson(envelope.Message, envelope.SourceKind))}\""
        );

        sb.Append(
            System.Globalization.CultureInfo.InvariantCulture,
            $",\"source\":\"{EscapeJson(FormatSourceKind(envelope.SourceKind))}\""
        );

        if (
            envelope.Line.HasValue
            || envelope.Column.HasValue
            || envelope.Length.HasValue
            || envelope.Offset.HasValue
            || envelope.EndOffset.HasValue
            || envelope.EndLine.HasValue
            || envelope.EndColumn.HasValue
        )
        {
            sb.Append(",\"location\":{");
            var first = true;
            if (envelope.Line.HasValue)
            {
                sb.Append(System.Globalization.CultureInfo.InvariantCulture, $"\"line\":{envelope.Line.Value}");
                first = false;
            }

            if (envelope.Column.HasValue)
            {
                if (!first)
                    sb.Append(',');
                sb.Append(System.Globalization.CultureInfo.InvariantCulture, $"\"column\":{envelope.Column.Value}");
                first = false;
            }

            if (envelope.Length.HasValue)
            {
                if (!first)
                    sb.Append(',');
                sb.Append(System.Globalization.CultureInfo.InvariantCulture, $"\"length\":{envelope.Length.Value}");
                first = false;
            }

            if (envelope.Offset.HasValue)
            {
                if (!first)
                    sb.Append(',');
                sb.Append(System.Globalization.CultureInfo.InvariantCulture, $"\"offset\":{envelope.Offset.Value}");
                first = false;
            }

            if (envelope.EndOffset.HasValue)
            {
                if (!first)
                    sb.Append(',');
                sb.Append(
                    System.Globalization.CultureInfo.InvariantCulture,
                    $"\"endOffset\":{envelope.EndOffset.Value}"
                );
                first = false;
            }

            if (envelope.EndLine.HasValue)
            {
                if (!first)
                    sb.Append(',');
                sb.Append(System.Globalization.CultureInfo.InvariantCulture, $"\"endLine\":{envelope.EndLine.Value}");
                first = false;
            }

            if (envelope.EndColumn.HasValue)
            {
                if (!first)
                    sb.Append(',');
                sb.Append(
                    System.Globalization.CultureInfo.InvariantCulture,
                    $"\"endColumn\":{envelope.EndColumn.Value}"
                );
            }

            sb.Append('}');
        }

        if (envelope.InputLocation != null)
        {
            sb.Append(",\"inputLocation\":{");
            var first = true;
            AppendInputPosition(sb, "line", envelope.InputLocation.Line, ref first);
            AppendInputPosition(sb, "column", envelope.InputLocation.Column, ref first);
            AppendInputPosition(sb, "byteOffset", envelope.InputLocation.ByteOffset, ref first);
            AppendInputPosition(sb, "characterOffset", envelope.InputLocation.CharacterOffset, ref first);
            AppendInputPosition(sb, "bytePositionInLine", envelope.InputLocation.BytePositionInLine, ref first);
            sb.Append('}');
        }

        if (!string.IsNullOrEmpty(envelope.Explanation))
            sb.Append(
                System.Globalization.CultureInfo.InvariantCulture,
                $",\"why\":\"{EscapeJson(DiagnosticSafety.SanitizeForJson(envelope.Explanation, envelope.SourceKind))}\""
            );

        if (envelope.SuggestedFixes.Count > 0)
        {
            sb.Append(",\"hints\":[");
            for (var i = 0; i < envelope.SuggestedFixes.Count; i++)
            {
                if (i > 0)
                    sb.Append(',');
                sb.Append(
                    System.Globalization.CultureInfo.InvariantCulture,
                    $"\"{EscapeJson(DiagnosticSafety.SanitizeForJson(envelope.SuggestedFixes[i], envelope.SourceKind))}\""
                );
            }

            sb.Append(']');
        }

        if (envelope.Arguments.Count > 0)
        {
            sb.Append(",\"arguments\":{");
            var first = true;
            foreach (var argument in envelope.Arguments.OrderBy(static pair => pair.Key, StringComparer.Ordinal))
            {
                if (!first)
                    sb.Append(',');
                sb.Append(
                    System.Globalization.CultureInfo.InvariantCulture,
                    $"\"{EscapeJson(DiagnosticSafety.SanitizeForJson(argument.Key, envelope.SourceKind))}\":\"{EscapeJson(DiagnosticSafety.SanitizeForJson(argument.Value, envelope.SourceKind))}\""
                );
                first = false;
            }

            sb.Append('}');
        }

        if (envelope.RelatedLocations.Count > 0)
        {
            sb.Append(",\"related\":[");
            for (var i = 0; i < envelope.RelatedLocations.Count; i++)
            {
                if (i > 0)
                    sb.Append(',');
                var related = envelope.RelatedLocations[i];
                sb.Append("{\"source\":\"");
                sb.Append(EscapeJson(FormatSourceKind(related.SourceKind)));
                sb.Append("\",\"offset\":");
                sb.Append(
                    related.Location.IsValid
                        ? related.Location.Offset.ToString(System.Globalization.CultureInfo.InvariantCulture)
                        : "null"
                );
                sb.Append(",\"endOffset\":");
                sb.Append(
                    related.EndLocation.IsValid
                        ? related.EndLocation.Offset.ToString(System.Globalization.CultureInfo.InvariantCulture)
                        : "null"
                );
                if (!string.IsNullOrEmpty(related.Message))
                    sb.Append(
                        System.Globalization.CultureInfo.InvariantCulture,
                        $",\"message\":\"{EscapeJson(DiagnosticSafety.SanitizeForJson(related.Message, envelope.SourceKind))}\""
                    );
                sb.Append('}');
            }

            sb.Append(']');
        }

        if (envelope.Actions.Count > 0)
        {
            sb.Append(",\"actions\":[");
            for (var i = 0; i < envelope.Actions.Count; i++)
            {
                if (i > 0)
                    sb.Append(',');
                var action = envelope.Actions[i];
                sb.Append(
                    System.Globalization.CultureInfo.InvariantCulture,
                    $"{{\"title\":\"{EscapeJson(DiagnosticSafety.SanitizeForJson(action.Title, envelope.SourceKind))}\",\"kind\":\"{EscapeJson(FormatActionKind(action.Kind))}\""
                );
                if (action.TextEdit != null)
                {
                    sb.Append(
                        System.Globalization.CultureInfo.InvariantCulture,
                        $",\"edit\":{{\"start\":{action.TextEdit.Span.Start},\"length\":{action.TextEdit.Span.Length},\"newText\":\"{EscapeJson(DiagnosticSafety.SanitizeForJson(action.TextEdit.NewText, envelope.SourceKind))}\"}}"
                    );
                }

                sb.Append('}');
            }

            sb.Append(']');
        }

        if (!string.IsNullOrEmpty(envelope.CorrelationId))
            sb.Append(
                System.Globalization.CultureInfo.InvariantCulture,
                $",\"correlationId\":\"{EscapeJson(DiagnosticSafety.SanitizeForJson(envelope.CorrelationId, envelope.SourceKind))}\""
            );

        if (!string.IsNullOrEmpty(envelope.DocsReference))
            sb.Append(
                System.Globalization.CultureInfo.InvariantCulture,
                $",\"docs\":\"{EscapeJson(DiagnosticSafety.SanitizeForJson(envelope.DocsReference, envelope.SourceKind))}\""
            );

        if (!string.IsNullOrEmpty(envelope.Details))
        {
            sb.Append(",\"detailsPolicy\":\"trusted-verbose-sensitive\"");
            sb.Append(
                System.Globalization.CultureInfo.InvariantCulture,
                $",\"details\":\"{EscapeJson(DiagnosticSafety.SanitizeForJson(envelope.Details, envelope.SourceKind))}\""
            );
        }

        sb.Append('}');
        return sb.ToString();
    }

    private static string EscapeJson(string text)
    {
        var builder = new StringBuilder(text.Length);
        foreach (var character in text)
        {
            switch (character)
            {
                case '\\':
                    builder.Append("\\\\");
                    break;
                case '\"':
                    builder.Append("\\\"");
                    break;
                case '\b':
                    builder.Append("\\b");
                    break;
                case '\f':
                    builder.Append("\\f");
                    break;
                case '\n':
                    builder.Append("\\n");
                    break;
                case '\r':
                    builder.Append("\\r");
                    break;
                case '\t':
                    builder.Append("\\t");
                    break;
                default:
                    if (DiagnosticSafety.IsUnsafeDisplayCharacter(character))
                    {
                        builder.Append(DiagnosticSafety.EscapeUnsafeCharacter(character));
                    }
                    else
                    {
                        builder.Append(character);
                    }

                    break;
            }
        }

        return builder.ToString();
    }

    private static void AppendInputPosition(StringBuilder builder, string name, long? value, ref bool first)
    {
        if (!value.HasValue)
            return;

        if (!first)
            builder.Append(',');

        builder.Append(System.Globalization.CultureInfo.InvariantCulture, $"\"{name}\":{value.Value}");
        first = false;
    }

    private static string FormatSourceKind(DiagnosticSourceKind sourceKind)
    {
        return sourceKind switch
        {
            DiagnosticSourceKind.Query => "query",
            DiagnosticSourceKind.GeneratedSource => "generated-source",
            DiagnosticSourceKind.Schema => "schema",
            DiagnosticSourceKind.DataSource => "datasource",
            DiagnosticSourceKind.Runtime => "runtime",
            DiagnosticSourceKind.Internal => "internal",
            _ => "unknown",
        };
    }

    private static string FormatActionKind(DiagnosticActionKind kind)
    {
        return kind switch
        {
            DiagnosticActionKind.QuickFix => "quick-fix",
            DiagnosticActionKind.Refactor => "refactor",
            DiagnosticActionKind.Suggestion => "suggestion",
            _ => "unknown",
        };
    }
}
