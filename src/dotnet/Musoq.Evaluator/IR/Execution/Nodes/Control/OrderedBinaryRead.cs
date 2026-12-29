using System.Linq;

namespace Musoq.Evaluator.IR.Execution;

// Derive the split from the final loop so expression rewriting cannot leave stale references.
// The fused batch planner restricts each summand to a widened 32-bit integer or smaller.
// A batch has at most Int32.MaxValue records, so every local prefix fits in a signed long.
internal sealed record OrderedBinaryRead(
    int Degree,
    ExecutionInterpretSource Read,
    ExecutionBlock Decode,
    ExecutionForEach Consume,
    ExecutionEnsureAggregateGroup Group,
    ExecutionAggregateSet Count,
    ExecutionAggregateSet Sum
)
{
    internal static OrderedBinaryRead? Bind(ExecutionForEach loop)
    {
        if (
            loop.BinaryReadDegree <= 1
            || loop.Body.Nodes
                is not [
                    ExecutionCreateObject library,
                    ExecutionInterpretSource { Receiver: not null } read,
                    ..,
                    ExecutionForEach { Source: ExecutionScalarRowStream { BatchMember: not null } } rows,
                ]
        )
            return null;

        if (
            !HasPrivateReceiver(loop.Body, read)
            || rows.Source is not ExecutionScalarRowStream stream
            || stream.Variable.Name != read.Rows.Name
        )
            return null;

        if (
            rows.Body.Nodes
            is not [ExecutionEnsureAggregateGroup group, .., ExecutionAggregateSet first, ExecutionAggregateSet second]
        )
            return null;

        var (count, sum) =
            AggregateInlinePolicy.Resolve(first.Accumulator.Kernel) == AggregateInlineKind.CountAll
                ? (first, second)
                : (second, first);
        if (
            AggregateInlinePolicy.Resolve(count.Accumulator.Kernel) != AggregateInlineKind.CountAll
            || AggregateInlinePolicy.Resolve(sum.Accumulator.Kernel) != AggregateInlineKind.Sum
            || sum.AccumulatorInput is null
            || sum.FilterPredicate is not null
            || count.FilterPredicate is not null
            || group.CurrentGroup != count.Group
            || group.CurrentGroup != sum.Group
        )
            return null;
        var terms = rows.Body.Nodes.Skip(1).Take(rows.Body.Nodes.Count - 3).ToArray();
        if (terms.Any(node => node is not ExecutionLet))
            return null;
        return new(
            loop.BinaryReadDegree,
            read,
            new ExecutionBlock([library, read]),
            rows with
            {
                Body = new ExecutionBlock(terms),
            },
            group,
            count,
            sum
        );
    }

    private static bool HasPrivateReceiver(ExecutionBlock body, ExecutionInterpretSource reader) =>
        reader.RetainReaderOnFailure
            ? body.Nodes.Count == 3
            : body.Nodes is [_, _, ExecutionAssign { Value: ExecutionVariableRead source } assignment, _]
                && source.Variable == reader.Rows
                && assignment.Variable == reader.Receiver!.Variable;
}
