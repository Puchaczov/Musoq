using Musoq.Evaluator.IR.Physical;
using Musoq.Evaluator.IR.Physical.Nodes;

namespace Musoq.Evaluator.IR.Optimization.Physical;

[Flags]
internal enum PhysicalPlanningCandidates
{
    None = 0,
    Aggregate = 1,
    Join = 2,
    Paging = 4,
    Window = 8,
    All = Aggregate | Join | Paging | Window,
}

internal static class PhysicalPlanningCandidateCollector
{
    public static PhysicalPlanningCandidates Collect(PhysicalNode node)
    {
        var candidates = node switch
        {
            PhysicalAggregateCandidateNode => PhysicalPlanningCandidates.Aggregate,
            PhysicalJoinCandidateNode => PhysicalPlanningCandidates.Join,
            PhysicalTakeNode => PhysicalPlanningCandidates.Paging,
            PhysicalWindowNode => PhysicalPlanningCandidates.Window,
            _ => PhysicalPlanningCandidates.None,
        };

        foreach (var child in node.Children)
        {
            candidates |= Collect(child);
            if (candidates == PhysicalPlanningCandidates.All)
                break;
        }

        return candidates;
    }
}
