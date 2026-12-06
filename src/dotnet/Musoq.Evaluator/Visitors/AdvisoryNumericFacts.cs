using Musoq.Parser.Nodes;

namespace Musoq.Evaluator.Visitors;

internal static class AdvisoryNumericFacts
{
    internal static NumericCondition? GetCondition(
        SemanticAdvisoryContext context,
        PredicateConstantResolver resolver,
        Node expression
    )
    {
        if (expression is not (EqualityNode or GreaterNode or GreaterOrEqualNode or LessNode or LessOrEqualNode))
            return null;

        var comparison = (BinaryNode)expression;
        if (comparison.Left is AccessColumnNode left)
            return GetCondition(context, resolver, left, comparison.Right, comparison, reversed: false);
        if (comparison.Right is AccessColumnNode right)
            return GetCondition(context, resolver, right, comparison.Left, comparison, reversed: true);
        return null;
    }

    private static NumericCondition? GetCondition(
        SemanticAdvisoryContext context,
        PredicateConstantResolver resolver,
        AccessColumnNode column,
        Node operand,
        BinaryNode comparison,
        bool reversed
    )
    {
        if (!TryNumber(resolver.Resolve(operand), out var value) || !context.IsStableColumn(column))
            return null;

        var type = Nullable.GetUnderlyingType(column.ReturnType) ?? column.ReturnType;
        var integral = IntegralDomain(type);
        var domain =
            integral ?? (type == typeof(decimal) ? new NumericInterval(decimal.MinValue, decimal.MaxValue) : null);
        if (domain is not { } valid || integral.HasValue && decimal.Truncate(value) != value)
            return null;

        var lower = comparison is GreaterNode or GreaterOrEqualNode;
        if (reversed)
            lower = !lower;
        var inclusive = comparison is GreaterOrEqualNode or LessOrEqualNode;
        var constraint =
            comparison is EqualityNode
                ? new NumericInterval(value, value)
                : CreateBound(value, lower, inclusive, integral.HasValue);
        return new NumericCondition(column, valid, constraint);
    }

    private static NumericInterval CreateBound(decimal value, bool lower, bool inclusive, bool integral)
    {
        // Integral source carriers fit comfortably inside Decimal, including UInt64.
        if (integral && !inclusive && value is > decimal.MinValue and < decimal.MaxValue)
        {
            value += lower ? 1 : -1;
            inclusive = true;
        }

        return lower
            ? new NumericInterval(value, decimal.MaxValue, inclusive)
            : new NumericInterval(decimal.MinValue, value, true, inclusive);
    }

    internal static NumericInterval? IntegralDomain(Type type)
    {
        if (type == typeof(int))
            return new(int.MinValue, int.MaxValue);
        if (type == typeof(long))
            return new(long.MinValue, long.MaxValue);
        if (type == typeof(byte))
            return new(byte.MinValue, byte.MaxValue);
        if (type == typeof(short))
            return new(short.MinValue, short.MaxValue);
        if (type == typeof(sbyte))
            return new(sbyte.MinValue, sbyte.MaxValue);
        if (type == typeof(ushort))
            return new(ushort.MinValue, ushort.MaxValue);
        if (type == typeof(uint))
            return new(uint.MinValue, uint.MaxValue);
        if (type == typeof(ulong))
            return new(ulong.MinValue, ulong.MaxValue);
        return null;
    }

    internal static bool TryNumber(Node? expression, out decimal value) =>
        TryNumber((expression as ConstantValueNode)?.ObjValue, out value);

    internal static bool TryNumber(object? value, out decimal result)
    {
        switch (value)
        {
            case sbyte number:
                result = number;
                return true;
            case byte number:
                result = number;
                return true;
            case short number:
                result = number;
                return true;
            case ushort number:
                result = number;
                return true;
            case int number:
                result = number;
                return true;
            case uint number:
                result = number;
                return true;
            case long number:
                result = number;
                return true;
            case ulong number:
                result = number;
                return true;
            case decimal number:
                result = number;
                return true;
            default:
                result = default;
                return false;
        }
    }

    internal static bool SameColumn(AccessColumnNode left, AccessColumnNode right) =>
        left.ReturnType == right.ReturnType
        && string.Equals(left.Alias, right.Alias, StringComparison.Ordinal)
        && string.Equals(left.Name, right.Name, StringComparison.Ordinal)
        && left.SourceColumnIndex == right.SourceColumnIndex;
}

internal readonly record struct NumericCondition(
    AccessColumnNode Column,
    NumericInterval Domain,
    NumericInterval Constraint
)
{
    internal NumericInterval InDomain => Domain.Intersect(Constraint);
}

internal readonly record struct NumericInterval(
    decimal Lower,
    decimal Upper,
    bool IncludeLower = true,
    bool IncludeUpper = true
)
{
    internal bool IsEmpty => Lower > Upper || Lower == Upper && (!IncludeLower || !IncludeUpper);

    internal NumericInterval Intersect(NumericInterval other) =>
        new(
            Math.Max(Lower, other.Lower),
            Math.Min(Upper, other.Upper),
            (Lower < other.Lower || IncludeLower) && (other.Lower < Lower || other.IncludeLower),
            (Upper > other.Upper || IncludeUpper) && (other.Upper > Upper || other.IncludeUpper)
        );
}
