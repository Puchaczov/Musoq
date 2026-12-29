using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using Musoq.Parser.Nodes;
using Musoq.Parser.Nodes.InterpretationSchema;

namespace Musoq.Evaluator.IR.Planning;

// These fields can fail only before consuming any bytes. A metadata-only read
// can therefore report the cursor without allocating a failure or a completion set.
internal sealed record BinaryMetadataField(string Name, int Offset, int Size, int? LengthOffset)
{
    internal static ImmutableArray<BinaryMetadataField> Plan(BinarySchemaNode schema)
    {
        if (schema.IsGeneric || schema.Extends != null)
            return default;

        var sizes = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var fields = ImmutableArray.CreateBuilder<BinaryMetadataField>();
        var position = 0;
        foreach (var node in schema.Fields)
        {
            if (
                node
                is not FieldDefinitionNode
                {
                    WhenCondition: null,
                    AtOffset: null,
                    Constraint: null,
                    ValueValidation: null
                } field
            )
                return default;
            int width;
            switch (field.TypeAnnotation)
            {
                case PrimitiveTypeNode { FixedSizeBytes: int size } primitive:
                    width = size;
                    if (primitive.TypeName == PrimitiveTypeName.Byte && field.Name != "_")
                        sizes[field.Name] = position;
                    break;
                case ByteArrayTypeNode { SizeExpression: IntegerNode value } when ConstantSize(value) is int size:
                    width = size;
                    break;
                case ByteArrayTypeNode { SizeExpression: IdentifierNode id }
                    when node == schema.Fields[^1]
                        && IsLocal(id)
                        && sizes.TryGetValue(id.Name, out var offset)
                        && position <= int.MaxValue - byte.MaxValue:
                    fields.Add(new(field.Name, position, 0, offset));
                    return fields.ToImmutable();
                default:
                    return default;
            }
            if (width > int.MaxValue - position)
                return default;
            fields.Add(new(field.Name, position, width, null));
            position += width;
        }
        return fields.ToImmutable();
    }

    internal static bool IsLocal(IdentifierNode id) =>
        id
            is not (
                PropertyValueNode
                or AccessObjectArrayNode
                or AccessObjectKeyNode
                or AccessColumnNode { Alias.Length: > 0 }
            );

    internal static int? ConstantSize(IntegerNode value) =>
        int.TryParse(
            Convert.ToString(value.ObjValue, CultureInfo.InvariantCulture),
            NumberStyles.Integer,
            CultureInfo.InvariantCulture,
            out var size
        )
        && size >= 0
            ? size
            : null;
}
