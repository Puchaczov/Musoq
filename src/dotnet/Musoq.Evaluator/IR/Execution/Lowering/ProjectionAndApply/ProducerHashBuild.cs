using System.Collections.Generic;
using System.Linq;
using Musoq.Evaluator.IR.Expressions;

namespace Musoq.Evaluator.IR.Execution;

internal static class ProducerHashBuild
{
    internal static bool TryFuse(
        List<ExecutionNode> nodes,
        IReadOnlyList<ExecutionNode> consumer,
        List<RowShape> shapes
    )
    {
        if (
            nodes
                is not [
                    ..,
                    ExecutionCreateTable create,
                    ExecutionForEach
                    {
                        Source: ExecutionStoredTableRows,
                        Body.Nodes: [.., ExecutionForEach loop]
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
            || FindRepeatCount(loop) is not { } count
            || rows.TableIndex != store.TableIndex
            || create.Table != store.Table
            || hash.Hash != add.Hash
            || hash.GeneratedRowTypeName != create.RowShape.TypeName
        )
            return false;
        var shape = SelectCarrier(create.RowShape);
        if (!TryReplaceAppend(outer, create.Table, add, shape, out var producer))
            return false;
        if (shape.EmitAsValueType)
        {
            for (var index = 0; index < shapes.Count; index++)
                if (shapes[index] is GeneratedRowShape generated && generated.TypeName == shape.TypeName)
                    shapes[index] = shape;
        }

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

    private static ExecutionFieldRead? FindRepeatCount(ExecutionForEach loop)
    {
        if (loop is { Source: ExecutionScalarRowStream, Body.Nodes: [ExecutionForEach repeat] })
            loop = repeat;
        return loop.UsesCardinality ? loop.Source as ExecutionFieldRead : null;
    }

    // Hash buckets store their first value inline and additional values in growing
    // arrays. Wider structs can cost more to copy and store than row references.
    private static GeneratedRowShape SelectCarrier(GeneratedRowShape shape)
    {
        if (!shape.SupportsGeneratedFieldAccess || shape.Fields is not [var field])
            return shape;

        var type = field.Type.ResolveClrType();
        if (type != typeof(string) && !type.IsPrimitive)
            return shape;
        return shape with { EmitAsValueType = true, RequiresRowBase = false };
    }

    private static bool TryReplaceAppend(
        ExecutionForEach loop,
        ExecutionVariable table,
        ExecutionHashAdd add,
        GeneratedRowShape shape,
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
            case ExecutionForEach nested when TryReplaceAppend(nested, table, add, shape, out var child):
                rewritten.Add(child);
                break;
            case ExecutionAppendRow append when append.Table == table:
                rewritten.Add(
                    new ExecutionCreateGeneratedRow(
                        add.Row,
                        shape,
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
