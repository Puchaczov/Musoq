using System.Collections.Generic;
using System.Linq;
using Musoq.Evaluator.IR.Expressions;
using Musoq.Evaluator.IR.Physical.Nodes;

namespace Musoq.Evaluator.IR.Execution;

internal sealed partial class PhysicalLoweringImplementation
{
    private SingleKeyAggregateExecutionSourceBuildResult BuildSingleKeyAggregateHashJoinSource(
        PhysicalHashJoinNode join,
        string resultTableName,
        IReadOnlyDictionary<string, int> cteIndexes,
        IReadOnlyDictionary<string, GeneratedRowShape>? cteShapesByName,
        int schemaFromIndex,
        LoweringScope scope
    )
    {
        if (join.BuildKeys.Length != join.ProbeKeys.Length || join.BuildKeys.Length == 0)
        {
            return SingleKeyAggregateExecutionSourceBuildResult.Unsupported(
                "Execution IR hash-join aggregate fusion requires matching equality key counts."
            );
        }

        var sources = BuildJoinSources(
            join.Left,
            join.Right,
            cteIndexes,
            cteShapesByName,
            schemaFromIndex,
            CreateSourceRowsScope(resultTableName),
            scope
        );
        if (!sources.IsBuilt)
            return SingleKeyAggregateExecutionSourceBuildResult.Unsupported(sources.UnsupportedReason);

        var joinSources = sources.Source;
        if (!TryResolveHashJoinSides(join, joinSources, out var hashSides))
        {
            return SingleKeyAggregateExecutionSourceBuildResult.Unsupported(
                "Execution IR hash-join aggregate fusion cannot map build/probe keys to flat join inputs."
            );
        }

        var sidecarIndex = TryResolveCteSidecarIndex(join, hashSides, CteSidecarIndexKind.Hash);
        if (
            sidecarIndex != null
            && TryUseCteSidecarHashPayloadJoinSource(hashSides.Build, sidecarIndex, scope, out var payloadBuildSource)
        )
        {
            joinSources = ReferenceEquals(hashSides.Build, joinSources.Left)
                ? joinSources with
                {
                    Left = payloadBuildSource,
                }
                : joinSources with
                {
                    Right = payloadBuildSource,
                };
            hashSides = hashSides with { Build = payloadBuildSource };
        }

        var sourceLookup = RowShapeLookup.CreateSourceShapeLookup(joinSources.Left.Shape, joinSources.Right.Shape);
        var keyType = ResolveHashJoinKeyType(join);
        var hash = new ExecutionVariable(
            CreateScopedHashName(resultTableName, $"{hashSides.Build.Variable.Name}Hash"),
            typeof(object)
        );
        var setup = new List<ExecutionNode>(joinSources.Left.Setup.Count + joinSources.Right.Setup.Count + 2);

        setup.AddRange(joinSources.Left.Setup);
        setup.AddRange(joinSources.Right.Setup);
        if (join.CountOnly)
            return JoinCountLowering.Bind(
                join,
                hashSides,
                sourceLookup,
                keyType,
                hash,
                setup,
                joinSources,
                CreateHashCapacityCandidate(hash, hashSides.Build)
            );

        var matches = new ExecutionVariable($"{hash.Name}Matches", typeof(object));
        if (sidecarIndex != null)
        {
            setup.Add(
                new ExecutionCteSidecarIndexLoadCandidate(
                    hash,
                    sidecarIndex.IndexSlot,
                    ExecutionCteSidecarIndexKind.Hash,
                    keyType,
                    hashSides.Build.Variable.Type.ResolveClrType(),
                    hashSides.Build.Variable.GeneratedRowTypeName
                )
            );
        }
        else
        {
            // Aggregate accumulation is bound later, so the complete planned payload is required here.
            var build = hashSides.Build;
            var hashAdd = new ExecutionHashAdd(
                hash,
                CreateHashJoinKeyExpression(join.BuildKeys, sourceLookup, keyType),
                build.Variable,
                keyType,
                build.Variable.Type.ResolveClrType(),
                build.Variable.GeneratedRowTypeName
            );
            var buildLoop = CreateHashBuildLoop(ref build, hashAdd, matchedBody: null);
            setup.Add(
                new ExecutionCreateHash(
                    hash,
                    keyType,
                    hashSides.Build.Variable.Type.ResolveClrType(),
                    CreateHashCapacityCandidate(hash, hashSides.Build),
                    hashSides.Build.Variable.GeneratedRowTypeName
                )
            );
            setup.Add(buildLoop);
        }

        return SingleKeyAggregateExecutionSourceBuildResult.Success(
            new SingleKeyAggregateExecutionSource(
                sourceLookup,
                [.. joinSources.Left.Shapes, .. joinSources.Right.Shapes],
                setup,
                body =>
                {
                    var matchedBody = CreateHashJoinAggregateMatchedBody(join.Residual, body, sourceLookup);
                    var matchesLoop = new ExecutionForEach(
                        hashSides.Build.Variable,
                        new ExecutionVariableRead(matches),
                        matchedBody
                    );
                    var probe = new ExecutionHashProbe(
                        hash,
                        matches,
                        CreateHashJoinKeyExpression(join.ProbeKeys, sourceLookup, keyType),
                        ExecutionClrBindingFactory.FromClr(keyType),
                        hashSides.Build.Variable.Type,
                        new ExecutionBlock([matchesLoop]),
                        GeneratedRowTypeName: hashSides.Build.Variable.GeneratedRowTypeName
                    );

                    return CreateSourceLoop(
                        hashSides.Probe.Shape,
                        hashSides.Probe.Rows,
                        hashSides.Probe.Variable,
                        new ExecutionBlock([probe])
                    );
                }
            )
        );
    }

    private static ExecutionBlock CreateHashJoinAggregateMatchedBody(
        IrExpression? joinCondition,
        ExecutionBlock body,
        IReadOnlyDictionary<string, RowShape> sourceLookup
    )
    {
        if (joinCondition == null)
            return body;

        return new ExecutionBlock([
            new ExecutionIf(ExecutionExpressionConverter.Convert(joinCondition, sourceLookup), body),
        ]);
    }

    private TableBuildResult BuildSingleKeyAggregateTableFromApplyChain(
        AggregateSingleKeyPipeline pipeline,
        ApplyChainSource chain,
        string resultTableName,
        string resultShapeName,
        bool scopeAggregateVariables
    )
    {
        if (chain.Sources.Any(static source => source.OrdinalityVariable != null))
        {
            return TableBuildResult.Unsupported(
                "Execution IR single-key aggregate apply-chain fusion does not support WITH ORDINALITY inputs."
            );
        }

        var loweredPlans = chain
            .Sources.SelectMany(static source => source.LoweredApplyPredicateMovementPlans)
            .DistinctBy(static plan => plan.MovementId, StringComparer.Ordinal)
            .ToArray();
        if (loweredPlans.Length > 0)
        {
            pipeline = pipeline with
            {
                Source = pipeline.Source with
                {
                    Filter = ApplyPredicateGuardLoweringService.RemoveLoweredPredicates(
                        pipeline.Source.Filter,
                        loweredPlans
                    ),
                },
            };
        }

        var source = new SingleKeyAggregateExecutionSource(
            chain.SourceLookup,
            chain.Shapes,
            chain.Sources[0].Setup,
            body =>
                ApplyChainLoop.Aggregate(
                    chain.Sources,
                    body,
                    ExecutionStrategies.BinaryReadDegree(pipeline.Source.Source)
                )
        );

        var result = BuildSingleKeyAggregateTableCore(
            pipeline,
            source,
            resultTableName,
            resultShapeName,
            scopeAggregateVariables
        );
        return result with { LoweredApplyPredicateMovementPlans = loweredPlans };
    }
}
