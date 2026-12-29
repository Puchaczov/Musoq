using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Musoq.Evaluator.IR.Logical.Nodes;
using Musoq.Evaluator.IR.Physical;
using Musoq.Evaluator.IR.Physical.Nodes;
using Musoq.Parser.Nodes;
using Musoq.Parser.Nodes.InterpretationSchema;

namespace Musoq.Evaluator.IR.Planning;

internal enum InterpretationFieldDemand
{
    Value,
    Length,
    Discard,
}

internal sealed record InterpretationFieldReaderPlan(
    string SchemaName,
    string Container,
    ImmutableDictionary<string, InterpretationFieldDemand> Fields
)
{
    internal const string OwnTextRow = "__MusoqOwnTextRow";
    internal const string OwnTextFlag = "__musoqOwnText";

    // The APPLY receiver is freshly constructed for this read. Reusable and partial
    // readers must still return a separate payload on every invocation.
    internal static bool CanOwnTextRow(PhysicalInterpretSourceNode source, SchemaRegistry? registry) =>
        source.Kind is InterpretSourceKind.Parse or InterpretSourceKind.TryParse
        && registry is not null
        && registry.TryGetSchema(source.SchemaName, out var registration)
        && registration?.Node is TextSchemaNode schema
        && string.IsNullOrEmpty(schema.Extends)
        && schema.Name is not (OwnTextRow or OwnTextFlag)
        && schema.Fields.All(field => field.Name is not (OwnTextRow or OwnTextFlag));

    internal bool IsText { get; init; }

    internal bool ProjectsCaptures { get; init; }

    internal ImmutableDictionary<string, CaptureSlicePlan> CaptureSlices { get; init; } =
        ImmutableDictionary<string, CaptureSlicePlan>.Empty;

    internal string TypeName =>
        ProjectsCaptures
            ? InterpretationCSharpNames.Qualified(SchemaName)
            : $"{InterpretationCSharpNames.Qualified(Container)}.{InterpretationCSharpNames.Identifier(SchemaName)}";

    internal InterpretationFieldDemand Demand(string field) =>
        Fields.GetValueOrDefault(field, InterpretationFieldDemand.Value);

    internal string Describe() =>
        $" [{(IsText ? "text" : "byte")} fields: {string.Join(", ", Fields.OrderBy(field => field.Key, StringComparer.Ordinal).Select(field => $"{field.Key}={field.Value}"))}]"
        + (
            CaptureSlices.Count == 0
                ? string.Empty
                : $" [span captures: {string.Join(", ", CaptureSlices.Keys.Order(StringComparer.Ordinal))}]"
        );

    internal static IEnumerable<InterpretationFieldReaderPlan> Collect(PhysicalNode node)
    {
        if (node is PhysicalInterpretSourceNode { FieldReader: { } reader })
            yield return reader;
        foreach (var child in node.Children)
        foreach (var plan in Collect(child))
            yield return plan;
    }

    internal static bool IsSimpleDelimitedField(TextFieldDefinitionNode field) =>
        !field.IsDiscard
        && field.Modifiers == TextFieldModifier.None
        && field is { FieldType: TextFieldType.Until, PrimaryValue.Length: 1 } or { FieldType: TextFieldType.Rest };

    internal bool CanReuseRepeatedText { get; init; }

    private static bool CanSlice(TextFieldDefinitionNode field) =>
        !field.IsDiscard
        && field.Modifiers == TextFieldModifier.None
        && field
            is { FieldType: TextFieldType.Until, PrimaryValue.Length: > 0 }
                or { FieldType: TextFieldType.Rest or TextFieldType.Chars or TextFieldType.Repeat };

    internal static TextSchemaNode? SliceSchema(PhysicalInterpretSourceNode source, SchemaRegistry? registry) =>
        source.Kind is InterpretSourceKind.Parse or InterpretSourceKind.TryParse
        && registry is not null
        && registry.TryGetSchema(source.SchemaName, out var registration)
        && registration?.Node is TextSchemaNode schema
        && string.IsNullOrEmpty(schema.Extends)
        && schema.Fields.All(f =>
            f.CaptureGroups.Length == 0
            && f.FieldType != TextFieldType.Switch
            && f.RepeatElement?.CaptureGroups.Length is null or 0
        )
        && schema.Fields.Any(CanSlice)
            ? schema
            : null;

    // The projected capture result has the original nominal type. Only specialize a standalone
    // schema with no nested parsers, where every consumer is visible to the flow analysis.
    internal static TextSchemaNode? CaptureSchema(PhysicalInterpretSourceNode source, SchemaRegistry? registry) =>
        source.Kind is InterpretSourceKind.Parse or InterpretSourceKind.TryParse
        && StandaloneCaptureSchema(registry) is { } capture
        && string.Equals(capture.Name, source.SchemaName, StringComparison.OrdinalIgnoreCase)
            ? capture
            : null;

    internal static TextSchemaNode? StandaloneCaptureSchema(SchemaRegistry? registry) =>
        registry?.Schemas is [{ Node: TextSchemaNode schema }]
        && string.IsNullOrEmpty(schema.Extends)
        && schema.Fields.All(field =>
            !field.IsDiscard && field is { FieldType: TextFieldType.Pattern, CaptureGroups.Length: > 0 }
        )
            ? schema
            : null;

    internal static bool HasCandidates(PhysicalInterpretSourceNode source, SchemaRegistry? registry) =>
        SliceSchema(source, registry) is not null
        || CaptureSchema(source, registry) is not null
        || source.Kind
            is InterpretSourceKind.Interpret
                or InterpretSourceKind.InterpretAt
                or InterpretSourceKind.TryInterpret
            && registry is not null
            && registry.TryGetSchema(source.SchemaName, out var registration)
            && registration?.Node is BinarySchemaNode { IsGeneric: false, Extends: null } schema
            && schema.Fields.Any(field =>
                field is FieldDefinitionNode { Name: not "_", TypeAnnotation: ByteArrayTypeNode }
            );

    // Primitive-only exact children cannot observe or retain the parent reader.
    private static bool IsIndependentChild(TypeAnnotationNode type, SchemaRegistry registry) =>
        type
            is SubstreamTypeNode
            {
                Mode: SubstreamMode.Exact,
                Target: SchemaReferenceTypeNode { TypeArguments.Length: 0 } target
            }
        && registry.TryGetSchema(target.SchemaName, out var registration)
        && registration?.Node is BinarySchemaNode child
        && BinaryProjectionReader.SupportsFreshResult(child)
        && child.Fields.All(field => field is FieldDefinitionNode { TypeAnnotation: PrimitiveTypeNode });

    internal static IEnumerable<string> IndependentChildren(
        PhysicalInterpretSourceNode source,
        SchemaRegistry? registry
    )
    {
        if (
            registry is not null
            && registry.TryGetSchema(source.SchemaName, out var registration)
            && registration?.Node is BinarySchemaNode schema
        )
            foreach (var field in schema.Fields.OfType<FieldDefinitionNode>())
                if (IsIndependentChild(field.TypeAnnotation, registry))
                    yield return field.Name;
    }

    internal static HashSet<string> EligibleFields(
        PhysicalInterpretSourceNode source,
        SchemaRegistry? registry,
        bool allowIndependentChildren
    )
    {
        if (SliceSchema(source, registry) is { } delimited)
            return delimited
                .Fields.Where(CanSlice)
                .Select(field => field.Name)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var eligible = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (
            source.Kind
                is not (
                    InterpretSourceKind.Interpret
                    or InterpretSourceKind.InterpretAt
                    or InterpretSourceKind.TryInterpret
                )
            || registry is null
            || !registry.TryGetSchema(source.SchemaName, out var registration)
            || registration?.Node is not BinarySchemaNode { IsGeneric: false, Extends: null } schema
        )
            return eligible;

        // A nested interpreter can capture its enclosing schema type. Keep that nominal contract intact.
        if (
            schema
                .Fields.OfType<FieldDefinitionNode>()
                .Any(field =>
                    field.TypeAnnotation
                        is not (
                            PrimitiveTypeNode
                            or BitsTypeNode
                            or AlignmentNode
                            or ByteArrayTypeNode
                            or StringTypeNode { AsTextSchemaName: null }
                        )
                    && !(allowIndependentChildren && IsIndependentChild(field.TypeAnnotation, registry))
                )
        )
            return eligible;

        // Walk backwards. A later unknown decoder can consume earlier fields through a parent context.
        var required = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var node in schema.Fields.Reverse())
        {
            if (node is ComputedFieldNode computed)
            {
                if (!CollectReferences(computed.Expression, required))
                    break;
                continue;
            }
            if (node is not FieldDefinitionNode field)
                break;
            if (
                field.TypeAnnotation is ByteArrayTypeNode
                && field.Name != "_"
                && field.Constraint is null
                && field.ValueValidation is null
                && !required.Contains(field.Name)
            )
                eligible.Add(field.Name);

            if (
                !CollectReferences(field.WhenCondition, required)
                || !CollectReferences(field.AtOffset, required)
                || !CollectReferences(field.Constraint?.Expression, required)
                || (
                    field.ValueValidation is { } validation
                    && !validation.Values.All(value => CollectReferences(value, required))
                )
            )
                break;
            var known = field.TypeAnnotation switch
            {
                PrimitiveTypeNode or BitsTypeNode or AlignmentNode => true,
                ByteArrayTypeNode bytes => CollectReferences(bytes.SizeExpression, required),
                StringTypeNode { AsTextSchemaName: null } text => CollectReferences(text.SizeExpression, required),
                _ => false,
            };
            if (!known)
                break;
        }
        return eligible;
    }

    private static bool CollectReferences(Node? node, HashSet<string> required)
    {
        switch (node)
        {
            case null or NumericLiteralNode or BooleanNode or StringNode or NullNode:
                return true;
            case AccessObjectArrayNode or AccessObjectKeyNode:
                return false;
            case AccessColumnNode column:
                required.Add(column.Name);
                required.Add(column.Alias);
                return true;
            case IdentifierNode identifier:
                required.Add(identifier.Name);
                return true;
            case BinaryNode binary:
                return CollectReferences(binary.Left, required) && CollectReferences(binary.Right, required);
            case NotNode unary:
                return CollectReferences(unary.Expression, required);
            default:
                return false;
        }
    }
}
