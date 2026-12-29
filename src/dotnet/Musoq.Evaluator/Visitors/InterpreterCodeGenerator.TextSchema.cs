using System.Collections.Generic;
using System.Linq;
using System.Text;
using Musoq.Evaluator.IR.Planning;
using Musoq.Parser.Nodes.InterpretationSchema;

namespace Musoq.Evaluator.Visitors;

public partial class InterpreterCodeGenerator
{
    private string _textInputName = string.Empty;

    private string GenerateTextInterpreterClass(
        TextSchemaNode schema,
        InterpretationFieldReaderPlan? reader = null,
        bool supportsFresh = false,
        bool scalarRow = false
    )
    {
        var plan = BuildTextPlan(schema);

        var builder = new StringBuilder();
        var className = plan.SchemaName;
        var allFields = EnumerateBoundTextFields(plan.Fields).ToArray();

        builder.AppendLine("/// <summary>");
        builder.AppendLine(
            System.Globalization.CultureInfo.InvariantCulture,
            $"/// Generated interpreter for text schema '{className}'."
        );
        builder.AppendLine("/// </summary>");
        var properties = plan
            .Fields.Where(static field => field.EmitsProperty)
            .Select(field => new PayloadProperty(
                field.Name,
                reader?.Demand(field.Name) == InterpretationFieldDemand.Length ? "int?" : field.PropertyClrType!
            ))
            .ToArray();
        var declaration = new InterpreterDeclaration(className, "TextInterpreterBase", "ITextInterpreterStatus");
        OpenInterpreterClass(builder, declaration, properties);
        AppendPreparedPatternMembers(builder, allFields, className, reader);

        var metadata = reader is { PartialMetadata: true };
        if (metadata)
            TextPartialMetadataEmitter.AppendMembers(builder, declaration.TypeName);
        if (supportsFresh)
        {
            builder.AppendLine($"private bool {InterpretationFieldReaderPlan.OwnTextFlag};");
            builder.AppendLine(
                $"internal {declaration.TypeName} {InterpretationFieldReaderPlan.OwnTextRow}() {{ {InterpretationFieldReaderPlan.OwnTextFlag} = true; return ({declaration.TypeName})this; }}"
            );
        }
        if (scalarRow)
            AppendScalarRowReader(builder, declaration.TypeName, schema.Name, allFields, reader);
        BeginStatusMethod(declaration.TypeName);
        _statusNames.UnionWith(allFields.Select(static field => field.LocalVariableName));
        _textInputName = "__musoqTextInput";
        while (!_statusNames.Add(_textInputName))
            _textInputName += "_";
        builder.Append(InterpreterStatusCodeEmitter.BeginText(declaration.TypeName, _textInputName));
        builder.AppendLine("        ParsePosition = offset;");
        builder.AppendLine("        SetCurrentField(null);");
        builder.AppendLine(
            metadata ? "        __parsedValue = this;"
            : supportsFresh
                ? $"        __parsedValue = {InterpretationFieldReaderPlan.OwnTextFlag} ? ({declaration.TypeName})this : new {declaration.TypeName}();"
            : $"        __parsedValue = new {declaration.TypeName}();"
        );
        builder.AppendLine("        RecordParsedValue(__parsedValue);");
        builder.AppendLine();

        _discardCounter = 0;

        var completionIndex = 0;
        foreach (var field in plan.Fields)
        {
            AppendGeneratedLine(
                builder,
                $"        SetCurrentField(\"{InterpretationStringLiterals.EscapeCSharpString(field.Name)}\");"
            );

            if (metadata)
                builder.AppendLine(
                    $"        ErrorField = \"{InterpretationStringLiterals.EscapeCSharpString(field.Name)}\";"
                );
            var demand = reader?.Demand(field.Name) ?? InterpretationFieldDemand.Value;
            var readCode =
                reader is { ProjectsCaptures: true } && field.IsCaptureResult
                    ? GeneratePatternCode(field.Source, field.LocalVariableName, false, reader)
                : field.Source.FieldType == TextFieldType.Repeat && demand == InterpretationFieldDemand.Discard
                    ? GenerateRepeatCode(field.Source, field.LocalVariableName, true)
                : plan.UsesDirectDelimitedReads || demand != InterpretationFieldDemand.Value
                    ? GenerateDirectDelimitedRead(field.Source, field.LocalVariableName, demand)
                : GenerateTextFieldReadCode(field.Source);
            builder.Append(Indent(readCode, 2));

            if (demand == InterpretationFieldDemand.Discard)
                completionIndex++;
            else if (field.EmitsProperty)
            {
                AppendGeneratedLine(
                    builder,
                    $"        __parsedValue.{field.PropertyName} = {field.LocalVariableName};"
                );
                AppendGeneratedLine(builder, $"        base.RecordParsedFieldSlot({completionIndex++});");
            }
        }

        if (supportsFresh)
            builder.AppendLine(
                $"        if ({InterpretationFieldReaderPlan.OwnTextFlag}) {{ {InterpretationFieldReaderPlan.OwnTextFlag} = false; ParsePosition = 0; SetCurrentField(null); }}"
            );
        builder.Append(InterpreterStatusCodeEmitter.End(declaration.TypeName));

        foreach (var field in allFields)
        {
            if (!field.IsCaptureResult)
                continue;

            builder.AppendLine();
            builder.AppendLine(
                System.Globalization.CultureInfo.InvariantCulture,
                $"    public sealed class {_textResultTypes.Name(field.Source)}"
            );
            builder.AppendLine("    {");
            foreach (var group in field.CaptureGroups)
                builder.AppendLine(
                    System.Globalization.CultureInfo.InvariantCulture,
                    $"        public string? {EscapeCSharpIdentifier(group)} {{ get; set; }}"
                );
            builder.AppendLine("    }");
        }

        builder.AppendLine("}");

        return builder.ToString();
    }

    private static IEnumerable<BoundTextField> EnumerateBoundTextFields(IEnumerable<BoundTextField> fields)
    {
        foreach (var field in fields)
        {
            yield return field;
            foreach (var arm in field.SwitchArms)
            foreach (var nested in EnumerateBoundTextFields([arm.Body]))
                yield return nested;
            if (field.RepeatElement is { } element)
                foreach (var nested in EnumerateBoundTextFields([element]))
                    yield return nested;
        }
    }
}
