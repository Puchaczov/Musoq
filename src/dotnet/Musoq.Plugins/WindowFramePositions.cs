namespace Musoq.Plugins;

/// <summary>One inclusive frame endpoint for each row in partition order.</summary>
public readonly ref struct WindowFramePositions
{
    private readonly ReadOnlySpan<int> _values;
    private readonly int? _offset;
    private readonly bool _start;

    internal WindowFramePositions(ReadOnlySpan<int> values)
    {
        _values = values;
        Length = values.Length;
    }

    internal WindowFramePositions(int length, int? offset, bool start)
    {
        Length = length;
        _offset = offset;
        _start = start;
    }

    /// <summary>Gets the number of ordered rows.</summary>
    public int Length { get; }

    /// <summary>Gets the endpoint. A start past the last row or an end before zero denotes an empty frame.</summary>
    public int this[int position]
    {
        get
        {
            if (!_values.IsEmpty)
                return _values[position];
            if ((uint)position >= (uint)Length)
                throw new IndexOutOfRangeException();
            if (_offset is not { } offset)
                return _start ? 0 : Length - 1;
            if (offset <= 0)
                return _start ? Math.Max(0, position + offset) : position + offset;

            // Limit the distance first so a large FOLLOWING offset cannot overflow.
            var limit = _start ? Length : Length - 1;
            return position + Math.Min(offset, limit - position);
        }
    }
}
