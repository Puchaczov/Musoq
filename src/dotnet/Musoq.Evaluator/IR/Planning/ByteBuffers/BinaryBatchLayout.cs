using System.Collections.Generic;
using System.Collections.Immutable;
using Musoq.Evaluator.IR.Expressions;
using Musoq.Evaluator.IR.Logical.Nodes;
using Musoq.Evaluator.IR.Physical.Nodes;
using Musoq.Parser.Nodes;
using Musoq.Parser.Nodes.InterpretationSchema;

namespace Musoq.Evaluator.IR.Planning;

// Only accept records whose boundaries can be checked without executing expressions,
// touching parent state or constructing a payload. A positive prefix proves progress.
internal sealed record BinaryBatchLayout(
    string Field,
    string ItemType,
    ImmutableArray<BinaryBatchField> Fields,
    int PrefixBytes,
    int? LengthOffset,
    bool Materialize
)
{
    internal bool Tolerant { get; init; }

    // A reduction consumes only validated slots. Rejected frames never expose the
    // buffer, and the next success overwrites every required field and its row count.
    internal bool RetainReaderOnFailure => Tolerant && Expansion is not null;

    internal const string TryMethod = "__MusoqTryBatch";
    internal const string RowsMember = "__MusoqBatchRows";

    // Only the aggregate consumes these fields. The array and its elements can
    // be overwritten after the last row of the validated batch has been consumed.
    internal PhysicalPropertySourceNode? Expansion { get; init; }
    internal ImmutableHashSet<string> Required { get; init; } = ImmutableHashSet<string>.Empty;

    internal static InterpretationFieldReaderPlan? Plan(
        PhysicalInterpretSourceNode source,
        PhysicalProjectNode project,
        string outerAlias,
        SchemaRegistry registry,
        ref int nextId
    )
    {
        if (
            source.Kind is not (InterpretSourceKind.Interpret or InterpretSourceKind.TryInterpret)
            || !registry.TryGetSchema(source.SchemaName, out var registration)
            || registration?.Node
                is not BinarySchemaNode { IsGeneric: false, Extends: null, Fields: [FieldDefinitionNode field] } parent
            || !Unconditional(field)
            || field.Name is "_" or "__MusoqCountRecords"
            || parent.Name is "__MusoqCountRecords" or TryMethod
            || field.Name == TryMethod
            || field.TypeAnnotation
                is not RepeatUntilTypeNode
                {
                    StopKind: RepeatUntilStopKind.EndOfInput,
                    ElementType: SchemaReferenceTypeNode { IsGenericInstantiation: false } reference
                }
            || !registry.TryGetSchema(reference.SchemaName, out var child)
            || child?.Node is not BinarySchemaNode { IsGeneric: false, Extends: null } item
            || Describe(field.Name, item, registry) is not { } layout
        )
            return null;

        var materialize = false;
        foreach (var projection in project.Fields)
        {
            if (projection.Expression is not ColumnRef column)
                return null;
            if (column.Alias == outerAlias)
                continue;
            if (
                column.Alias != source.Alias
                || !field.Name.Equals(column.ColumnName, StringComparison.OrdinalIgnoreCase)
            )
                return null;
            materialize = true;
        }

        string container;
        do
        {
            container = $"__MusoqBatchReader{nextId++}";
        } while (registry.ContainsSchema(container));

        return new(
            source.SchemaName,
            container,
            ImmutableDictionary<string, InterpretationFieldDemand>.Empty.Add(
                field.Name,
                materialize ? InterpretationFieldDemand.Value : InterpretationFieldDemand.Discard
            )
        )
        {
            Batch = layout with
            {
                Materialize = materialize,
                Tolerant = source.Kind == InterpretSourceKind.TryInterpret,
            },
        };
    }

    private static bool Unconditional(FieldDefinitionNode field) =>
        field is { WhenCondition: null, AtOffset: null, Constraint: null, ValueValidation: null };

    // Only a fixed, self-contained child can be read from its parent slice.
    // A second level, a computed size or an exact mismatch uses normal decoding.
    private static (BinaryBatchLayout Child, int Length)? NestedField(
        string name,
        SubstreamTypeNode stream,
        SchemaRegistry? registry
    )
    {
        if (
            registry is null
            || stream
                is not {
                    SizeExpression: IntegerNode literal,
                    Target: SchemaReferenceTypeNode { IsGenericInstantiation: false } target
                }
            || BinaryMetadataField.ConstantSize(literal) is not int length
            || !registry.TryGetSchema(target.SchemaName, out var registration)
            || registration?.Node is not BinarySchemaNode { Extends: null, IsGeneric: false } nested
            || Describe(name, nested, null) is not { LengthOffset: null } child
            || child.PrefixBytes > length
            || (stream.Mode == SubstreamMode.Exact && child.PrefixBytes != length)
        )
            return null;

        return (child, length);
    }

    private static BinaryBatchLayout? Describe(string name, BinarySchemaNode item, SchemaRegistry? registry)
    {
        var fields = ImmutableArray.CreateBuilder<BinaryBatchField>();
        var sizes = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var width = 0;
        var bits = 0;
        int? lengthOffset = null;
        foreach (var node in item.Fields)
        {
            if (node is not FieldDefinitionNode field || !Unconditional(field) || lengthOffset.HasValue)
                return null;

            if (field.TypeAnnotation is SubstreamTypeNode stream)
            {
                if (
                    bits != 0
                    || NestedField(field.Name, stream, registry) is not { } slice
                    || slice.Length > int.MaxValue - width
                )
                    return null;
                if (field.Name != "_")
                    fields.Add(new(field.Name, stream, width, bits, slice.Child));
                width += slice.Length;
                continue;
            }

            if (field.Name != "_")
                fields.Add(new(field.Name, field.TypeAnnotation, width, bits));
            switch (field.TypeAnnotation)
            {
                case PrimitiveTypeNode { FixedSizeBytes: int size } primitive
                    when bits == 0 && width <= int.MaxValue - size:
                    if (primitive.TypeName == PrimitiveTypeName.Byte && field.Name != "_")
                        sizes[field.Name] = width;
                    width += size;
                    break;
                case BitsTypeNode packed when bits + packed.BitCount <= 8 && width < int.MaxValue:
                    bits += packed.BitCount;
                    if (bits == 8)
                    {
                        width++;
                        bits = 0;
                    }
                    break;
                case ByteArrayTypeNode { SizeExpression: IdentifierNode length }
                    when bits == 0
                        && width <= int.MaxValue - byte.MaxValue
                        && BinaryMetadataField.IsLocal(length)
                        && sizes.TryGetValue(length.Name, out var offset):
                    lengthOffset = offset;
                    break;
                default:
                    return null;
            }
        }
        return width > 0 && bits == 0 ? new(name, item.Name, fields.ToImmutable(), width, lengthOffset, false) : null;
    }
}

internal sealed record BinaryBatchField(
    string Name,
    TypeAnnotationNode Type,
    int Offset,
    int BitOffset,
    BinaryBatchLayout? Nested = null
);
