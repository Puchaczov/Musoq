using System.Collections.Generic;
using Musoq.Evaluator.IR.Analysis;
using Musoq.Evaluator.IR.Expressions;
using ColumnRefExtractor = Musoq.Evaluator.IR.Expressions.ColumnRefExtractor;

namespace Musoq.Evaluator.IR.Planning;

internal sealed record PairedRangeCandidate(
    PairedRangeKeys Keys,
    IrExpression[] LeftPartitions,
    IrExpression[] RightPartitions,
    IrExpression Residual
)
{
    internal bool ValidateIntervals { get; init; }

    // An AND of exactly two bound comparisons is completely enforced by
    // the typed index, including exclusion of NULL endpoints.
    internal IrExpression IndexedResidual =>
        !ValidateIntervals
        && Residual
            is BinaryOp
            {
                Kind: BinaryOpKind.And,
                Left: BinaryOp { Kind: not BinaryOpKind.And },
                Right: BinaryOp { Kind: not BinaryOpKind.And }
            }
            ? new Literal(true, typeof(bool))
            : Residual;
}

internal static partial class PhysicalStrategyRules
{
    internal static PairedRangeCandidate? AnalyzePairedRange(
        IrExpression predicate,
        HashSet<string> leftAliases,
        HashSet<string> rightAliases,
        out string? reason
    )
    {
        var pair = FindPairedRangeKeys(predicate, leftAliases, rightAliases);
        if (pair is null)
        {
            reason = null;
            return null;
        }
        if (!ExpressionStabilityAnalyzer.IsStable(predicate))
        {
            reason = "Candidate pruning could change volatile evaluation.";
            return null;
        }
        if (!SafeRangeConjunction(predicate))
        {
            reason = "Early evaluation is unsafe or the comparison domain is unsupported.";
            return null;
        }
        foreach (var column in ColumnRefExtractor.Extract(predicate))
        {
            if (leftAliases.Contains(column.Alias) == rightAliases.Contains(column.Alias))
            {
                reason = "A referenced column does not belong to exactly one join input.";
                return null;
            }
        }
        List<IrExpression> left = [];
        List<IrExpression> right = [];
        CollectHashJoinConditions(predicate, leftAliases, rightAliases, left, right, [], allowConstantKeys: false);
        // Keep the bound predicate intact for SQL null semantics and all additional comparisons.
        reason = null;
        return new(pair, [.. left], [.. right], predicate);
    }

    private static bool SafeRangeConjunction(IrExpression term) =>
        term switch
        {
            BinaryOp { Kind: BinaryOpKind.And } and => SafeRangeConjunction(and.Left)
                && SafeRangeConjunction(and.Right),
            BinaryOp op when IsSortMergeRangeKind(op.Kind) || op.Kind is BinaryOpKind.Equal or BinaryOpKind.NotEqual =>
                SafeRangeValue(op.Left)
                    && SafeRangeValue(op.Right)
                    && (
                        !IsSortMergeRangeKind(op.Kind)
                        || op.Left.ReturnType != typeof(string) && op.Right.ReturnType != typeof(string)
                    ),
            _ => false,
        };

    private static bool SafeRangeValue(IrExpression value)
    {
        var type = Nullable.GetUnderlyingType(value.ReturnType) ?? value.ReturnType;
        if (value is ColumnRef or Literal)
            return IsFullOuterComparisonType(type) || type == typeof(TimeSpan) || type == typeof(DateTimeOffset);

        // Only unchecked integral arithmetic is total. Division, casts and decimal
        // arithmetic can fail even when no input pair would have evaluated them.
        return value is BinaryOp { Kind: BinaryOpKind.Add or BinaryOpKind.Subtract or BinaryOpKind.Multiply } arithmetic
            && (type == typeof(int) || type == typeof(long))
            && SafeRangeValue(arithmetic.Left)
            && SafeRangeValue(arithmetic.Right);
    }
}
