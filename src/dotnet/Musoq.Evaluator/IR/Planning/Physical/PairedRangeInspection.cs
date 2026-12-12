using System.Collections.Generic;
using System.Linq;
using Musoq.Evaluator.IR.Expressions;
using Musoq.Evaluator.IR.Physical;
using Musoq.Evaluator.IR.Planning.Cardinality;

namespace Musoq.Evaluator.IR.Planning;

internal static partial class PhysicalStrategyRules
{
    internal static PlanningDecision? SelectPairedRange(
        IrExpression predicate,
        PhysicalNode left,
        PhysicalNode right,
        IReadOnlyList<CardinalityFact>? facts,
        bool orderedEnabled,
        JoinStrategyKind selected,
        bool eligible,
        bool preserveInputOrdinals,
        out PairedRangeCandidate? execution
    )
    {
        execution = null;
        var expanded = ExpandInterval(predicate);
        if (expanded is null && (predicate is not BinaryOp { Kind: BinaryOpKind.And } || CountRanges(predicate) < 2))
        {
            if (!HasOverlapTerm(predicate))
                return null;
            return new PlanningDecision(
                PlanningDecisionCategory.JoinStrategy,
                "PairedRange",
                "Rejected",
                selected.ToString(),
                PlanningConfidence.High,
                "Indexing needs one positive OVERLAPS term joined by AND to stable, safe comparisons. OR, NOT and unsafe guards retain the original predicate."
            );
        }

        var candidate = AnalyzePairedRange(
            expanded ?? predicate,
            CollectAliases(left),
            CollectAliases(right),
            out var reason
        );
        if (expanded != null && candidate != null)
            candidate = candidate with { Residual = predicate, ValidateIntervals = true };
        // Full outer matching tracks original ordinals across all partitions.
        // Leave equality checks in the residual and describe the actual index.
        if (preserveInputOrdinals && candidate is { LeftPartitions.Length: > 0 })
            candidate = candidate with { LeftPartitions = [], RightPartitions = [] };
        if (candidate is null && reason is null)
            return null;

        var leftRows = NestedLoopJoinRiskAdvisor.TryResolveSourceRows(left, facts);
        var rightRows = NestedLoopJoinRiskAdvisor.TryResolveSourceRows(right, facts);
        var details = reason;
        if (!orderedEnabled)
            details += " Ordered joins disabled.";
        else if (
            selected == JoinStrategyKind.HashJoin
            && candidate is { ValidateIntervals: true }
            && SharesBoundary(candidate)
        )
            details = "Equality already aligns interval starts or ends. Hash matching avoids a redundant range index.";
        else if (
            candidate is not null
            && eligible
            && candidate.LeftPartitions.Length <= 7
            && SameKeyType(candidate.Keys)
            && leftRows is not <= 16
            && rightRows is not <= 16
        )
            execution = candidate;
        else if (candidate is not null)
            details += " Join shape, key domain or small input favors existing execution.";
        if (candidate is not null)
            details = DescribeCandidate(candidate, execution is not null) + " " + details;
        return new PlanningDecision(
            PlanningDecisionCategory.JoinStrategy,
            "PairedRange",
            (candidate, execution) switch
            {
                (null, _) => "Rejected",
                (_, null) => "Candidate",
                _ => "Indexed",
            },
            execution is null ? selected.ToString() : JoinStrategyKind.SortMergeJoin.ToString(),
            PlanningConfidence.High,
            $"{details?.TrimEnd()} Source rows (left, right) = ({leftRows?.ToString() ?? "unknown"}, {rightRows?.ToString() ?? "unknown"})."
        );
    }

    // When starts or ends are equal, every pair of nonempty valid ranges
    // in the partition overlaps. Keep the predicate for validity and NULLs.
    private static bool SharesBoundary(PairedRangeCandidate candidate)
    {
        var (upper, lower) = candidate.Keys;
        for (var i = 0; i < candidate.LeftPartitions.Length; i++)
        {
            var left = candidate.LeftPartitions[i];
            var right = candidate.RightPartitions[i];
            if (left == upper.LeftKey && right == lower.RightKey || left == lower.LeftKey && right == upper.RightKey)
                return true;
        }
        return false;
    }

    private static bool SameKeyType(PairedRangeKeys keys)
    {
        // The primary comparison supplies the index type. The comparison binder
        // has already checked each pair after stripping nullable wrappers.
        var left = keys.Upper.LeftKey.ReturnType;
        var right = keys.Upper.RightKey.ReturnType;
        var nullable = Nullable.GetUnderlyingType(left) ?? Nullable.GetUnderlyingType(right);
        var key = nullable is null || Nullable.GetUnderlyingType(left) is not null ? left : right;
        return Fits(keys.Lower.LeftKey.ReturnType) && Fits(keys.Lower.RightKey.ReturnType);

        bool Fits(Type type) => type == key || type == nullable;
    }

    private static int CountRanges(IrExpression expression) =>
        expression switch
        {
            BinaryOp { Kind: BinaryOpKind.And } and => CountRanges(and.Left) + CountRanges(and.Right),
            BinaryOp comparison when IsSortMergeRangeKind(comparison.Kind) => 1,
            _ => 0,
        };

    private static string DescribeCandidate(PairedRangeCandidate candidate, bool indexed)
    {
        var partitions =
            candidate.LeftPartitions.Length == 0
                ? "none"
                : string.Join(
                    ", ",
                    candidate.LeftPartitions.Zip(
                        candidate.RightPartitions,
                        (left, right) => $"{IrExpressionPrinter.Print(left)} = {IrExpressionPrinter.Print(right)}"
                    )
                );
        var upper = candidate.Keys.Upper.ComparisonKind == BinaryOpKind.LessThan ? "exclusive" : "inclusive";
        var lower = candidate.Keys.Lower.ComparisonKind == BinaryOpKind.GreaterThan ? "exclusive" : "inclusive";
        return $"Paired bounds (upper {upper}, lower {lower}), partitions [{partitions}], residual [{IrExpressionPrinter.Print(indexed ? candidate.IndexedResidual : candidate.Residual)}].";
    }
}
