using Musoq.Evaluator.IR.Expressions;
using Musoq.Evaluator.IR.Logical.Nodes;
using Musoq.Evaluator.IR.Physical.Nodes;

namespace Musoq.Evaluator.IR.Execution;

internal sealed partial class PhysicalLoweringImplementation
{
    // A right outer join probes from the right. Reversing both comparisons
    // exchanges the primary upper bound with the secondary lower bound.
    private static PhysicalSortMergeJoinNode OrientOuterRange(PhysicalSortMergeJoinNode join)
    {
        if (join.Kind != JoinKind.RightOuter)
            return join;
        var lower = join.SecondaryRange!.Value;
        return join with
        {
            LeftKey = lower.RightKey,
            RightKey = lower.LeftKey,
            ComparisonKind =
                lower.ComparisonKind == BinaryOpKind.GreaterThan ? BinaryOpKind.LessThan : BinaryOpKind.LessOrEqual,
            SecondaryRange = new NormalizedSortMergeKey(
                join.RightKey,
                join.LeftKey,
                join.ComparisonKind == BinaryOpKind.LessThan ? BinaryOpKind.GreaterThan : BinaryOpKind.GreaterOrEqual
            ),
            LeftPartitionKeys = join.RightPartitionKeys,
            RightPartitionKeys = join.LeftPartitionKeys,
        };
    }
}
