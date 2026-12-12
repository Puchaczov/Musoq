using System.Collections.Generic;
using System.Linq;
using Musoq.Evaluator.IR.Expressions;

namespace Musoq.Evaluator.IR.Execution;

internal static class ProducerHashBuild
{
    internal static bool TryFuse(List<ExecutionNode> nodes, IReadOnlyList<ExecutionNode> consumer)
    {
        if (
            nodes
                is not [
                    ..,
                    ExecutionCreateTable create,
                    ExecutionForEach
                    {
                        Source: ExecutionStoredTableRows,
                        Body.Nodes: [.., ExecutionForEach { UsesCardinality: true, Source: ExecutionFieldRead count }]
                    } outer,
                    ExecutionStoreTable store,
                ]
            || consumer
                is not [
                    ExecutionSourceScan scan,
                    ExecutionCreateHash hash,
                    ExecutionForEach { Source: ExecutionStoredTableRows rows, Body.Nodes: [ExecutionHashAdd add] },
                    ..,
                ]
            || rows.TableIndex != store.TableIndex
            || create.Table != store.Table
            || hash.Hash != add.Hash
            || hash.GeneratedRowTypeName != create.RowShape.TypeName
            || !TryReplaceAppend(outer, create.Table, add, out var producer)
        )
            return false;
        // A repeated projection has at most one distinct key per input row.
        // Leave the probe scan after all potentially throwing producer work.
        nodes.RemoveRange(nodes.Count - 3, 3);
        var capacity = new ExecutionVariable(hash.Hash.Name + "Capacity", typeof(int));
        var zero = new ExecutionLiteral(0, typeof(int));
        var increment = new ExecutionBinary(
            BinaryOpKind.Add,
            new ExecutionVariableRead(capacity),
            new ExecutionLiteral(1, typeof(int)),
            typeof(int)
        );
        var active = new ExecutionBinary(BinaryOpKind.GreaterThan, count, zero, typeof(bool));
        nodes.Add(new ExecutionLet(capacity, zero));
        nodes.Add(
            outer with
            {
                Body = new ExecutionBlock([
                    new ExecutionIf(active, new ExecutionBlock([new ExecutionAssign(capacity, increment)])),
                ]),
            }
        );
        nodes.Add(hash with { CapacityHint = new ExecutionVariableCapacityHint(capacity) });
        nodes.Add(producer);
        nodes.Add(scan);
        nodes.AddRange(consumer.Skip(3));
        return true;
    }

    private static bool TryReplaceAppend(
        ExecutionForEach loop,
        ExecutionVariable table,
        ExecutionHashAdd add,
        out ExecutionForEach producer
    )
    {
        producer = loop;
        var body = loop.Body.Nodes;
        if (body.Count == 0)
            return false;
        var rewritten = body.Take(body.Count - 1).ToList();
        switch (body[^1])
        {
            case ExecutionForEach nested when TryReplaceAppend(nested, table, add, out var child):
                rewritten.Add(child);
                break;
            case ExecutionAppendRow append when append.Table == table:
                rewritten.Add(
                    new ExecutionCreateGeneratedRow(
                        add.Row,
                        append.RowShape,
                        append.Values,
                        append.Contexts,
                        append.ContextLayout
                    )
                );
                rewritten.Add(add);
                break;
            default:
                return false;
        }

        producer = loop with { Body = new ExecutionBlock(rewritten) };
        return true;
    }
}
