using System.Collections.Generic;
using Musoq.Evaluator.IR.Expressions;
using Musoq.Schema;

namespace Musoq.Evaluator.IR.Execution;

internal sealed record IndexedSumProjection(int Modulus, IReadOnlyList<int> Divisors);

// Rebind the fields after local extraction. A provider-computed projection or an extra
// operation in the loop must keep the original serial body.
internal sealed record IndexedSumInput(ExecutionFieldRead Key, ExecutionFieldRead Value, ExecutionAggregateSet Set)
{
    internal static IndexedSumInput? Resolve(ExecutionForEach loop)
    {
        ExecutionExpression? first = null;
        ExecutionAggregateSet? sum = null;
        foreach (var node in loop.Body.Nodes)
        {
            switch (node)
            {
                case ExecutionLet { Value: ExecutionFieldRead { Stability: ColumnStability.Stable } }:
                    break;
                case ExecutionGetOrAddSingleKeyAggregateGroup single:
                    first = single.Key;
                    break;
                case ExecutionGetOrAddValueTupleAggregateGroup tuple:
                    first = tuple.Keys[0];
                    break;
                case ExecutionAggregateSet { FilterPredicate: null } set when sum is null:
                    sum = set;
                    break;
                default:
                    return null;
            }
        }
        if (first is ExecutionMethodCall { Arguments: [var argument] })
            first = argument;
        if (
            first is not ExecutionBinary { Kind: BinaryOpKind.Modulo, Left: var key }
            || sum?.AccumulatorInput is not { } value
        )
            return null;
        return ResolveField(key, loop.Body) is { } keyField && ResolveField(value, loop.Body) is { } valueField
            ? new(keyField, valueField, sum)
            : null;
    }

    private static ExecutionFieldRead? ResolveField(ExecutionExpression expression, ExecutionBlock body)
    {
        if (expression is ExecutionVariableRead local)
            foreach (var node in body.Nodes)
                if (node is ExecutionLet let && let.Variable == local.Variable)
                    return let.Value as ExecutionFieldRead;
        return expression as ExecutionFieldRead;
    }
}
