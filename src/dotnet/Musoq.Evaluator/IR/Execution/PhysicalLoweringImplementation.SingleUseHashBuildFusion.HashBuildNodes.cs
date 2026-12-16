using System.Collections.Generic;
using System.Linq;
using Musoq.Evaluator.IR.Expressions;

namespace Musoq.Evaluator.IR.Execution;

internal sealed partial class PhysicalLoweringImplementation
{
    private List<ExecutionNode> CreateFusedHashBuildNodes(
        ref JoinSource build,
        FusedCteHashBuildSource fused,
        ExecutionHashAdd hashAdd,
        ExecutionBlock? matchedBody
    )
    {
        if (build.FusedHashPayload is not null)
        {
            var nodes = new List<ExecutionNode>();
            var precomputed = TryCreatePrePayloadHashKeyNodes(
                hashAdd,
                build.Variable.Name,
                fused,
                nodes,
                out var keyVariable
            );
            if (matchedBody is not null)
                build = PruneFusedHashPayload(build, matchedBody, precomputed ? null : hashAdd.Key);
            var payload = build.FusedHashPayload!;
            nodes.Add(new ExecutionCreateHashPayload(build.Variable, payload.Shape, payload.Values));
            nodes.Add(
                precomputed
                    ? hashAdd with
                    {
                        Key = new ExecutionVariableRead(keyVariable),
                        PrecomputedKey = keyVariable,
                    }
                    : hashAdd
            );
            return nodes;
        }

        return
        [
            new ExecutionCreateGeneratedRow(
                build.Variable,
                fused.RowShape,
                fused.RowValues,
                fused.ContextValues,
                fused.ContextLayout
            ),
            hashAdd,
        ];
    }

    private static bool TryCreatePrePayloadHashKeyNodes(
        ExecutionHashAdd hashAdd,
        string payloadAlias,
        FusedCteHashBuildSource fused,
        List<ExecutionNode> nodes,
        out ExecutionVariable keyVariable
    )
    {
        keyVariable = null!;

        if (
            hashAdd.KeyType.ResolveClrType() == typeof(object)
            || !TryRewritePayloadKeyToProducerKey(
                hashAdd.Key,
                payloadAlias,
                fused.RowShape,
                fused.RowValues,
                out var producerKey
            )
        )
        {
            return false;
        }

        var keyType = hashAdd.KeyType.ResolveClrType();
        if (producerKey is ExecutionValueTupleKey valueTupleKey)
            return TryCreatePrePayloadValueTupleKeyNodes(valueTupleKey, keyType, nodes, out keyVariable);

        keyVariable = new ExecutionVariable("key", hashAdd.KeyType);
        nodes.Add(new ExecutionLet(keyVariable, producerKey));

        if (CanBeNullType(keyType))
            nodes.Add(CreateContinueIfNull(new ExecutionVariableRead(keyVariable)));

        return true;
    }

    private static bool TryCreatePrePayloadValueTupleKeyNodes(
        ExecutionValueTupleKey valueTupleKey,
        Type keyType,
        List<ExecutionNode> nodes,
        out ExecutionVariable keyVariable
    )
    {
        keyVariable = new ExecutionVariable("key", keyType);
        var partVariables = new ExecutionVariable[valueTupleKey.Parts.Count];
        var nullablePartReads = new List<ExecutionExpression>();

        for (var index = 0; index < valueTupleKey.Parts.Count; index++)
        {
            var part = valueTupleKey.Parts[index];
            var partVariable = new ExecutionVariable(
                $"key{index.ToString(System.Globalization.CultureInfo.InvariantCulture)}",
                part.ReturnType
            );
            partVariables[index] = partVariable;
            nodes.Add(new ExecutionLet(partVariable, part));

            if (CanBeNullType(part.ReturnType.ResolveClrType()))
                nullablePartReads.Add(new ExecutionVariableRead(partVariable));
        }

        if (nullablePartReads.Count > 0)
            nodes.Add(CreateContinueIfAnyNull(nullablePartReads));

        nodes.Add(
            new ExecutionLet(
                keyVariable,
                new ExecutionValueTupleKey(
                    partVariables.Select(static variable => new ExecutionVariableRead(variable)).ToArray(),
                    keyType
                )
            )
        );
        return true;
    }

    private static ExecutionContinueIf CreateContinueIfNull(ExecutionExpression expression)
    {
        return new ExecutionContinueIf(
            new ExecutionBinary(
                BinaryOpKind.Equal,
                expression,
                new ExecutionLiteral((object?)null, expression.ReturnType),
                typeof(bool)
            )
        );
    }

    private static ExecutionContinueIf CreateContinueIfAnyNull(IReadOnlyList<ExecutionExpression> expressions)
    {
        var condition = expressions
            .Select(static expression => new ExecutionBinary(
                BinaryOpKind.Equal,
                expression,
                new ExecutionLiteral((object?)null, expression.ReturnType),
                typeof(bool)
            ))
            .Aggregate<ExecutionExpression>(
                static (left, right) => new ExecutionBinary(BinaryOpKind.Or, left, right, typeof(bool))
            );

        return new ExecutionContinueIf(condition);
    }

    private static bool CanBeNullType(Type type)
    {
        return !type.IsValueType || Nullable.GetUnderlyingType(type) is not null;
    }
}
