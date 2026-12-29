using System.Collections.Generic;
using Musoq.Evaluator.IR.Logical.Nodes;
using Musoq.Evaluator.IR.Physical.Nodes;

namespace Musoq.Evaluator.IR.Execution.Lowering.Aggregates;

internal static class JoinCountLowering
{
    internal static SingleKeyAggregateExecutionSourceBuildResult Bind(
        PhysicalHashJoinNode join,
        HashJoinSides sides,
        IReadOnlyDictionary<string, RowShape> lookup,
        Type keyType,
        ExecutionVariable index,
        List<ExecutionNode> setup,
        JoinSources sources,
        ExecutionCapacityHint? capacity
    )
    {
        var (build, probe) = sides;
        var buildKey = ExecutionExpressionConverter.Convert(join.BuildKeys[0], lookup);
        var probeKey = ExecutionExpressionConverter.Convert(join.ProbeKeys[0], lookup);
        var missing = join.Kind == JoinKind.LeftAntiSemi;
        ExecutionNode add;
        if (missing)
        {
            setup.Add(new ExecutionCreateKeySet(index, keyType, capacity));
            add = new ExecutionKeySetAdd(index, buildKey, keyType);
        }
        else
        {
            var rowType = build.Variable.Type.ResolveClrType();
            var generated = build.Variable.GeneratedRowTypeName;
            setup.Add(
                new ExecutionCreateHash(index, keyType, rowType, capacity, generated)
                {
                    Storage = ExecutionHashStorage.MatchCount64,
                }
            );
            add = new ExecutionHashAdd(index, buildKey, build.Variable, keyType, rowType, generated)
            {
                Storage = ExecutionHashStorage.MatchCount64,
            };
        }
        setup.Add(
            ExecutionRowStreams.CreateForEach(build.Shape, build.Rows, build.Variable, new ExecutionBlock([add]))
        );

        return SingleKeyAggregateExecutionSourceBuildResult.Success(
            new(
                lookup,
                [.. sources.Left.Shapes, .. sources.Right.Shapes],
                setup,
                body =>
                {
                    ExecutionNode check;
                    if (missing)
                        check = new ExecutionKeySetProbe(index, probeKey, keyType, new ExecutionBlock([]), body);
                    else
                    {
                        var count = new ExecutionVariable($"{index.Name}Matches", typeof(long));
                        if (GlobalCountReduction.Match(body) is not { Predicate: null } reduction)
                            throw new InvalidOperationException("The join requires one unfiltered global count.");
                        var update = reduction.Set with { CountContribution = count };
                        check = new ExecutionHashProbe(
                            index,
                            count,
                            probeKey,
                            ExecutionClrBindingFactory.FromClr(keyType),
                            build.Variable.Type,
                            new ExecutionBlock([reduction.Group, update]),
                            GeneratedRowTypeName: build.Variable.GeneratedRowTypeName
                        );
                    }

                    return ExecutionRowStreams.CreateForEach(
                        probe.Shape,
                        probe.Rows,
                        probe.Variable,
                        new ExecutionBlock([check])
                    );
                }
            )
        );
    }
}
