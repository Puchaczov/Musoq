using System.Linq;
using Musoq.Evaluator.IR.Physical;
using Musoq.Evaluator.IR.Physical.Nodes;
using Musoq.Evaluator.IR.Physical.Rewriting;

namespace Musoq.Evaluator.IR.Planning;

internal static class SingleConsumer
{
    internal static PhysicalNode Plan(PhysicalNode node)
    {
        if (node is PhysicalCteNode)
            return PhysicalPlanRewriter.RewriteChildren(node, Plan);
        return node is PhysicalMultiStatementNode { Statements.Length: >= 2 } statements
            ? OrderedJoinProjection.Plan(SingleUsePipelinePlanner.Plan(statements))
            : node;
    }

    internal static bool IsOnlyConsumer(PhysicalMultiStatementNode plan, int index, PhysicalCteRefNode input) =>
        input.IntermediateProducerId is { } id
        && plan.IntermediateProducers.Where(p => p.StatementIndex == index).ToArray() is [var producer]
        && producer.Source.ProducerId == id
        && Count(plan, id) == 1;

    private static int Count(PhysicalNode node, IntermediateProducerId id) =>
        node is PhysicalCteRefNode reference
            ? reference.IntermediateProducerId == id
                ? 1
                : 0
            : node.Children.Sum(child => Count(child, id));
}
