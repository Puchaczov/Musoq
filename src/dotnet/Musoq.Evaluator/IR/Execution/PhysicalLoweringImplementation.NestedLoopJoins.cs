using System.Collections.Generic;
using Musoq.Evaluator.IR.Expressions;
using Musoq.Evaluator.IR.Logical.Nodes;
using Musoq.Evaluator.IR.Physical.Nodes;

namespace Musoq.Evaluator.IR.Execution;

internal sealed partial class PhysicalLoweringImplementation
{
    private TableBuildResult BuildNestedLoopJoinTable(
        PhysicalNestedLoopJoinNode join,
        CteSupportedPipeline pipeline,
        string resultTableName,
        string resultShapeName,
        IReadOnlyDictionary<string, int> cteIndexes,
        IReadOnlyDictionary<string, GeneratedRowShape>? cteShapesByName,
        int schemaFromIndex,
        LoweringScope scope
    )
    {
        if (join.Kind is JoinKind.AsofInner or JoinKind.AsofLeft)
        {
            return BuildAsOfJoinTable(
                join,
                pipeline,
                resultTableName,
                resultShapeName,
                cteIndexes,
                cteShapesByName,
                schemaFromIndex,
                scope
            );
        }

        var sources = BuildJoinSources(
            join.Left,
            join.Right,
            cteIndexes,
            cteShapesByName,
            schemaFromIndex,
            CreateSourceRowsScope(resultTableName),
            scope,
            join.WithOrdinality
        );
        if (!sources.IsBuilt)
            return TableBuildResult.Unsupported(sources.UnsupportedReason);

        if (join.WithOrdinality)
            sources = sources with
            {
                Source = sources.Source with { Right = AddApplyOrdinalityAccess(sources.Source.Right) },
            };

        return join.Kind switch
        {
            JoinKind.Inner or JoinKind.Cross => BuildInnerNestedLoopJoinTable(
                join,
                pipeline,
                resultTableName,
                resultShapeName,
                sources.Source,
                scope
            ),
            JoinKind.LeftOuter or JoinKind.RightOuter or JoinKind.LeftMark => BuildOuterJoinTable(
                join.Kind,
                join.OnPredicate,
                join.WithOrdinality,
                pipeline,
                resultTableName,
                resultShapeName,
                sources.Source
            ),
            JoinKind.FullOuter => BuildFullOuterJoinTable(
                join.OnPredicate,
                pipeline,
                resultTableName,
                resultShapeName,
                sources.Source
            ),
            JoinKind.LeftSemi => BuildSemiNestedLoopJoinTable(
                join,
                pipeline,
                resultTableName,
                resultShapeName,
                sources.Source,
                isAntiSemiJoin: false
            ),
            JoinKind.LeftAntiSemi => BuildSemiNestedLoopJoinTable(
                join,
                pipeline,
                resultTableName,
                resultShapeName,
                sources.Source,
                isAntiSemiJoin: true
            ),
            _ => UnsupportedJoinKind(join.Kind),
        };
    }

    private TableBuildResult BuildInnerNestedLoopJoinTable(
        PhysicalNestedLoopJoinNode join,
        CteSupportedPipeline pipeline,
        string resultTableName,
        string resultShapeName,
        JoinSources joinSources,
        LoweringScope scope
    )
    {
        var sourceLookup = RowShapeLookup.CreateSourceShapeLookup(joinSources.Left.Shape, joinSources.Right.Shape);
        var resultShape = CreateGeneratedShape(resultShapeName, pipeline.Project.Fields, sourceLookup);
        var resultTable = new ExecutionVariable(resultTableName, typeof(object));
        var appendRow = CreateAppendRow(resultTable, resultShape, pipeline.Project.Fields, sourceLookup);
        var outputAppend = CreateOutputAppend(appendRow, scope);
        var joinCondition = join.Kind == JoinKind.Cross ? null : join.OnPredicate;
        var joinBody = CreateJoinLoopBody(joinCondition, pipeline.Filter, outputAppend, sourceLookup);
        var ordinalityIncrementCondition =
            join.WithOrdinality && joinCondition != null
                ? ExecutionExpressionConverter.Convert(joinCondition, sourceLookup)
                : null;
        var nodes = CreateJoinPrelude(joinSources, resultTable, resultShape, scope);
        var rightRows = CreateNestedLoopInnerRows(joinSources.Right, nodes);
        var rightLoop = ApplyChainLoop.CreateSource(
            joinSources.Right with
            {
                Rows = rightRows,
            },
            joinBody,
            ordinalityIncrementCondition
        );
        var leftLoop = CreateSourceLoop(
            joinSources.Left.Shape,
            joinSources.Left.Rows,
            joinSources.Left.Variable,
            new ExecutionBlock([rightLoop])
        );

        nodes.Add(leftLoop);

        return CompleteOutputTableBuild(
            scope,
            [.. joinSources.Left.Shapes, .. joinSources.Right.Shapes, resultShape],
            nodes,
            resultTable,
            resultShape,
            pipeline.PostOperations,
            pipeline.Project.IsDistinct
        );
    }

    private static OuterNestedLoopSides ResolveOuterNestedLoopSides(JoinKind kind, JoinSources joinSources)
    {
        return kind switch
        {
            JoinKind.LeftOuter or JoinKind.LeftMark => new OuterNestedLoopSides(joinSources.Left, joinSources.Right),
            JoinKind.RightOuter => new OuterNestedLoopSides(joinSources.Right, joinSources.Left),
            _ => throw new ArgumentOutOfRangeException(
                nameof(kind),
                kind,
                @"Only outer join kinds have preserved and nullable sides."
            ),
        };
    }

    private TableBuildResult BuildOuterJoinTable(
        JoinKind kind,
        IrExpression predicate,
        bool withOrdinality,
        CteSupportedPipeline pipeline,
        string resultTableName,
        string resultShapeName,
        JoinSources joinSources,
        PhysicalSortMergeJoinNode? range = null
    )
    {
        var sourceLookup = RowShapeLookup.CreateSourceShapeLookup(joinSources.Left.Shape, joinSources.Right.Shape);
        var resultTable = new ExecutionVariable(resultTableName, typeof(object));
        var sides = ResolveOuterNestedLoopSides(kind, joinSources);
        var nullAlias = RowShapeLookup.ResolveSourceAlias(sides.Inner.Shape);
        var projection = CreateNullExtendedProjection(
            new NullExtendedProjectionContext(
                resultShapeName,
                resultTable,
                pipeline.Project.Fields,
                sourceLookup,
                nullAlias
            )
        );
        if (!projection.IsBuilt)
            return TableBuildResult.Unsupported(projection.UnsupportedReason);

        var appendBlocks = CreateOuterApplyAppendBlocks(
            pipeline.Filter,
            projection.MatchedAppendRow,
            projection.UnmatchedAppendRow,
            sourceLookup,
            nullAlias
        );
        if (!appendBlocks.IsBuilt)
            return TableBuildResult.Unsupported(appendBlocks.UnsupportedReason);

        var hasMatch = new ExecutionVariable($"{resultTableName}HasMatch", typeof(bool));
        var matchedBody =
            kind == JoinKind.LeftMark
                ? CreateMarkJoinMatchedBody(
                    predicate,
                    pipeline.Filter,
                    hasMatch,
                    projection.MatchedAppendRow,
                    sourceLookup
                )
                : CreateOuterHashJoinMatchedBody(
                    predicate,
                    pipeline.Filter,
                    hasMatch,
                    projection.MatchedAppendRow,
                    sourceLookup
                );
        var ordinalityIncrementCondition =
            withOrdinality && predicate != null ? ExecutionExpressionConverter.Convert(predicate, sourceLookup) : null;
        var nodes = CreateJoinPrelude(joinSources, resultTable, projection.ResultShape);
        ExecutionNode innerLoop;
        if (range is not null)
        {
            var (index, probe) = CreateRangeIndexAndProbe(
                OrientOuterRange(range),
                resultTableName,
                new JoinSources(sides.Outer, sides.Inner),
                sourceLookup,
                sides.Inner.Rows,
                matchedBody,
                null,
                null
            );
            nodes.Add(index);
            innerLoop = probe;
        }
        else
        {
            var innerRows = CreateNestedLoopInnerRows(sides.Inner, nodes);
            innerLoop =
                withOrdinality && ReferenceEquals(sides.Inner, joinSources.Right)
                    ? ApplyChainLoop.CreateSource(
                        sides.Inner with
                        {
                            Rows = innerRows,
                        },
                        matchedBody,
                        ordinalityIncrementCondition
                    )
                    : CreateSourceLoop(sides.Inner.Shape, innerRows, sides.Inner.Variable, matchedBody);
        }
        var unmatchedBody = new ExecutionIf(
            new ExecutionUnary(UnaryOpKind.Not, new ExecutionVariableRead(hasMatch), typeof(bool)),
            appendBlocks.UnmatchedAppendBlock
        );
        var outerBody = new ExecutionBlock([
            new ExecutionLet(hasMatch, new ExecutionLiteral(false, typeof(bool))),
            innerLoop,
            unmatchedBody,
        ]);
        var outerLoop =
            withOrdinality && ReferenceEquals(sides.Outer, joinSources.Right)
                ? ApplyChainLoop.CreateSource(sides.Outer, outerBody, ordinalityIncrementCondition)
                : CreateSourceLoop(sides.Outer.Shape, sides.Outer.Rows, sides.Outer.Variable, outerBody);
        nodes.Add(outerLoop);

        return CompleteTableBuild(
            [.. joinSources.Left.Shapes, .. joinSources.Right.Shapes, projection.ResultShape],
            nodes,
            resultTable,
            projection.ResultShape,
            pipeline.PostOperations,
            pipeline.Project.IsDistinct
        );
    }
}
