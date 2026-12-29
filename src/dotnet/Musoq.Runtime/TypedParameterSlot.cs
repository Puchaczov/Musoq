using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading;

namespace Musoq.Runtime;

internal abstract class TypedParameterSlot
{
    public abstract Type ValueType { get; }
    public abstract bool IsNull { get; }
    public abstract TypedParameterSlot Capture(CancellationToken cancellationToken);
}

internal sealed class ScalarParameterSlot<T>(T value) : TypedParameterSlot
{
    public T Value { get; } = value;
    public override Type ValueType => typeof(T);
    public override bool IsNull => Value is null;

    public override TypedParameterSlot Capture(CancellationToken cancellationToken) => this;
}

internal sealed class CollectionParameterSlot<T>(IReadOnlyList<T>? values) : TypedParameterSlot
{
    private const int MinimumDirectScanLength = 128;
    private const int MinimumIndexLength = 512;

    public IReadOnlyList<T>? Values { get; } = values;
    public override Type ValueType => typeof(IReadOnlyList<T>);
    public override bool IsNull => Values is null;

    public override TypedParameterSlot Capture(CancellationToken cancellationToken)
    {
        if (Values is null)
            return this;
        var captured = new T[Values.Count];
        var directScan =
            CapturedCollection<T>.IsIntegral
            || (captured.Length >= MinimumDirectScanLength && typeof(T) != typeof(int));
        var containsNull = false;
        for (var index = 0; index < captured.Length; index++)
        {
            if ((index & 127) == 0)
                cancellationToken.ThrowIfCancellationRequested();
            var value = Values[index];
            captured[index] = value;
            containsNull |= directScan && value is null;
        }
        cancellationToken.ThrowIfCancellationRequested();
        if (captured.Length >= MinimumIndexLength && (typeof(T) == typeof(int) || typeof(T) == typeof(string)))
            return new CollectionParameterSlot<T>(new IndexedParameterCollection<T>(captured, containsNull));

        if (typeof(T) == typeof(int) && captured is int[] integers)
            return new CollectionParameterSlot<int>(new CapturedInt32Collection(integers));

        return new CollectionParameterSlot<T>(
            directScan ? new CapturedCollection<T>(captured, containsNull) : new ReadOnlyCollection<T>(captured)
        );
    }
}

internal sealed class CapturedCollection<T>(T[] values, bool containsNull) : ReadOnlyCollection<T>(values)
{
    // Array.IndexOf uses the runtime's width-specific SIMD search for integral values.
    // Nullable and custom types retain ordered, three-valued comparison.
    internal static bool IsIntegral =>
        typeof(T) == typeof(long)
        || typeof(T) == typeof(ulong)
        || typeof(T) == typeof(uint)
        || typeof(T) == typeof(short)
        || typeof(T) == typeof(ushort)
        || typeof(T) == typeof(byte)
        || typeof(T) == typeof(sbyte);

    internal bool? Matches(T value)
    {
        if (IsIntegral)
            return Array.IndexOf((T[])Items, value) >= 0;

        var comparer = EqualityComparer<T>.Default;
        foreach (var item in (T[])Items)
        {
            if (item is not null && comparer.Equals(value, item))
                return true;
        }

        return containsNull ? null : false;
    }
}

internal sealed class CapturedInt32Collection(int[] values) : ReadOnlyCollection<int>(values)
{
    internal bool Matches(int value)
    {
        var integers = (int[])Items;
        return integers.Length switch
        {
            0 => false,
            1 => integers[0] == value,
            _ => integers.AsSpan().Contains(value),
        };
    }
}
