using System.Collections.Generic;
using Musoq.Evaluator.IR.Analysis;
using Musoq.Evaluator.IR.Expressions;
using Musoq.Evaluator.IR.Logical.Nodes;
using Musoq.Evaluator.IR.Physical;
using ColumnRefExtractor = Musoq.Evaluator.IR.Expressions.ColumnRefExtractor;

namespace Musoq.Evaluator.IR.Planning;

internal static partial class PhysicalStrategyRules
{
    private static SortMergeJoinDecomposition? TryDecomposeSortMergeJoin(
        JoinKind kind,
        IrExpression predicate,
        PhysicalNode left,
        PhysicalNode right
    )
    {
        if (
            kind
                is not (
                    JoinKind.Inner
                    or JoinKind.FullOuter
                    or JoinKind.LeftSemi
                    or JoinKind.LeftAntiSemi
                    or JoinKind.LeftMark
                    or JoinKind.LeftSingle
                )
            || predicate == null
        )
            return null;

        if (
            kind == JoinKind.FullOuter
            && (!ExpressionStabilityAnalyzer.IsStable(predicate) || !IsSafeFullOuterRangePredicate(predicate))
        )
            return null;

        var leftAliases = CollectAliases(left);
        var rightAliases = CollectAliases(right);

        var leftPartitionKeys = new List<IrExpression>();
        var rightPartitionKeys = new List<IrExpression>();
        CollectHashJoinConditions(
            predicate,
            leftAliases,
            rightAliases,
            leftPartitionKeys,
            rightPartitionKeys,
            [],
            allowConstantKeys: false
        );

        return TryFindSortMergeCondition(predicate, leftAliases, rightAliases, out var key)
            ? new SortMergeJoinDecomposition(
                key.LeftKey,
                key.RightKey,
                key.ComparisonKind,
                RangeJoinResidual(kind, predicate),
                [.. leftPartitionKeys],
                [.. rightPartitionKeys]
            )
            : null;
    }

    private static bool TryFindSortMergeCondition(
        IrExpression expression,
        HashSet<string> leftAliases,
        HashSet<string> rightAliases,
        out NormalizedSortMergeKey key
    )
    {
        if (expression is BinaryOp { Kind: BinaryOpKind.And } and)
        {
            if (TryFindSortMergeCondition(and.Left, leftAliases, rightAliases, out key))
                return true;

            return TryFindSortMergeCondition(and.Right, leftAliases, rightAliases, out key);
        }

        if (expression is BinaryOp range && TryNormalizeSortMergeRange(range, leftAliases, rightAliases, out key))
        {
            return true;
        }

        key = default;
        return false;
    }

    private static bool TryNormalizeSortMergeRange(
        BinaryOp range,
        HashSet<string> leftAliases,
        HashSet<string> rightAliases,
        out NormalizedSortMergeKey key
    )
    {
        if (!IsSortMergeRangeKind(range.Kind))
        {
            key = default;
            return false;
        }

        var leftSide = ClassifyJoinSide(range.Left, leftAliases, rightAliases);
        var rightSide = ClassifyJoinSide(range.Right, leftAliases, rightAliases);
        var (leftKey, rightKey) = ComparisonOperandBinding.NormalizeMixedDecimalKeys(range.Left, range.Right);

        if (
            leftSide == JoinExpressionSide.Left
            && rightSide == JoinExpressionSide.Right
            && CanCompareSortMergeKeys(leftKey.ReturnType, rightKey.ReturnType)
        )
        {
            key = new NormalizedSortMergeKey(leftKey, rightKey, range.Kind);
            return true;
        }

        if (
            leftSide == JoinExpressionSide.Right
            && rightSide == JoinExpressionSide.Left
            && CanCompareSortMergeKeys(leftKey.ReturnType, rightKey.ReturnType)
        )
        {
            key = new NormalizedSortMergeKey(rightKey, leftKey, ReverseComparisonKind(range.Kind));
            return true;
        }

        key = default;
        return false;
    }

    private static JoinExpressionSide ClassifyJoinSide(
        IrExpression expression,
        HashSet<string> leftAliases,
        HashSet<string> rightAliases
    )
    {
        var columns = ColumnRefExtractor.Extract(expression);
        var hasLeft = ReferencesAliases(columns, leftAliases);
        var hasRight = ReferencesAliases(columns, rightAliases);

        return (hasLeft, hasRight) switch
        {
            (true, false) => JoinExpressionSide.Left,
            (false, true) => JoinExpressionSide.Right,
            (false, false) => JoinExpressionSide.Constant,
            _ => JoinExpressionSide.Mixed,
        };
    }

    private static bool CanCompareSortMergeKeys(Type leftType, Type rightType)
    {
        leftType = Nullable.GetUnderlyingType(leftType) ?? leftType;
        rightType = Nullable.GetUnderlyingType(rightType) ?? rightType;

        return leftType == rightType && leftType != typeof(object) && typeof(IComparable).IsAssignableFrom(leftType);
    }

    private static BinaryOpKind ReverseComparisonKind(BinaryOpKind kind)
    {
        return kind switch
        {
            BinaryOpKind.GreaterThan => BinaryOpKind.LessThan,
            BinaryOpKind.GreaterOrEqual => BinaryOpKind.LessOrEqual,
            BinaryOpKind.LessThan => BinaryOpKind.GreaterThan,
            BinaryOpKind.LessOrEqual => BinaryOpKind.GreaterOrEqual,
            _ => throw new ArgumentOutOfRangeException(
                nameof(kind),
                kind,
                "Only range comparison kinds can be reversed."
            ),
        };
    }
}
