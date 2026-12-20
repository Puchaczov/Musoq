using System.Collections.Generic;
using System.Linq;
using Musoq.Evaluator.IR.Expressions;
using Musoq.Evaluator.IR.SourcePlanning;
using Musoq.Schema;

namespace Musoq.Evaluator.IR.Planning;

internal static partial class SourcePredicatePlanner
{
    private static PredicateConversionResult PlanAtBoundary(
        SourcePredicateTransferBoundary boundary,
        SourcePredicateTransferContext context
    )
    {
        // The entire ON must be safe to evaluate on fewer pairs. WHERE remains after null extension.
        if (boundary.DirectRightOn is { } on && PredicateMovementPlanner.IsTransferSafe(on))
        {
            var candidates = ExtractNonNeutralPredicates(on)
                .Where(predicate => IsRightSourceCondition(predicate, context))
                .ToArray();
            if (candidates.Length > 0)
                return new PredicateConversionResult(candidates, null);
        }

        return new PredicateConversionResult(
            [],
            $"{boundary.Origin} predicate remains after null extension on {boundary.JoinKind} {boundary.Side} input."
        );
    }

    private static bool IsRightSourceCondition(IrExpression predicate, SourcePredicateTransferContext context)
    {
        var columns = ColumnRefExtractor.Extract(predicate);
        return columns.Count > 0
            && columns.All(column => BelongsToSource(column, context))
            && SourcePredicateExpressionConverter.TryConvertPredicate(predicate, context.Alias, out _);
    }

    private static bool BelongsToSource(ColumnRef column, SourcePredicateTransferContext context) =>
        string.Equals(column.Alias, context.Alias, StringComparison.OrdinalIgnoreCase)
        && context.Columns.TryGetValue(context.Alias, out var columns)
        && columns.Any(binding =>
            string.Equals(binding.ColumnName, column.ColumnName, StringComparison.OrdinalIgnoreCase)
        );

    private static IEnumerable<IrExpression> ExtractNonNeutralPredicates(IrExpression predicate)
    {
        if (predicate is BinaryOp { Kind: BinaryOpKind.And } andExpression)
        {
            foreach (var nestedPredicate in ExtractNonNeutralPredicates(andExpression.Left))
                yield return nestedPredicate;

            foreach (var nestedPredicate in ExtractNonNeutralPredicates(andExpression.Right))
                yield return nestedPredicate;

            yield break;
        }

        // Match the inclusive comparisons emitted by RewriteQueryVisitor so each
        // accepted bound can be removed independently from the physical filter.
        if (predicate is Between range && CanSplitRange(range))
        {
            yield return new BinaryOp(BinaryOpKind.GreaterOrEqual, range.Expression, range.Low, range.ReturnType)
            {
                UsesSqlNullSemantics = true,
            };
            yield return new BinaryOp(BinaryOpKind.LessOrEqual, range.Expression, range.High, range.ReturnType)
            {
                UsesSqlNullSemantics = true,
            };
            yield break;
        }

        if (IsNeutralPredicate(predicate))
            yield break;

        yield return predicate;
    }

    private static bool CanSplitRange(Between range)
    {
        if (
            range
            is not {
                Expression: ColumnRef { Stability: ColumnStability.Stable, EnumType: null } column,
                Low: Literal { Value: not null } low,
                High: Literal { Value: not null } high
            }
        )
            return false;

        var type = Nullable.GetUnderlyingType(column.ReturnType) ?? column.ReturnType;
        return low.ReturnType == type
            && high.ReturnType == type
            && !type.IsEnum
            && Type.GetTypeCode(type)
                is TypeCode.SByte
                    or TypeCode.Byte
                    or TypeCode.Int16
                    or TypeCode.UInt16
                    or TypeCode.Int32
                    or TypeCode.UInt32
                    or TypeCode.Int64
                    or TypeCode.UInt64
                    or TypeCode.Decimal
                    or TypeCode.DateTime;
    }

    private static bool IsNeutralPredicate(IrExpression predicate)
    {
        if (predicate is not BinaryOp { Kind: BinaryOpKind.Equal, Left: Literal left, Right: Literal right })
            return false;

        return IsOneLiteral(left.Value) && IsOneLiteral(right.Value);
    }

    private static bool IsOneLiteral(object? value)
    {
        return value switch
        {
            byte literal => literal == 1,
            sbyte literal => literal == 1,
            short literal => literal == 1,
            ushort literal => literal == 1,
            int literal => literal == 1,
            uint literal => literal == 1,
            long literal => literal == 1,
            ulong literal => literal == 1,
            float literal => Math.Abs(literal - 1f) < float.Epsilon,
            double literal => Math.Abs(literal - 1d) < double.Epsilon,
            decimal literal => literal == 1m,
            string literal => string.Equals(literal, "1", StringComparison.Ordinal),
            _ => false,
        };
    }
}
