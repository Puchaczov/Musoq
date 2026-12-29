namespace Musoq.Runtime;

/// <summary>Checked global sums of one Int64 column plus several fixed signed constants.</summary>
public sealed class IntegralOffsetSums
{
    private readonly long[] _offsets;
    private readonly long _minimum;
    private readonly long _maximum;
    private readonly long _lowestInput;
    private readonly long _highestInput;
    private long _lower;
    private long _upper;
    private long _count;
    private long[]? _individual;

    public IntegralOffsetSums(ReadOnlySpan<long> offsets)
    {
        if (offsets.IsEmpty)
            throw new ArgumentException("Expected at least one offset.", nameof(offsets));

        _offsets = offsets.ToArray();
        _minimum = _maximum = offsets[0];
        foreach (var offset in offsets)
        {
            _minimum = Math.Min(_minimum, offset);
            _maximum = Math.Max(_maximum, offset);
        }
        _lowestInput = long.MinValue - Math.Min(0, _minimum);
        _highestInput = long.MaxValue - Math.Max(0, _maximum);
    }

    public bool HasValue => _count != 0 || _individual != null;

    public long GetSum(int index) => _individual is { } values ? values[index] : Interpolate(_offsets[index]);

    public void Add(long? input)
    {
        if (input is not { } value)
            return;

        if (_individual != null || value < _lowestInput || value > _highestInput || _count == long.MaxValue)
        {
            AddIndividually(value);
            return;
        }

        // Every prefix sum is linear in the offset. Checking both endpoints on
        // every row preserves intermediate overflow even if later rows cancel it.
        _lower = checked(_lower + (value + _minimum));
        _upper = checked(_upper + (value + _maximum));
        _count++;
    }

    private long Interpolate(long offset) => checked((long)(_lower + (Int128)_count * ((Int128)offset - _minimum)));

    private void AddIndividually(long value)
    {
        if (_individual == null)
        {
            _individual = new long[_offsets.Length];
            for (var i = 0; i < _offsets.Length; i++)
                _individual[i] = Interpolate(_offsets[i]);
        }

        // The row expression uses ordinary Int64 addition, then SUM performs
        // a checked update. A wrapped expression breaks linearity permanently.
        for (var i = 0; i < _offsets.Length; i++)
        {
            var term = unchecked(value + _offsets[i]);
            _individual[i] = checked(_individual[i] + term);
        }
    }
}
