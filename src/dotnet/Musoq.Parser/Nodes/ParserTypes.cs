using System.Diagnostics.CodeAnalysis;
using System.Dynamic;
using System.Runtime.CompilerServices;

namespace Musoq.Parser.Nodes;

internal static class ParserTypes
{
    internal static Type NullableValue(Type type)
    {
        if (type == typeof(int))
            return typeof(int?);
        if (type == typeof(long))
            return typeof(long?);
        if (type == typeof(byte))
            return typeof(byte?);
        if (type == typeof(short))
            return typeof(short?);
        if (type == typeof(sbyte))
            return typeof(sbyte?);
        if (type == typeof(ushort))
            return typeof(ushort?);
        if (type == typeof(uint))
            return typeof(uint?);
        if (type == typeof(ulong))
            return typeof(ulong?);
        if (type == typeof(float))
            return typeof(float?);
        if (type == typeof(double))
            return typeof(double?);
        if (type == typeof(bool))
            return typeof(bool?);
        if (type == typeof(char))
            return typeof(char?);
        if (type == typeof(decimal))
            return typeof(decimal?);
        if (type == typeof(DateTime))
            return typeof(DateTime?);
        if (type == typeof(DateTimeOffset))
            return typeof(DateTimeOffset?);
        if (type == typeof(TimeSpan))
            return typeof(TimeSpan?);
        if (RuntimeFeature.IsDynamicCodeSupported)
            return typeof(Nullable<>).MakeGenericType(type);

        throw ManagedBindingRequired(type);
    }

    internal static Type Vector(Type element)
    {
        if (element == typeof(int))
            return typeof(int[]);
        if (element == typeof(long))
            return typeof(long[]);
        if (element == typeof(byte))
            return typeof(byte[]);
        if (element == typeof(short))
            return typeof(short[]);
        if (element == typeof(sbyte))
            return typeof(sbyte[]);
        if (element == typeof(ushort))
            return typeof(ushort[]);
        if (element == typeof(uint))
            return typeof(uint[]);
        if (element == typeof(ulong))
            return typeof(ulong[]);
        if (element == typeof(float))
            return typeof(float[]);
        if (element == typeof(double))
            return typeof(double[]);
        if (element == typeof(object))
            return typeof(object[]);
        if (element == typeof(string))
            return typeof(string[]);
        if (element == typeof(ExpandoObject))
            return typeof(ExpandoObject[]);
        if (RuntimeFeature.IsDynamicCodeSupported)
            return element.MakeArrayType();

        if (element.IsSZArray)
            return JaggedVector(element);

        throw ManagedBindingRequired(element);
    }

    private static PlatformNotSupportedException ManagedBindingRequired(Type type) =>
        new($"Constructing a nullable or array type for provider type '{type}' requires managed binding.");

    // The first vector of each built-in leaf is statically available above. Every additional
    // element is itself a reference-type vector. Only the Type and its element chain are inspected.
    [UnconditionalSuppressMessage(
        "AotAnalysis",
        "IL3050",
        Justification = "Only SZArray elements reach this call. Native AOT shares reference vector layout. ParserAot verifies nested Type inspection for every built-in leaf."
    )]
    private static Type JaggedVector(Type vector) => vector.MakeArrayType();
}
