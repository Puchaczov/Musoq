using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Musoq.Evaluator.IR.Planning;
using Musoq.Parser.Nodes.InterpretationSchema;

namespace Musoq.Evaluator.Visitors;

public partial class InterpreterCodeGenerator
{
    private string GenerateLiteralCode(TextFieldDefinitionNode field, string localVar, bool isDiscard)
    {
        var escapedLiteral = InterpretationStringLiterals.EscapeCSharpString(field.PrimaryValue ?? string.Empty);
        var fieldName = InterpretationStringLiterals.EscapeCSharpString(GetTextFieldDiagnosticName(field));
        var modifierArgs = GenerateModifierArgs(field.Modifiers);
        return TextStatusRead(
            localVar,
            $"base.ExpectLiteralStatus(ref {_textInputName}, \"{escapedLiteral}\", fieldName: \"{fieldName}\"{modifierArgs})",
            isDiscard
        );
    }

    private string GenerateDirectDelimitedRead(
        TextFieldDefinitionNode field,
        string value,
        InterpretationFieldDemand demand
    )
    {
        var fallback = NextStatusName("__musoqDelimitedFallback");
        var read = GenerateTextFieldReadCode(field, fallback, false);
        var builder = new StringBuilder();
        var lengthOnly = demand == InterpretationFieldDemand.Length;
        var discard = demand == InterpretationFieldDemand.Discard;
        if (!discard)
            builder.AppendLine(lengthOnly ? $"int {value};" : $"string {value};");
        if (field.FieldType == TextFieldType.Until)
            AppendDirectUntilRead(builder, value, field.PrimaryValue!, demand);
        else if (field.FieldType == TextFieldType.Chars)
        {
            var count = field.PrimaryValue!;
            builder.AppendLine(
                $"if ((uint)ParsePosition <= (uint)data.Length && (uint)({count}) <= (uint)(data.Length - ParsePosition))"
            );
            builder.AppendLine("{");
            if (!discard)
                builder.AppendLine(
                    lengthOnly
                        ? $"    {value} = {count};"
                        : $"    {value} = data.Slice(ParsePosition, {count}).ToString();"
                );
            builder.AppendLine($"    ParsePosition += {count};");
            builder.AppendLine("}");
        }
        else
        {
            builder.AppendLine("if ((uint)ParsePosition <= (uint)data.Length)");
            builder.AppendLine("{");
            if (!discard)
                builder.AppendLine(
                    lengthOnly
                        ? $"    {value} = data.Length - ParsePosition;"
                        : $"    {value} = data[ParsePosition..].ToString();"
                );
            builder.AppendLine("    ParsePosition = data.Length;");
            builder.AppendLine("}");
        }

        builder.AppendLine("else");
        builder.AppendLine("{");
        builder.Append(Indent(read, 1));
        if (!discard)
            builder.AppendLine(lengthOnly ? $"    {value} = {fallback}.Length;" : $"    {value} = {fallback};");
        builder.AppendLine("}");
        return builder.ToString();
    }

    private void AppendDirectUntilRead(
        StringBuilder builder,
        string value,
        string delimiter,
        InterpretationFieldDemand demand
    )
    {
        var remaining = NextStatusName("__musoqRemainingText");
        var index = NextStatusName("__musoqDelimiterIndex");
        builder.AppendLine(
            $"var {remaining} = (uint)ParsePosition <= (uint)data.Length ? data[ParsePosition..] : default;"
        );
        var operand =
            delimiter.Length == 1
                ? string.Create(CultureInfo.InvariantCulture, $"'\\u{(int)delimiter[0]:X4}'")
                : $"\"{InterpretationStringLiterals.EscapeCSharpString(delimiter)}\".AsSpan()";
        builder.AppendLine($"var {index} = {remaining}.IndexOf({operand});");
        builder.AppendLine($"if ({index} >= 0)");
        builder.AppendLine("{");
        if (demand == InterpretationFieldDemand.Length)
            builder.AppendLine($"    {value} = {index};");
        else if (demand == InterpretationFieldDemand.Value)
            builder.AppendLine($"    {value} = {remaining}[..{index}].ToString();");
        builder.AppendLine(CultureInfo.InvariantCulture, $"    ParsePosition += {index} + {delimiter.Length};");
        builder.AppendLine("}");
    }

    private string GenerateUntilCode(TextFieldDefinitionNode field, string localVar, bool isDiscard)
    {
        var escapedDelimiter = InterpretationStringLiterals.EscapeCSharpString(field.PrimaryValue ?? string.Empty);
        var modifierArgs = GenerateModifierArgs(field.Modifiers);
        var greedinessArgs = GenerateGreedinessArgs(field.Modifiers);
        var fieldName = InterpretationStringLiterals.EscapeCSharpString(GetTextFieldDiagnosticName(field));

        return TextStatusRead(
            localVar,
            $"base.ReadUntilStatus(data, \"{escapedDelimiter}\"{modifierArgs}{greedinessArgs}, fieldName: \"{fieldName}\")",
            isDiscard
        );
    }

    private string GenerateBetweenCode(TextFieldDefinitionNode field, string localVar, bool isDiscard)
    {
        var escapedOpen = InterpretationStringLiterals.EscapeCSharpString(field.PrimaryValue ?? string.Empty);
        var escapedClose = InterpretationStringLiterals.EscapeCSharpString(field.SecondaryValue ?? string.Empty);
        var nested = (field.Modifiers & TextFieldModifier.Nested) != 0 ? ", nested: true" : "";
        var hasEscaped = (field.Modifiers & TextFieldModifier.Escaped) != 0;
        var escapedArg = hasEscaped ? ", escaped: true" : "";
        var escapeCharacterArg =
            hasEscaped && field.EscapeCharacter != null
                ? $", escapeCharacter: \"{InterpretationStringLiterals.EscapeCSharpString(field.EscapeCharacter)}\""
                : "";
        var fieldNameArg =
            $", fieldName: \"{InterpretationStringLiterals.EscapeCSharpString(GetTextFieldDiagnosticName(field))}\"";
        var modifierArgs = GenerateModifierArgs(field.Modifiers);

        return TextStatusRead(
            localVar,
            $"base.ReadBetweenStatus(data, \"{escapedOpen}\", \"{escapedClose}\"{nested}{escapedArg}{escapeCharacterArg}{modifierArgs}{fieldNameArg})",
            isDiscard
        );
    }

    private string GenerateCharsCode(TextFieldDefinitionNode field, string localVar, bool isDiscard)
    {
        var count = field.PrimaryValue ?? "0";
        var modArgs = GenerateModifierArgs(field.Modifiers);
        var fieldName = InterpretationStringLiterals.EscapeCSharpString(GetTextFieldDiagnosticName(field));

        return TextStatusRead(
            localVar,
            $"base.ReadCharsStatus(data, {count}{modArgs}, fieldName: \"{fieldName}\")",
            isDiscard
        );
    }

    private string GenerateTokenCode(TextFieldDefinitionNode field, string localVar, bool isDiscard)
    {
        var modifierArgs = GenerateModifierArgs(field.Modifiers);
        var fieldName = InterpretationStringLiterals.EscapeCSharpString(GetTextFieldDiagnosticName(field));

        return TextStatusRead(
            localVar,
            $"base.ReadTokenStatus(data{modifierArgs}, fieldName: \"{fieldName}\")",
            isDiscard
        );
    }

    private string GenerateRestCode(TextFieldDefinitionNode field, string localVar, bool isDiscard)
    {
        var modArgs = GenerateModifierArgs(field.Modifiers);
        var fieldName = InterpretationStringLiterals.EscapeCSharpString(GetTextFieldDiagnosticName(field));

        return TextStatusRead(localVar, $"base.ReadRestStatus(data{modArgs}, fieldName: \"{fieldName}\")", isDiscard);
    }

    private string GenerateWhitespaceCode(TextFieldDefinitionNode field, string localVar, bool isDiscard)
    {
        var quantifier = field.PrimaryValue ?? "+";
        var fieldName = InterpretationStringLiterals.EscapeCSharpString(GetTextFieldDiagnosticName(field));

        if (!isDiscard)
            return StatusRead(
                localVar,
                $"base.ReadWhitespaceStatus(data, \"{InterpretationStringLiterals.EscapeCSharpString(quantifier)}\"{GenerateModifierArgs(field.Modifiers)}, fieldName: \"{fieldName}\")"
            );

        return quantifier switch
        {
            "+" => StatusCheck($"base.SkipWhitespaceStatus(data, true, fieldName: \"{fieldName}\")"),
            "*" => StatusCheck($"base.SkipWhitespaceStatus(data, false, fieldName: \"{fieldName}\")"),
            "?" => StatusCheck($"base.SkipOptionalWhitespaceStatus(data, fieldName: \"{fieldName}\")"),
            _ => StatusCheck("base.SkipWhitespaceStatus(data, true)"),
        };
    }

    private string GeneratePatternCode(
        TextFieldDefinitionNode field,
        string localVar,
        bool isDiscard,
        InterpretationFieldReaderPlan? projection = null
    )
    {
        var pattern = _textPatterns[field];
        var fieldName = InterpretationStringLiterals.EscapeCSharpString(GetTextFieldDiagnosticName(field));

        if (isDiscard)
            return StatusCheck($"base.SkipPreparedPatternStatus(data, {pattern.Name}, \"{fieldName}\")");
        if (pattern.Pattern.CaptureGroups.Count == 0)
            return StatusRead(localVar, $"base.ReadPreparedPatternStatus(data, {pattern.Name}, \"{fieldName}\")");

        if (pattern.Slices is { } slices)
            return GenerateCaptureSlices(field, localVar, fieldName, pattern, slices);

        return GeneratePreparedCaptureRead(field, localVar, fieldName, pattern, projection);
    }

    private string GenerateCaptureSlices(
        TextFieldDefinitionNode field,
        string localVar,
        string fieldName,
        PreparedPatternMember pattern,
        CaptureSlicePlan slices
    )
    {
        var builder = new StringBuilder();
        var start = NextStatusName("__musoqCaptureStart");
        if (!slices.Groups.IsEmpty)
            builder.AppendLine($"var {start} = ParsePosition;");
        builder.Append(StatusCheck($"base.SkipPreparedPatternStatus(data, {pattern.Name}, \"{fieldName}\")"));
        builder.AppendLine($"var {localVar} = new {_textResultTypes.Name(field)}();");
        if (slices.Groups.IsEmpty)
            return builder.ToString();

        var remaining = NextStatusName("__musoqCaptureText");
        builder.AppendLine($"var {remaining} = data[{start}..ParsePosition];");
        foreach (var group in slices.Groups)
        {
            var value = remaining;
            string? boundary = null;
            if (group.Separator is { } delimiter)
            {
                boundary = NextStatusName("__musoqCaptureEnd");
                builder.AppendLine(
                    CultureInfo.InvariantCulture,
                    $"var {boundary} = {remaining}.IndexOf('\\u{(int)delimiter:X4}');"
                );
                value += $"[..{boundary}]";
            }
            if (group.Read)
                builder.AppendLine($"{localVar}.{EscapeCSharpIdentifier(group.Name)} = {value}.ToString();");
            if (boundary != null)
                builder.AppendLine($"{remaining} = {remaining}[({boundary} + 1)..];");
        }
        return builder.ToString();
    }

    private string GeneratePreparedCaptureRead(
        TextFieldDefinitionNode field,
        string localVar,
        string fieldName,
        PreparedPatternMember pattern,
        InterpretationFieldReaderPlan? projection
    )
    {
        var builder = new StringBuilder();
        var matchVar = NextStatusName("__musoqMatch");
        builder.Append(
            StatusRead(
                matchVar,
                $"base.ReadPreparedPatternMatchStatus(ref {_textInputName}, {pattern.Name}, \"{fieldName}\")"
            )
        );
        builder.Append(
            System.Globalization.CultureInfo.InvariantCulture,
            $"var {localVar} = new {_textResultTypes.Name(field)} {{ "
        );
        var groupInits = new List<string>(pattern.Pattern.CaptureGroups.Count);
        for (var slot = 0; slot < pattern.Pattern.CaptureGroups.Count; slot++)
        {
            var name = pattern.Pattern.CaptureGroups[slot];
            if (projection?.Demand($"{field.Name}.{name}") == InterpretationFieldDemand.Discard)
                continue;
            groupInits.Add($"{EscapeCSharpIdentifier(name)} = GetPreparedCapture({pattern.Name}, {matchVar}, {slot})");
        }
        builder.Append(string.Join(", ", groupInits));
        builder.AppendLine(" };");
        return builder.ToString();
    }
}
