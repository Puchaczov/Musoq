using System.Collections.Generic;
using System.Globalization;
using Musoq.Evaluator.IR.Physical.Nodes;

namespace Musoq.Evaluator.IR.Execution;

internal sealed partial class PhysicalLoweringImplementation
{
    private TableBuildResult BuildAggregateOnlyTable(
        AggregateOnlyPipeline pipeline,
        string resultTableName,
        string resultShapeName,
        IReadOnlyDictionary<string, int> cteIndexes,
        IReadOnlyDictionary<string, GeneratedRowShape>? cteShapesByName,
        int schemaFromIndex,
        bool scopeAggregateVariables,
        LoweringScope scope
    )
    {
        var input = BuildAggregateOnlySource(
            pipeline,
            resultTableName,
            cteIndexes,
            cteShapesByName,
            schemaFromIndex,
            scope
        );
        if (!input.IsBuilt)
            return TableBuildResult.Unsupported(input.UnsupportedReason);
        var source = input.Source;
        var publicFields = SelectAggregateOutputFields(pipeline.Project.Fields, pipeline.Bindings);
        if (publicFields == null)
            return TableBuildResult.Unsupported(
                $"Execution IR aggregate-only lowering cannot match {pipeline.Project.Fields.Length.ToString(CultureInfo.InvariantCulture)} projected fields to {pipeline.Bindings.Length.ToString(CultureInfo.InvariantCulture)} aggregate bindings."
            );

        var sourceLookup = source.Lookup;
        var projectionAttempt = CreateAggregatePostOperationProjection(
            resultTableName,
            resultShapeName,
            publicFields,
            pipeline.PostOperations,
            sourceLookup
        );
        if (!projectionAttempt.IsBuilt)
            return TableBuildResult.Unsupported(projectionAttempt.UnsupportedReason);

        var projection = projectionAttempt.Value;
        var outputFields = projection.MaterializedFields;
        var resultShape = projection.WorkingShape;
        var resultTable = projection.WorkingTable;
        var aggregateScopeName = CreateAggregateScopeName(resultTableName, scopeAggregateVariables);
        var finalizationGroupKeys = new AggregateFinalizationGroupKeys([], [], []);
        var rootGroup = CreateAggregateGroupVariable(aggregateScopeName, "rootGroup");
        var currentGroup = CreateAggregateGroupVariable(aggregateScopeName, "group");
        var groups = CreateAggregateGroupVariable(aggregateScopeName, "groupsToFinalize");
        var finalGroup = CreateAggregateGroupVariable(aggregateScopeName, "finalGroup");
        var aggregateResources = CreateAggregateLoweringResources(
            new AggregateLoweringResourceRequest(
                resultTableName,
                aggregateScopeName,
                pipeline.Bindings,
                outputFields,
                pipeline.HavingPredicate,
                projection.PostOperations,
                finalizationGroupKeys,
                currentGroup,
                finalGroup,
                sourceLookup,
                "aggregate-only"
            )
        );
        if (!aggregateResources.IsBuilt)
            return TableBuildResult.Unsupported(aggregateResources.UnsupportedReason);

        var aggregate = aggregateResources.Value;
        var accumulationBlock = CreateAggregateAccumulationBlock(
            pipeline.Source.Filter,
            sourceLookup,
            new ExecutionBlock([
                new ExecutionEnsureAggregateGroup(rootGroup, currentGroup, groups, aggregate.Group.Plan),
                .. aggregate.SetNodes.Nodes,
                .. aggregate.ValueCapture.Nodes,
            ])
        );
        var loop = source.CreateLoop(accumulationBlock);
        if (
            source.ParallelSource != null
            && _compilationOptions.InstrumentationMode
                is QueryInstrumentationMode.Disabled
                    or QueryInstrumentationMode.SourceBoundaries
            && loop is ExecutionForEach each
            && OffsetSumReduction.Match(each) != null
        )
            loop = each with { UseOffsetSums = true };
        var appendRow = CreateAggregateAppendRow(resultTable, resultShape, outputFields, aggregate.FinalizationContext);

        if (!appendRow.IsBuilt)
            return TableBuildResult.Unsupported(appendRow.UnsupportedReason);

        var finalBlock = CreateAggregateFinalBlock(
            pipeline.HavingPredicate,
            aggregate.FinalizationContext,
            appendRow.Value
        );
        if (!finalBlock.IsBuilt)
            return TableBuildResult.Unsupported(finalBlock.UnsupportedReason);

        return CompleteAggregateTableBuild(
            new AggregateTableCompletion(
                source.Shapes,
                source.Setup,
                aggregate,
                resultTable,
                resultShape,
                new ExecutionCreateAggregateContext(rootGroup, currentGroup, groups, aggregate.Group.Plan),
                source.ParallelSource is null
                    ? loop
                    : PartitionedAggregateLowering.Bind(
                        ExecutionStrategies,
                        pipeline.Aggregate,
                        loop,
                        aggregate.Group.Shape
                    ) ?? loop,
                groups,
                finalGroup,
                finalBlock.Value,
                projection.PostOperations,
                pipeline.Project.IsDistinct,
                projection.FinalProjection
            )
        );
    }

    private SingleKeyAggregateExecutionSourceBuildResult BuildAggregateOnlySource(
        AggregateOnlyPipeline pipeline,
        string resultTableName,
        IReadOnlyDictionary<string, int> cteIndexes,
        IReadOnlyDictionary<string, GeneratedRowShape>? cteShapesByName,
        int schemaFromIndex,
        LoweringScope scope
    )
    {
        if (pipeline.Source.Source is PhysicalHashJoinNode { CountOnly: true } join)
            return BuildSingleKeyAggregateHashJoinSource(
                join,
                resultTableName,
                cteIndexes,
                cteShapesByName,
                schemaFromIndex,
                scope
            );

        if (
            pipeline.Source.Source is PhysicalNestedLoopApplyNode
            {
                Right: PhysicalInterpretSourceNode { ReuseScalarReader: true }
            } apply
        )
        {
            var chain = BuildCrossApplyChain(
                apply,
                cteIndexes,
                cteShapesByName,
                schemaFromIndex,
                new Dictionary<string, RowShape>(StringComparer.OrdinalIgnoreCase),
                CreateSourceRowsScope(resultTableName),
                scope
            );
            if (chain.IsBuilt)
            {
                var inputs = chain.Chain;
                // The reader belongs to this loop. It must not be shared by partitions.
                return SingleKeyAggregateExecutionSourceBuildResult.Success(
                    new(
                        inputs.SourceLookup,
                        inputs.Shapes,
                        inputs.Sources[0].Setup,
                        body =>
                            ApplyChainLoop.Aggregate(
                                inputs.Sources,
                                body,
                                ExecutionStrategies.BinaryReadDegree(pipeline.Source.Source)
                            )
                    )
                );
            }
        }
        var result = BuildAggregateSource(
            pipeline.Source.Source,
            cteIndexes,
            cteShapesByName,
            schemaFromIndex,
            CreateSourceRowsScope(resultTableName),
            "aggregate-only",
            scope
        );
        if (!result.IsBuilt)
            return SingleKeyAggregateExecutionSourceBuildResult.Unsupported(result.UnsupportedReason);
        var source = result.Source;
        return SingleKeyAggregateExecutionSourceBuildResult.Success(
            new(
                RowShapeLookup.CreateSourceShapeLookup(source.Shape),
                source.Shapes,
                source.Setup,
                body => CreateSourceLoop(source.Shape, source.Rows, source.Variable, body),
                source.Variable,
                source.Rows
            )
        );
    }
}
