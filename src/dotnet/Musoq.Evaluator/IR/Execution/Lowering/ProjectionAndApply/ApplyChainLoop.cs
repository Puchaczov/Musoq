using System.Collections.Generic;
using Musoq.Evaluator.IR.Execution.Lowering.Ctes;
using Musoq.Evaluator.IR.Expressions;
using Musoq.Evaluator.IR.Physical.Nodes;

namespace Musoq.Evaluator.IR.Execution.Lowering.ProjectionAndApply;

internal static class ApplyChainLoop
{
    internal static List<ExecutionNode> HoistSetup(IReadOnlyList<JoinSource> sources)
    {
        var nodes = new List<ExecutionNode>();
        for (var index = 0; index < sources.Count; index++)
        {
            var source = sources[index];
            if (index > 0 && !source.CanReuseSetupAcrossApplyRows)
                continue;

            nodes.AddRange(source.Setup);
        }

        return nodes;
    }

    internal static ExecutionNode Create(
        IReadOnlyList<JoinSource> sources,
        int sourceIndex,
        ExecutionBlock innermostBody
    )
    {
        var source = sources[sourceIndex];
        if (sourceIndex == sources.Count - 1)
            return CreateSource(source, innermostBody);

        var nextSource = sources[sourceIndex + 1];
        var nextLoop = Create(sources, sourceIndex + 1, innermostBody);
        IReadOnlyList<ExecutionNode> nextSetup = nextSource.CanReuseSetupAcrossApplyRows ? [] : nextSource.Setup;
        var body = new ExecutionBlock([.. nextSource.ApplyGuardNodes, .. nextSetup, nextLoop]);

        return CreateSource(source, body);
    }

    internal static ExecutionSourceLoop Aggregate(
        IReadOnlyList<JoinSource> sources,
        ExecutionBlock body,
        int binaryReadDegree
    )
    {
        var loop =
            Create(sources, 0, body) as ExecutionSourceLoop
            ?? throw new InvalidOperationException(
                "Aggregate apply-chain fusion expected a source loop after rejecting ordinality inputs."
            );
        return binaryReadDegree > 1 && loop is ExecutionForEach each && ExecutionRowStreams.IsChunked(each.Source)
            ? each with
            {
                BinaryReadDegree = binaryReadDegree,
            }
            : loop;
    }

    internal static ExecutionNode CreateSource(
        JoinSource source,
        ExecutionBlock loopBody,
        ExecutionExpression? ordinalityIncrementCondition = null
    )
    {
        if (source.Node is PhysicalPropertySourceNode { UsesCardinality: true })
            return new ExecutionForEach(source.Variable, source.Rows, loopBody) { UsesCardinality = true };
        return source.OrdinalityVariable == null
                ? ExecutionRowStreams.CreateForEach(source.Shape, source.Rows, source.Variable, loopBody)
            : ordinalityIncrementCondition == null
                ? ExecutionRowStreams.CreateForEachWithOrdinality(
                    source.Shape,
                    source.Rows,
                    source.Variable,
                    source.OrdinalityVariable,
                    loopBody
                )
            : CreateConditionallyOrdinalApplySourceLoop(source, loopBody, ordinalityIncrementCondition);
    }

    private static ExecutionNode CreateConditionallyOrdinalApplySourceLoop(
        JoinSource source,
        ExecutionBlock loopBody,
        ExecutionExpression ordinalityIncrementCondition
    )
    {
        var ordinal =
            source.OrdinalityVariable
            ?? throw new InvalidOperationException("Conditional APPLY ordinality requires an ordinal variable.");
        var increment = new ExecutionAssign(
            ordinal,
            new ExecutionBinary(
                BinaryOpKind.Add,
                new ExecutionVariableRead(ordinal),
                new ExecutionLiteral(1, typeof(int)),
                typeof(int)
            )
        );
        var body = new ExecutionBlock([
            .. loopBody.Nodes,
            new ExecutionIf(ordinalityIncrementCondition, new ExecutionBlock([increment])),
        ]);

        return new ExecutionScopedBlock(
            new ExecutionBlock([
                new ExecutionLet(ordinal, new ExecutionLiteral(0, typeof(int))),
                ExecutionRowStreams.CreateForEach(source.Shape, source.Rows, source.Variable, body),
            ])
        );
    }
}
