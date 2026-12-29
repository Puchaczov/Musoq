using System.Collections.Generic;
using System.Linq;
using Musoq.Parser.Nodes.InterpretationSchema;

namespace Musoq.Evaluator.Visitors;

internal static class CountedArrayLayout
{
    internal static int ElementWidth(TypeAnnotationNode element, SchemaRegistry registry, string[] parameters)
    {
        if (element is PrimitiveTypeNode primitive)
            return primitive.FixedSizeBytes.GetValueOrDefault();

        IReadOnlyList<SchemaFieldNode>? fields = element switch
        {
            InlineSchemaTypeNode inline => inline.Fields,
            SchemaReferenceTypeNode { IsGenericInstantiation: false } reference
                when !parameters.Contains(reference.SchemaName, StringComparer.Ordinal)
                    && registry.TryGetSchema(reference.SchemaName, out var registration)
                    && registration?.Node is BinarySchemaNode { IsGeneric: false, Extends: null } record =>
                record.Fields,
            _ => null,
        };
        if (fields is null)
            return 0;

        long bytes = 0;
        foreach (var field in fields)
        {
            if (
                field
                is not FieldDefinitionNode
                {
                    AtOffset: null,
                    WhenCondition: null,
                    Constraint: null,
                    ValueValidation: null,
                    TypeAnnotation: PrimitiveTypeNode part
                }
            )
                return 0;
            bytes += part.FixedSizeBytes.GetValueOrDefault();
        }

        return bytes <= int.MaxValue ? (int)bytes : 0;
    }
}
