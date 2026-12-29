using Musoq.Parser.Nodes.InterpretationSchema;

namespace Musoq.Evaluator.Visitors;

internal static class BinaryPrimitiveCodeEmitter
{
    internal static string Read(PrimitiveTypeNode primitiveType, string bytes)
    {
        if (primitiveType.TypeName == PrimitiveTypeName.Byte)
            return $"{bytes}[0]";
        if (primitiveType.TypeName == PrimitiveTypeName.SByte)
            return $"unchecked((sbyte){bytes}[0])";

        var number = primitiveType.TypeName switch
        {
            PrimitiveTypeName.Short => "Int16",
            PrimitiveTypeName.UShort => "UInt16",
            PrimitiveTypeName.Int => "Int32",
            PrimitiveTypeName.UInt => "UInt32",
            PrimitiveTypeName.Long => "Int64",
            PrimitiveTypeName.ULong => "UInt64",
            PrimitiveTypeName.Float => "Single",
            PrimitiveTypeName.Double => "Double",
            _ => throw new InvalidOperationException($"Unknown primitive type: {primitiveType.TypeName}"),
        };
        var order = primitiveType.Endianness == Endianness.LittleEndian ? "LittleEndian" : "BigEndian";
        return $"global::System.Buffers.Binary.BinaryPrimitives.Read{number}{order}({bytes})";
    }
}
