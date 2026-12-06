using Musoq.Evaluator.Utils;
using Musoq.Schema;
using Musoq.Schema.DataSources;

namespace Musoq.Evaluator;

// The cardinality wrapper is a compiler-owned structure. Only its extracted value is an enum.
internal sealed class ScalarEnumResultColumn(string name, int index, Type type, EnumTypeDescriptor elementType)
    : SchemaColumn(name, index, type)
{
    internal EnumTypeDescriptor ElementType { get; } = elementType;

    internal static EnumTypeDescriptor? GetElementType(ISchemaColumn? column) =>
        column switch
        {
            ScalarEnumResultColumn wrapped => wrapped.ElementType,
            BoundSchemaColumn bound => bound.ScalarEnumElementType,
            _ => null,
        };
}
