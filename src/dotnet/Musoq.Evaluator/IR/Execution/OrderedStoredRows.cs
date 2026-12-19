using System.Collections.Generic;
using System.Linq;
using Musoq.Evaluator.IR.Execution.Facts;

namespace Musoq.Evaluator.IR.Execution;

/// <summary>A private ordered CTE producer can store its typed rows directly for replay.</summary>
internal sealed record OrderedStoredRows(string Source, string Target)
{
    internal static IEnumerable<TypedStoredTableResult> Discover(ExecutionBlock block)
    {
        if (!ExecutionIrAnalysis.CollectNodes<ExecutionStoreTable>(block).Any())
            yield break;

        var nodes = ExecutionIrAnalysis.FlattenNodes(block).ToArray();
        for (var index = 1; index < nodes.Length; index++)
        {
            if (
                nodes[index] is not ExecutionStoreTable store
                || nodes[index - 1]
                    is not (
                        ExecutionSortTable { RenumberFieldIndexes.Count: 0 }
                        or ExecutionTopNTable { RenumberFieldIndexes.Count: 0 }
                    )
                || !ExecutionNodeFacts.TryGetTablePostOperation(nodes[index - 1], out var order)
                || order.Target.Name != store.Table.Name
                || order.Source.Name == order.Target.Name
                || nodes.OfType<ExecutionStoreTable>().Count(other => other.TableIndex == store.TableIndex) != 1
            )
                continue;

            var source = order.Source.Name;
            var target = order.Target.Name;
            var creates = nodes.OfType<ExecutionCreateTable>().Where(node => node.Table.Name == source).ToArray();
            if (
                creates.Length != 1
                || !creates[0].RowShape.SupportsGeneratedFieldAccess
                || !IsExclusive(nodes, creates[0], index, source, target)
            )
                continue;
            yield return new TypedStoredTableResult(
                store.TableIndex,
                creates[0].RowShape,
                OrderedRows: new OrderedStoredRows(source, target)
            );
        }
    }

    private static bool IsExclusive(
        ExecutionNode[] nodes,
        ExecutionCreateTable create,
        int storeIndex,
        string source,
        string target
    )
    {
        var created = false;
        for (var i = 0; i < nodes.Length; i++)
        {
            var node = nodes[i];
            if (ReferenceEquals(node, create))
            {
                created = true;
                continue;
            }
            if (i == storeIndex - 1 || i == storeIndex)
                continue;
            if (
                node is ExecutionParallelBlock or ExecutionParallelFilterProjectLoop
                && (
                    ExecutionIrAnalysis.ContainsVariableUse(node, source)
                    || ExecutionIrAnalysis.ContainsVariableUse(node, target)
                )
            )
                return false;

            if (
                ExecutionIrAnalysis.ContainsVariableUse(ExecutionIrAnalysis.GetNodeExpressions(node), source)
                || ExecutionIrAnalysis.ContainsVariableUse(ExecutionIrAnalysis.GetNodeExpressions(node), target)
            )
                return false;
            foreach (var variable in ExecutionNodeFacts.GetDirectVariableReferences(node))
            {
                if (variable.Name == target)
                    return false;
                if (variable.Name != source)
                    continue;
                if (
                    !created
                    || i >= storeIndex
                    || node switch
                    {
                        ExecutionEnsureTableCapacity capacity => capacity.Table.Name != source,
                        ExecutionAppendRow append => append.Table.Name != source
                            || append.RowShape.TypeName != create.RowShape.TypeName,
                        _ => true,
                    }
                )
                    return false;
            }
        }
        return created;
    }
}
