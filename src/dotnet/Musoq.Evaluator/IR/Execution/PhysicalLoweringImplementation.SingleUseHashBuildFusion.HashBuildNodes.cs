using System.Collections.Generic;
using System.Linq;
using Musoq.Evaluator.IR.Expressions;

namespace Musoq.Evaluator.IR.Execution;

internal sealed partial class PhysicalLoweringImplementation
{
    private ExecutionSourceLoop CreateHashBuildLoop(ref HashJoinBuildContext context, ExecutionBlock matchedBody)
    {
        var hashAdd = new ExecutionHashAdd(
            context.Hash,
            CreateHashJoinKeyExpression(context.Join.BuildKeys, context.ConversionLookup, context.KeyType),
            context.Sides.Build.Variable,
            context.KeyType,
            context.Sides.Build.Variable.Type.ResolveClrType(),
            context.Sides.Build.Variable.GeneratedRowTypeName
        );
        if (context.Sides.Build.FusedHashBuild is not { } fused)
        {
            return CreateSourceLoop(
                context.Sides.Build.Shape,
                context.Sides.Build.Rows,
                context.Sides.Build.Variable,
                new ExecutionBlock([hashAdd])
            );
        }

        var buildNodes = CreateFusedHashBuildNodes(ref context, fused, hashAdd, matchedBody);
        return CreateSourceLoop(
            fused.ProducerShape,
            context.Sides.Build.Rows,
            fused.ProducerVariable,
            new ExecutionBlock(buildNodes)
        );
    }

    private List<ExecutionNode> CreateFusedHashBuildNodes(
        ref HashJoinBuildContext context,
        FusedCteHashBuildSource fused,
        ExecutionHashAdd hashAdd,
        ExecutionBlock matchedBody
    )
    {
        if (context.Sides.Build.FusedHashPayload is not null)
        {
            var nodes = new List<ExecutionNode>();
            var precomputed = TryCreatePrePayloadHashKeyNodes(
                hashAdd,
                context.Sides.Build.Variable.Name,
                fused,
                nodes,
                out var keyVariable
            );
            context = PruneFusedHashPayload(context, matchedBody, precomputed ? null : hashAdd.Key);
            var payload = context.Sides.Build.FusedHashPayload!;
            nodes.Add(new ExecutionCreateHashPayload(context.Sides.Build.Variable, payload.Shape, payload.Values));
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
                context.Sides.Build.Variable,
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
