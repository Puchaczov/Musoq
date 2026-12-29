using System.Collections.Generic;
using System.Linq;
using Musoq.Evaluator.IR.Logical.Nodes;
using Musoq.Evaluator.IR.Physical;
using Musoq.Evaluator.IR.Physical.Nodes;
using Musoq.Parser.Nodes.InterpretationSchema;

namespace Musoq.Evaluator.IR.Planning;

internal static class BinaryProjectionReader
{
    internal const string MethodName = "__MusoqReadFresh";
    internal const string CoreMethodName = "__MusoqReadCore";

    internal static bool CanDeferGeneration(SchemaRegistry registry) =>
        registry.Schemas.All(schema => schema.Node is BinarySchemaNode binary && SupportsFreshResult(binary));

    internal static IEnumerable<string> RequiredTypes(PhysicalNode node)
    {
        if (node is PhysicalInterpretSourceNode source && (source.UsesFreshBinaryResult || source.UsesFreshTextResult))
            yield return source.FieldReader?.TypeName ?? InterpretationCSharpNames.Qualified(source.SchemaName);
        foreach (var child in node.Children)
        foreach (var type in RequiredTypes(child))
            yield return type;
    }

    internal static bool CanReadFresh(PhysicalInterpretSourceNode source, SchemaRegistry? registry) =>
        source.Kind is InterpretSourceKind.Interpret or InterpretSourceKind.InterpretAt
        && registry is not null
        && registry.TryGetSchema(source.SchemaName, out var registration)
        && registration?.Node is BinarySchemaNode schema
        && (SupportsFreshResult(schema) || SupportsOwnedFields(schema, registry));

    // The top-level strict reader has no parent context. All these fields are assigned
    // on every successful parse, including the default for an absent optional field.
    // Keep layouts that need binding on the normal early code generation path.
    private static bool SupportsOwnedFields(BinarySchemaNode schema, SchemaRegistry registry)
    {
        if (schema.IsGeneric || schema.Name is MethodName or CoreMethodName)
            return false;
        IReadOnlyList<SchemaFieldNode> fields = string.IsNullOrEmpty(schema.Extends)
            ? schema.Fields
            : InterpretationSchemaFields.GetFields(schema, registry);
        return fields.All(field =>
            field.Name is not (MethodName or CoreMethodName)
            && field
                is ComputedFieldNode
                    or FieldDefinitionNode
                    {
                        TypeAnnotation: PrimitiveTypeNode
                            or BitsTypeNode
                            or AlignmentNode
                            or ByteArrayTypeNode
                            or ArrayTypeNode { ElementType: PrimitiveTypeNode }
                            or RepeatUntilTypeNode { ElementType: PrimitiveTypeNode }
                            or StringTypeNode
                            or SchemaReferenceTypeNode
                            or BinarySwitchTypeNode
                            or SubstreamTypeNode { Target: SchemaReferenceTypeNode }
                    }
        );
    }

    // Supported binary arrays are newly materialized for each successful read.
    internal static bool IsOwnedProjection(Type type) => type.IsPrimitive || type.IsArray;

    // Keep reusable interpreters, partial parsing, generics and parent-bound computations
    // on their existing protocol. The generated reader is private to one source row.
    internal static bool SupportsFreshResult(BinarySchemaNode schema) =>
        !schema.IsGeneric
        && string.IsNullOrEmpty(schema.Extends)
        && schema.Name is not (MethodName or CoreMethodName)
        && schema.Fields.All(field =>
            field
                is FieldDefinitionNode
                {
                    Name: not (MethodName or CoreMethodName),
                    TypeAnnotation: PrimitiveTypeNode
                        or BitsTypeNode
                        or AlignmentNode
                        or ByteArrayTypeNode
                        or SubstreamTypeNode { Target: SchemaReferenceTypeNode },
                    WhenCondition: null,
                    AtOffset: null,
                    Constraint: null,
                    ValueValidation: null,
                }
        );
}
