using System.Globalization;
using System.Numerics;

namespace Musoq.Evaluator.Visitors;

internal static class ConstantOperatorEvaluator
{
    internal static object EvaluateNumeric(ConstantOperatorKind operation, object left, object right, Type resultType)
    {
        resultType = Nullable.GetUnderlyingType(resultType) ?? resultType;
        var culture = CultureInfo.InvariantCulture;
        if (resultType == typeof(decimal))
            return Arithmetic(operation, Convert.ToDecimal(left, culture), Convert.ToDecimal(right, culture));
        if (resultType == typeof(double))
            return Arithmetic(operation, Convert.ToDouble(left, culture), Convert.ToDouble(right, culture));
        if (resultType == typeof(float))
            return Arithmetic(operation, Convert.ToSingle(left, culture), Convert.ToSingle(right, culture));
        if (resultType == typeof(ulong))
            return Integral(operation, Convert.ToUInt64(left, culture), right);
        if (resultType == typeof(long))
            return Integral(operation, Convert.ToInt64(left, culture), right);
        if (resultType == typeof(uint))
            return Integral(operation, Convert.ToUInt32(left, culture), right);
        return Integral(operation, Convert.ToInt32(left, culture), right);
    }

    private static T Integral<T>(ConstantOperatorKind operation, T left, object right)
        where T : struct, IBinaryInteger<T>
    {
        if (operation is ConstantOperatorKind.LeftShift or ConstantOperatorKind.RightShift)
        {
            var count = right is ulong unsigned
                ? unchecked((int)unsigned)
                : unchecked((int)Convert.ToInt64(right, CultureInfo.InvariantCulture));
            return operation == ConstantOperatorKind.LeftShift ? left << count : left >> count;
        }

        var operand = (T)Convert.ChangeType(right, typeof(T), CultureInfo.InvariantCulture);
        return operation switch
        {
            ConstantOperatorKind.BitwiseAnd => left & operand,
            ConstantOperatorKind.BitwiseOr => left | operand,
            ConstantOperatorKind.BitwiseXor => left ^ operand,
            _ => Arithmetic(operation, left, operand),
        };
    }

    private static T Arithmetic<T>(ConstantOperatorKind operation, T left, T right)
        where T : INumber<T> =>
        operation switch
        {
            ConstantOperatorKind.Add => checked(left + right),
            ConstantOperatorKind.Subtract => checked(left - right),
            ConstantOperatorKind.Multiply => checked(left * right),
            ConstantOperatorKind.Divide => left / right,
            ConstantOperatorKind.Modulo => left % right,
            _ => throw new ArgumentOutOfRangeException(nameof(operation), operation, null),
        };

    public static int? CompareValues(object? left, object? right)
    {
        if (left == null && right == null)
            return 0;

        if (left == null)
            return -1;

        if (right == null)
            return 1;

        if (left is string leftText && right is string rightText)
            return string.CompareOrdinal(leftText, rightText);

        if (IsNumeric(left) && IsNumeric(right))
        {
            // An unordered pair fails equality and every ordered comparison, and satisfies inequality.
            if (IsNaN(left) || IsNaN(right))
                return null;

            if (left is not decimal && right is not decimal)
            {
                if (left is double || right is double)
                    return Convert
                        .ToDouble(left, CultureInfo.InvariantCulture)
                        .CompareTo(Convert.ToDouble(right, CultureInfo.InvariantCulture));
                if (left is float || right is float)
                    return Convert
                        .ToSingle(left, CultureInfo.InvariantCulture)
                        .CompareTo(Convert.ToSingle(right, CultureInfo.InvariantCulture));
            }

            var leftValue = Convert.ToDecimal(left, CultureInfo.InvariantCulture);
            var rightValue = Convert.ToDecimal(right, CultureInfo.InvariantCulture);
            return leftValue.CompareTo(rightValue);
        }

        if (left is IComparable comparable && left.GetType().IsInstanceOfType(right))
            return comparable.CompareTo(right);

        return string.CompareOrdinal(left.ToString(), right.ToString());
    }

    private static bool IsNaN(object value) =>
        value is double doubleValue && double.IsNaN(doubleValue)
        || value is float singleValue && float.IsNaN(singleValue);

    internal static bool IsNonFloatingZero(object left, object right) =>
        left is not (float or double)
        && right is not (float or double)
        && IsNumeric(right)
        && Convert.ToDecimal(right, CultureInfo.InvariantCulture) == 0m;

    public static bool IsNumeric(object value)
    {
        return value is byte or sbyte or short or ushort or int or uint or long or ulong or float or double or decimal;
    }

    public static bool IsInteger(object value)
    {
        return value is byte or sbyte or short or ushort or int or uint or long or ulong;
    }
}
