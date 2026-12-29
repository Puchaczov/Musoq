using System.Runtime.CompilerServices;

namespace Musoq.Runtime;

/// <summary>
/// Proves exact decimal addition for every subset by bounding the absolute coefficient
/// at the largest observed scale. The bound also covers serial prefixes before cancellation.
/// </summary>
public struct DecimalAggregationBounds
{
    private decimal _maximum;
    private byte _scale;
    private long _count;
    private long _capacity;
    private bool _serial;

    internal static DecimalAggregationBounds Serial => new() { _serial = true };

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool TryInclude(decimal? input)
    {
        if (_serial || !input.HasValue)
            return true;
        var current = input.GetValueOrDefault();
        var magnitude = decimal.Abs(current);
        if (current.Scale > _scale || magnitude > _maximum || _capacity == 0)
            Widen(magnitude, current.Scale);
        if (_count >= _capacity)
            return false;
        _count++;
        return true;
    }

    internal bool TryCombine(in DecimalAggregationBounds source)
    {
        if (source._count == 0)
            return true;
        if (source._scale > _scale || source._maximum > _maximum || _capacity == 0)
            Widen(source._maximum, source._scale);
        if (source._count > _capacity - _count)
            return false;
        _count += source._count;
        return true;
    }

    private void Widen(decimal magnitude, byte scale)
    {
        _maximum = decimal.Max(_maximum, magnitude);
        _scale = Math.Max(_scale, scale);
        _capacity = MaximumContributions(_maximum, _scale);
    }

    private static long MaximumContributions(decimal maximum, byte scale)
    {
        // A 32-bit coefficient times any positive Int64 count needs at most 95 bits.
        if (maximum <= new decimal(-1, 0, 0, false, scale))
            return long.MaxValue;

        Span<int> bits = stackalloc int[4];
        decimal.GetBits(maximum, bits);
        var coefficient = (UInt128)(uint)bits[0] | (UInt128)(uint)bits[1] << 32 | (UInt128)(uint)bits[2] << 64;
        // Divide the limit instead of multiplying the coefficient. Even a scale delta of 28 stays in range.
        var limit = ((UInt128.One << 96) - 1) / coefficient;
        for (var index = maximum.Scale; index < scale; index++)
            limit /= 10;
        return limit >= long.MaxValue ? long.MaxValue : (long)limit;
    }
}
