using System.Text.Json;
using Musoq.Runtime;
using Musoq.Runtime.Tables;
using Musoq.Schema;

namespace Musoq.Benchmarks;

internal struct ProbeHash : IColumnValueVisitor
{
    internal long Value { get; private set; }

    public void Visit<T>(int columnIndex, in T value)
    {
        long cell;
        if (typeof(T) == typeof(int?))
            cell = TypedColumnRead.Read<int?, T>(value) ?? -1;
        else
            cell = value switch
            {
                int number => number,
                decimal amount => amount.GetHashCode(),
                string text => Hash(text),
                _ => throw new InvalidOperationException("Unexpected projection type."),
            };
        Value = unchecked(Value * 31 + columnIndex + cell);
    }

    private static long Hash(string text)
    {
        long hash = 1;
        foreach (var c in text)
            hash = unchecked(hash * 31 + c);
        return hash;
    }
}

internal struct HashConsumer(int limit) : IQueryValueConsumer
{
    private ProbeHash _hash;
    internal int Count { get; private set; }
    internal readonly long Value => _hash.Value;

    public void Visit<T>(int columnIndex, in T value) => _hash.Visit(columnIndex, value);

    public bool EndRow() => ++Count < limit;
}

internal struct JsonConsumer(Utf8JsonWriter writer, int limit) : IQueryValueConsumer
{
    internal int Count { get; private set; }

    public void Visit<T>(int columnIndex, in T value)
    {
        if (columnIndex == 0)
            writer.WriteStartArray();

        if (typeof(T) == typeof(int?))
        {
            if (TypedColumnRead.Read<int?, T>(value) is { } optional)
                writer.WriteNumberValue(optional);
            else
                writer.WriteNullValue();
            return;
        }

        switch (value)
        {
            case int n:
                writer.WriteNumberValue(n);
                break;
            case string text:
                writer.WriteStringValue(text);
                break;
            case decimal amount:
                writer.WriteNumberValue(amount);
                break;
            default:
                throw new InvalidOperationException("Unexpected projection type.");
        }
    }

    public bool EndRow()
    {
        writer.WriteEndArray();
        return ++Count < limit;
    }
}
