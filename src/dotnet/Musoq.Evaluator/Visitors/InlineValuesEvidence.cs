using System.Collections.Generic;
using Musoq.Evaluator.Helpers;
using Musoq.Parser.Nodes;
using Musoq.Parser.Nodes.From;

namespace Musoq.Evaluator.Visitors;

internal static class InlineValuesEvidence
{
    private const int CandidatePairLimit = 4096;

    internal static bool IsUniqueLiteralKey(ValuesFromNode source, AccessColumnNode column)
    {
        if (
            source.Rows.Count == 0
            || source.Rows.Count > CandidatePairLimit
            || !string.Equals(source.Alias, column.Alias, StringComparison.OrdinalIgnoreCase)
        )
            return false;

        var index = FindColumn(source, column);
        var type = Nullable.GetUnderlyingType(column.ReturnType) ?? column.ReturnType;
        if (!IsLiteralKey(source, index, type))
            return false;

        var keys = new HashSet<object?>();
        foreach (var row in source.Rows)
            if (!keys.Add(Read(row, index)))
                return false;

        return true;
    }

    internal static bool HasNearestTie(SemanticAdvisoryContext context, JoinFromNode join)
    {
        if (!TryRead(join, out var left, out var right, out var keys, out var ordering) || ordering is not { } key)
            return false;

        foreach (var leftRow in left.Rows)
        {
            context.ThrowIfCancellationRequested();
            var nearest = (object?)null;
            var tied = false;
            var leftValue = Read(leftRow, key.Left);
            if (leftValue is null)
                continue;

            foreach (var rightRow in right.Rows)
            {
                var rightValue = Read(rightRow, key.Right);
                if (rightValue is null || !Matches(leftRow, rightRow, keys))
                    continue;

                var comparison = Compare(leftValue, rightValue);
                if (!Accepts(key.Operator, comparison))
                    continue;

                if (nearest is null || IsNearer(key.Operator, Compare(rightValue, nearest)))
                {
                    nearest = rightValue;
                    tied = false;
                }
                else if (Compare(rightValue, nearest) == 0)
                    tied = true;
            }

            if (tied)
                return true;
        }

        return false;
    }

    internal static bool RepeatsInput(SemanticAdvisoryContext context, JoinFromNode join, AccessColumnNode measure)
    {
        if (
            !TryRead(join, out var left, out var right, out var keys, out var ordering)
            || ordering is not null
            || keys.Count == 0
        )
            return false;

        var checkLeft = string.Equals(measure.Alias, left.Alias, StringComparison.OrdinalIgnoreCase);
        if (!checkLeft && !string.Equals(measure.Alias, right.Alias, StringComparison.OrdinalIgnoreCase))
            return false;

        var inputSource = checkLeft ? left : right;
        var measureIndex = FindColumn(inputSource, measure);
        if (measureIndex < 0)
            return false;
        var candidates = checkLeft ? right.Rows : left.Rows;
        foreach (var input in inputSource.Rows)
        {
            context.ThrowIfCancellationRequested();
            if (input.Fields[measureIndex].Expression is not ConstantValueNode { ObjValue: not null })
                continue;
            var found = false;
            foreach (var candidate in candidates)
            {
                if (!(checkLeft ? Matches(input, candidate, keys) : Matches(candidate, input, keys)))
                    continue;
                if (found)
                    return true;

                found = true;
            }
        }

        return false;
    }

    private static bool TryRead(
        JoinFromNode join,
        out ValuesFromNode left,
        out ValuesFromNode right,
        out List<Key> equalities,
        out Key? ordering
    )
    {
        left = null!;
        right = null!;
        equalities = [];
        ordering = null;
        if (
            join is not { Source: ValuesFromNode leftValues, With: ValuesFromNode rightValues }
            || leftValues.Rows.Count == 0
            || rightValues.Rows.Count == 0
            || (long)leftValues.Rows.Count * rightValues.Rows.Count > CandidatePairLimit
        )
            return false;

        left = leftValues;
        right = rightValues;
        foreach (var term in AdvisoryPredicateTerms.Flatten(join.Expression, alternatives: false))
        {
            if (ReadKey(term, left, right) is not { } key)
                return false;

            if (key.Operator == Comparison.Equal)
            {
                equalities.Add(key);
                continue;
            }

            if (ordering is not null)
                return false;

            ordering = key;
        }

        return true;
    }

    private static Key? ReadKey(Node term, ValuesFromNode left, ValuesFromNode right)
    {
        if (term is not BinaryNode { Left: AccessColumnNode first, Right: AccessColumnNode second })
            return null;

        var comparison = term switch
        {
            EqualityNode => Comparison.Equal,
            GreaterNode => Comparison.Greater,
            GreaterOrEqualNode => Comparison.GreaterOrEqual,
            LessNode => Comparison.Less,
            LessOrEqualNode => Comparison.LessOrEqual,
            _ => Comparison.Unsupported,
        };
        if (comparison == Comparison.Unsupported)
            return null;

        if (string.Equals(first.Alias, right.Alias, StringComparison.OrdinalIgnoreCase))
        {
            (first, second) = (second, first);
            comparison = Reverse(comparison);
        }
        if (
            !string.Equals(first.Alias, left.Alias, StringComparison.OrdinalIgnoreCase)
            || !string.Equals(second.Alias, right.Alias, StringComparison.OrdinalIgnoreCase)
        )
            return null;

        var type = Nullable.GetUnderlyingType(first.ReturnType) ?? first.ReturnType;
        if (
            type != (Nullable.GetUnderlyingType(second.ReturnType) ?? second.ReturnType)
            || (
                type != typeof(string) && type != typeof(decimal) && !AdvisoryNumericFacts.IntegralDomain(type).HasValue
            )
        )
            return null;

        var leftIndex = FindColumn(left, first);
        var rightIndex = FindColumn(right, second);
        return IsLiteralKey(left, leftIndex, type) && IsLiteralKey(right, rightIndex, type)
            ? new Key(leftIndex, rightIndex, comparison)
            : null;
    }

    private static int FindColumn(ValuesFromNode source, AccessColumnNode column)
    {
        var fields = source.Rows[0].Fields;
        for (var i = 0; i < fields.Count; i++)
            if (string.Equals(fields[i].Name, column.Name, StringComparison.OrdinalIgnoreCase))
                return i;
        return -1;
    }

    private static bool IsLiteralKey(ValuesFromNode source, int index, Type type)
    {
        if (index < 0)
            return false;

        foreach (var row in source.Rows)
        {
            var expression = row.Fields[index].Expression;
            if (expression is NullNode)
                continue;
            if (expression is not ConstantValueNode constant || constant.ObjValue?.GetType() != type)
                return false;
        }

        return true;
    }

    private static object? Read(ValuesRowNode row, int index) =>
        row.Fields[index].Expression is NullNode ? null : ((ConstantValueNode)row.Fields[index].Expression).ObjValue;

    private static bool Matches(ValuesRowNode left, ValuesRowNode right, List<Key> keys)
    {
        foreach (var key in keys)
        {
            var leftValue = Read(left, key.Left);
            var rightValue = Read(right, key.Right);
            if (leftValue is null || rightValue is null || Compare(leftValue, rightValue) != 0)
                return false;
        }
        return true;
    }

    private static int Compare(object left, object right) => RowOrderingComparison.CompareValues(left, right, false, 0);

    private static Comparison Reverse(Comparison comparison) =>
        comparison switch
        {
            Comparison.Greater => Comparison.Less,
            Comparison.GreaterOrEqual => Comparison.LessOrEqual,
            Comparison.Less => Comparison.Greater,
            Comparison.LessOrEqual => Comparison.GreaterOrEqual,
            _ => comparison,
        };

    private static bool Accepts(Comparison comparison, int value) =>
        comparison switch
        {
            Comparison.Greater => value > 0,
            Comparison.GreaterOrEqual => value >= 0,
            Comparison.Less => value < 0,
            Comparison.LessOrEqual => value <= 0,
            _ => false,
        };

    private static bool IsNearer(Comparison comparison, int value) =>
        comparison is Comparison.Greater or Comparison.GreaterOrEqual ? value > 0 : value < 0;

    private readonly record struct Key(int Left, int Right, Comparison Operator);

    private enum Comparison
    {
        Unsupported,
        Equal,
        Greater,
        GreaterOrEqual,
        Less,
        LessOrEqual,
    }
}

internal static class AdvisoryPredicateTerms
{
    internal static IEnumerable<Node> Flatten(Node predicate, bool alternatives)
    {
        var pending = new Stack<Node>();
        pending.Push(predicate);
        while (pending.TryPop(out var term))
        {
            if (alternatives ? term is OrNode : term is AndNode)
            {
                var binary = (BinaryNode)term;
                pending.Push(binary.Right);
                pending.Push(binary.Left);
                continue;
            }

            yield return term;
        }
    }
}
