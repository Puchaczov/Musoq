using System.Collections.Generic;
using System.Linq;
using Musoq.Evaluator.IR.Physical.Nodes;

namespace Musoq.Evaluator.IR.Execution;

internal sealed partial class PhysicalLoweringImplementation
{
    private static (ExecutionCreateRangeIndex Index, ExecutionRangeProbe Probe) CreateRangeIndexAndProbe(
        PhysicalSortMergeJoinNode join,
        string resultTableName,
        JoinSources joinSources,
        IReadOnlyDictionary<string, RowShape> sourceLookup,
        ExecutionExpression candidateRows,
        ExecutionBlock matchedBody,
        ExecutionBlock? noMatchBody,
        ExecutionVariable? matchFound
    )
    {
        var rightAlias = RowShapeLookup.ResolveSourceAlias(joinSources.Right.Shape);
        var candidate = new ExecutionVariable(
            $"{joinSources.Right.Variable.Name}RangeCandidate",
            joinSources.Right.Variable.Type,
            joinSources.Right.Variable.GeneratedRowTypeName
        );
        var rangeIndex = new ExecutionVariable($"{resultTableName}RangeIndex", typeof(object));
        var keyType = ResolveRangeJoinKeyType(join);
        var partitionKeyType = ResolveRangeJoinPartitionKeyType(join);
        var candidateKey = ReplaceExecutionAlias(
            ExecutionExpressionConverter.Convert(join.RightKey, sourceLookup),
            rightAlias,
            candidate
        );
        var partitionKeys = join
            .LeftPartitionKeys.Zip(
                join.RightPartitionKeys,
                (leftKey, rightKey) =>
                    new ExecutionAsOfEqualityKey(
                        ExecutionExpressionConverter.Convert(leftKey, sourceLookup),
                        ReplaceExecutionAlias(
                            ExecutionExpressionConverter.Convert(rightKey, sourceLookup),
                            rightAlias,
                            candidate
                        )
                    )
            )
            .ToArray();
        var createIndex = new ExecutionCreateRangeIndex(
            rangeIndex,
            candidate,
            candidateRows,
            candidateKey,
            keyType,
            join.ComparisonKind,
            partitionKeys,
            partitionKeyType
        );
        var rangeProbe = new ExecutionRangeProbe(
            joinSources.Right.Variable,
            rangeIndex,
            ExecutionExpressionConverter.Convert(join.LeftKey, sourceLookup),
            keyType,
            matchedBody,
            noMatchBody,
            matchFound,
            partitionKeys,
            partitionKeyType
        );
        if (join.SecondaryRange is { } second)
        {
            createIndex = createIndex with
            {
                SecondaryKey = ReplaceExecutionAlias(
                    ExecutionExpressionConverter.Convert(second.RightKey, sourceLookup),
                    rightAlias,
                    candidate
                ),
                SecondaryComparison = second.ComparisonKind,
                ValidateIntervals = join.ValidateIntervals,
            };
            rangeProbe = rangeProbe with
            {
                SecondaryKey = ExecutionExpressionConverter.Convert(second.LeftKey, sourceLookup),
            };
        }
        return (createIndex, rangeProbe);
    }
}
