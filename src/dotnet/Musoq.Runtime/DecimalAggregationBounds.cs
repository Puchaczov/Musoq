using System.Runtime.CompilerServices;

namespace Musoq.Runtime;

/// <summary>
/// Proves exact decimal addition for every subset by bounding the absolute coefficient
/// at the largest observed scale. The bound also covers serial prefixes before cancellation.
/// </summary>
public struct DecimalAggregationBounds
{
    private decimal _maximum;
    private ulong _coefficient;
    private byte _scale;
    private long _count;
    private long _capacity;
    private bool _wide;
    private bool _serial;

    internal static DecimalAggregationBounds Serial => new() { _serial = true };

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool TryInclude(decimal? input) => !input.HasValue || TryInclude(input.GetValueOrDefault());

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool TryInclude(decimal current)
    {
        if (_serial)
            return true;

        // While every absolute coefficient fits in 64 bits at the common scale,
        // up to UInt32.MaxValue contributions fit in 96 bits. Defer the full proof.
        if (!_wide && _count < uint.MaxValue)
        {
            DecimalBits parts = default;
            decimal.GetBits(current, parts);
            if (parts[2] == 0 && IncludeCoefficient((uint)parts[0] | ((ulong)(uint)parts[1] << 32), current.Scale))
            {
                _count++;
                return true;
            }
        }
        return IncludeWide(current);
    }

    [InlineArray(4)]
    private struct DecimalBits
    {
        private int _element;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private bool IncludeCoefficient(ulong value, byte scale)
    {
        if (scale == _scale)
        {
            _coefficient = Math.Max(value, _coefficient);
            return true;
        }

        return Rescale(value, scale);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private bool Rescale(ulong value, byte scale)
    {
        if (_coefficient == 0 && scale > _scale)
        {
            _scale = scale;
            _coefficient = value;
            return true;
        }

        // Larger shifts and products leave the compact representation. No precision is discarded.
        ReadOnlySpan<uint> powers = [1, 10, 100, 1000, 10000, 100000, 1000000, 10000000, 100000000, 1000000000];
        var delta = Math.Abs(scale - _scale);
        if (delta >= powers.Length)
            return false;
        var lowerScaleCoefficient = scale > _scale ? _coefficient : value;
        if (Math.BigMul(lowerScaleCoefficient, powers[delta], out var product) != 0)
            return false;
        _coefficient = Math.Max(product, scale > _scale ? value : _coefficient);
        _scale = Math.Max(_scale, scale);
        return true;
    }

    private readonly decimal Maximum =>
        _wide ? _maximum : new decimal((int)_coefficient, (int)(_coefficient >> 32), 0, false, _scale);

    private bool IncludeWide(decimal current)
    {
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
        var magnitude = source.Maximum;
        if (source._scale > _scale || magnitude > _maximum || _capacity == 0)
            Widen(magnitude, source._scale);
        if (source._count > _capacity - _count)
            return false;
        _count += source._count;
        return true;
    }

    private void Widen(decimal magnitude, byte scale)
    {
        _maximum = decimal.Max(Maximum, magnitude);
        _scale = Math.Max(_scale, scale);
        _wide = true;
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
