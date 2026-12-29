namespace Musoq.Runtime;

/// <summary>Two immutable field values owned by one reusable text reader.</summary>
public struct TextSliceCache
{
    private string? _first;
    private string? _second;

    public string Materialize(ReadOnlySpan<char> slice)
    {
        if (slice.Length > 64)
            return slice.ToString();
        if (_first is { } first && slice.SequenceEqual(first))
            return first;
        if (_second is { } second && slice.SequenceEqual(second))
            return second;

        _second = _first;
        return _first = slice.ToString();
    }
}
