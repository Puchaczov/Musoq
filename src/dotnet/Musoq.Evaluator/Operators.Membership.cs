using System.Numerics;
using Musoq.Evaluator.IR.Expressions;

namespace Musoq.Evaluator;

public partial class Operators
{
    public static bool SqlTextEquals(char? character, string? text) => text is { Length: 1 } && character == text[0];

    public static bool SqlTextEquals(string? text, char? character) => SqlTextEquals(character, text);

    public static bool SqlDecimalEquals<TFloating>(decimal? number, TFloating? floating)
        where TFloating : struct, IFloatingPointIeee754<TFloating>
    {
        if (!number.HasValue || !floating.HasValue)
            return number.HasValue == floating.HasValue;

        return ToComparisonDecimal(floating) == number;
    }

    public static bool SqlDecimalEquals<TFloating>(TFloating? floating, decimal? number)
        where TFloating : struct, IFloatingPointIeee754<TFloating> => SqlDecimalEquals(number, floating);

    /// <summary>Applies an ordinary SQL comparison to decimal and floating-point operands.</summary>
    public static bool? SqlCompareDecimalFloating<TFloating>(decimal? left, TFloating? right, BinaryOpKind operation)
        where TFloating : struct, IFloatingPointIeee754<TFloating>
    {
        if (!left.HasValue || !right.HasValue)
            return null;
        if (TFloating.IsNaN(right.Value))
            return operation == BinaryOpKind.NotEqual;
        if (ToComparisonDecimal(right) is not { } converted)
            return null;

        return ApplyDecimalFloatingComparison(left.Value.CompareTo(converted), operation);
    }

    /// <summary>Applies an ordinary SQL comparison to floating-point and decimal operands.</summary>
    public static bool? SqlCompareDecimalFloating<TFloating>(TFloating? left, decimal? right, BinaryOpKind operation)
        where TFloating : struct, IFloatingPointIeee754<TFloating> =>
        SqlCompareDecimalFloating(
            right,
            left,
            operation switch
            {
                BinaryOpKind.GreaterThan => BinaryOpKind.LessThan,
                BinaryOpKind.LessThan => BinaryOpKind.GreaterThan,
                BinaryOpKind.GreaterOrEqual => BinaryOpKind.LessOrEqual,
                BinaryOpKind.LessOrEqual => BinaryOpKind.GreaterOrEqual,
                _ => operation,
            }
        );

    private static bool ApplyDecimalFloatingComparison(int order, BinaryOpKind operation) =>
        operation switch
        {
            BinaryOpKind.Equal => order == 0,
            BinaryOpKind.NotEqual => order != 0,
            BinaryOpKind.GreaterThan => order > 0,
            BinaryOpKind.LessThan => order < 0,
            BinaryOpKind.GreaterOrEqual => order >= 0,
            BinaryOpKind.LessOrEqual => order <= 0,
            _ => throw new ArgumentOutOfRangeException(nameof(operation), operation, null),
        };

    public static decimal? ToComparisonDecimal<TFloating>(TFloating? floating)
        where TFloating : struct, IFloatingPointIeee754<TFloating>
    {
        var value = floating.GetValueOrDefault();
        // Decimal.MaxValue rounds up to 2^96 in both supported floating formats.
        var limit = TFloating.CreateChecked(decimal.MaxValue);
        return floating.HasValue && value > -limit && value < limit ? decimal.CreateChecked(value) : null;
    }

    /// <summary>Applies SQL null admission to a planner-selected constant membership lookup.</summary>
    public static bool? SqlIn<T>(T value, Func<T, bool> contains, bool hasNull)
    {
        ArgumentNullException.ThrowIfNull(contains);
        if (value is null)
            return null;
        if (contains(value))
            return true;
        return hasNull ? null : false;
    }
}
