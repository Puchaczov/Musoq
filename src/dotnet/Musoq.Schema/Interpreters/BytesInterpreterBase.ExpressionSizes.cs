using System.Numerics;

namespace Musoq.Schema.Interpreters;

public abstract partial class BytesInterpreterBase<TOut>
{
    /// <summary>Evaluates a checked numeric size or position without truncating or substituting null.</summary>
    protected int ResolveExpressionSize<T>(Func<T?> readValue, ParseErrorCode errorCode = ParseErrorCode.InvalidSize)
        where T : struct, INumberBase<T>
    {
        try
        {
            var value = readValue();
            if (value.HasValue && IsNonnegativeInteger(value.Value))
                return int.CreateChecked(value.Value);
        }
        catch (OverflowException)
        {
            throw InvalidExpressionSize(errorCode);
        }
        throw InvalidExpressionSize(errorCode);
    }

    private static bool IsNonnegativeInteger<T>(T value)
        where T : struct, INumberBase<T> =>
        T.IsFinite(value) && T.IsInteger(value) && (!T.IsNegative(value) || T.IsZero(value));

    private ParseException InvalidExpressionSize(ParseErrorCode errorCode) =>
        ParseException.ForBytes(
            errorCode,
            SchemaName,
            _currentFieldName,
            ParsePosition,
            errorCode == ParseErrorCode.InvalidPosition
                ? "Position must be a non-negative representable integer."
                : "Size must be a non-negative representable integer."
        );
}
