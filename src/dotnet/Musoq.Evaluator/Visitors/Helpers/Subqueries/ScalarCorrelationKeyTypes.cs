using Musoq.Parser.Nodes;

namespace Musoq.Evaluator.Visitors.Helpers.Subqueries;

internal static class ScalarCorrelationKeyTypes
{
    internal static bool RequiresPerBinding(Node predicate, string innerAlias)
    {
        if (!HasMixedComparison(predicate))
            return false;

        var hasPartition = false;
        foreach (var clause in SubqueryCorrelationUtilities.SplitConjuncts(predicate))
        {
            if (clause is not BinaryNode { Left.ReturnType: { } left, Right.ReturnType: { } right } comparison)
                continue;
            left = Nullable.GetUnderlyingType(left) ?? left;
            right = Nullable.GetUnderlyingType(right) ?? right;
            if (left != right)
            {
                if (clause is not EqualityNode || !CompareExactly(left, right))
                    return true;
            }
            else if (
                clause is EqualityNode
                && comparison.Left is AccessColumnNode first
                && comparison.Right is AccessColumnNode second
                && !string.IsNullOrEmpty(first.Alias)
                && !string.IsNullOrEmpty(second.Alias)
                && string.Equals(first.Alias, innerAlias, StringComparison.OrdinalIgnoreCase)
                    != string.Equals(second.Alias, innerAlias, StringComparison.OrdinalIgnoreCase)
            )
                hasPartition = true;
        }

        // Without an independent, same-type equality, LeftSingle has no native hash partition.
        return !hasPartition;
    }

    private static bool HasMixedComparison(Node predicate) =>
        predicate switch
        {
            AndNode and => HasMixedComparison(and.Left) || HasMixedComparison(and.Right),
            BinaryNode { Left.ReturnType: { } left, Right.ReturnType: { } right }
                when predicate is EqualityNode or GreaterNode or GreaterOrEqualNode or LessNode or LessOrEqualNode => (
                Nullable.GetUnderlyingType(left) ?? left
            ) != (Nullable.GetUnderlyingType(right) ?? right),
            _ => false,
        };

    private static bool CompareExactly(Type left, Type right)
    {
        var leftIntegral = BinaryOperatorTypeRules.IsIntegralType(left);
        var rightIntegral = BinaryOperatorTypeRules.IsIntegralType(right);
        if (leftIntegral && rightIntegral)
            return true;
        if (!leftIntegral && !rightIntegral)
            return left == typeof(float) && right == typeof(double) || left == typeof(double) && right == typeof(float);
        var integer = leftIntegral ? left : right;
        var other = leftIntegral ? right : left;
        return other == typeof(decimal)
            || other == typeof(double) && integer != typeof(long) && integer != typeof(ulong)
            || other == typeof(float)
                && (
                    integer == typeof(sbyte)
                    || integer == typeof(byte)
                    || integer == typeof(short)
                    || integer == typeof(ushort)
                );
    }
}
