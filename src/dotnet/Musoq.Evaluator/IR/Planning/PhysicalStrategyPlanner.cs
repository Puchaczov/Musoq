using System.Threading;
using Musoq.Evaluator.IR.Logical;

namespace Musoq.Evaluator.IR.Planning;

internal static class PhysicalStrategyPlanner
{
    private static readonly PhysicalStrategyPlanningResult DeferredStrategies = new(new PhysicalStrategyPlan(), []);

    public static PhysicalStrategyPlanningResult Plan(LogicalNode node, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(node);
        cancellationToken.ThrowIfCancellationRequested();
        // Strategy selection happens in the physical optimizer once row shape and cardinality are known.
        return DeferredStrategies;
    }
}
