using System.Linq;
using Musoq.Schema;

namespace Musoq.Evaluator.IR.Execution;

/// <summary>A serial inner hash join whose only consumer is the final projection.</summary>
internal sealed record SerialHashJoinProjection(
    ExecutionCreateHash Create,
    ExecutionForEach BuildLoop,
    ExecutionHashAdd Add,
    ExecutionForEach ProbeLoop,
    ExecutionHashProbe Probe,
    ExecutionForEach Matches,
    ExecutionAppendRow Append
)
{
    internal static SerialHashJoinProjection? Match(ExecutionBlock body)
    {
        if (!body.Nodes.Any(static node => node is ExecutionCreateHash))
            return null;
        var operations = body
            .Nodes.Where(static node =>
                node
                    is not (
                        ExecutionSourceScan
                        or ExecutionPhaseBoundary
                        or ExecutionCreateTable
                        or ExecutionReturnTable
                    )
            )
            .ToArray();
        if (
            operations
                is not [
                    ExecutionCreateHash create,
                    ExecutionForEach { Windows: null, Body.Nodes: [ExecutionHashAdd add] } build,
                    ExecutionForEach
                    {
                        Windows: null,
                        Body.Nodes: [ExecutionHashProbe { NoMatchBody: null, MatchFound: null } probe]
                    } outer,
                ]
            || probe.Body.Nodes
                is not [
                    ExecutionForEach
                    {
                        Windows: null,
                        Source: ExecutionVariableRead source,
                        Body.Nodes: [ExecutionAppendRow append]
                    } matches,
                ]
            || create.Hash != add.Hash
            || add.Hash != probe.Hash
            || source.Variable != probe.Matches
            || matches.Item != build.Item
        )
            return null;

        return new(create, build, add, outer, probe, matches, append);
    }

    // Decide after context pruning. A retained source context can expose a build row
    // even when none of the visible SELECT columns references the build alias.
    internal static ExecutionPlan PlanStorage(ExecutionPlan plan)
    {
        if (
            plan.FinalResult is not { } result
            || Match(plan.Body) is not { } join
            || join.Append.Table.Name != result.TableName
            || !join.CanCountMatches()
        )
            return plan;

        var count = new ExecutionVariable(join.Probe.Matches.Name, typeof(int));
        var repeat = join.Matches with { Source = new ExecutionVariableRead(count), RepeatsHashMatches = true };
        var probe = join.Probe with { Matches = count, Body = new ExecutionBlock([repeat]) };
        var add = join.Add with { Storage = ExecutionHashStorage.MatchCount };
        var nodes = plan.Body.Nodes.ToArray();
        for (var i = 0; i < nodes.Length; i++)
        {
            if (ReferenceEquals(nodes[i], join.Create))
                nodes[i] = join.Create with { Storage = ExecutionHashStorage.MatchCount };
            else if (ReferenceEquals(nodes[i], join.BuildLoop))
                nodes[i] = join.BuildLoop with { Body = new ExecutionBlock([add]) };
            else if (ReferenceEquals(nodes[i], join.ProbeLoop))
                nodes[i] = join.ProbeLoop with { Body = new ExecutionBlock([probe]) };
        }
        return plan with { Body = new ExecutionBlock(nodes) };
    }

    private bool CanCountMatches() =>
        Create.Storage == ExecutionHashStorage.Rows
        && Add.Storage == ExecutionHashStorage.Rows
        && Create.KeyType.StableId is "primitive:int32" or "primitive:int64"
        && Add.Key is ExecutionFieldRead { Stability: ColumnStability.Stable } buildKey
        && Probe.Key is ExecutionFieldRead { Stability: ColumnStability.Stable } probeKey
        && buildKey.ReturnType == Create.KeyType
        && probeKey.ReturnType == Create.KeyType
        && buildKey.Alias == BuildLoop.Item.Name
        && probeKey.Alias == ProbeLoop.Item.Name
        && buildKey.Alias != probeKey.Alias
        && Append.Contexts.Count == 0
        && Append.ContextLayout == null
        && Append.Values.All(value =>
            value.Value is ExecutionFieldRead { Stability: ColumnStability.Stable } field
            && field.Alias == probeKey.Alias
        );
}
