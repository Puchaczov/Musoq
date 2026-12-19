using System.Collections.Generic;
using System.Globalization;
using Musoq.Evaluator.IR.Expressions;

namespace Musoq.Evaluator.IR.Execution.Lowering.Windows;

internal static class StreamingWindowLowering
{
    internal static TableBuildResult Build(
        WindowPipeline pipeline,
        string name,
        JoinSource source,
        PostOperationProjection projection,
        IReadOnlyDictionary<string, RowShape> lookup,
        IReadOnlyDictionary<string, string> aggregateFields
    )
    {
        var results = new Dictionary<int, ExecutionVariable>();
        var steps = new List<ExecutionWindowStep>();
        foreach (var registration in pipeline.Registrations)
        {
            var result = new ExecutionVariable(
                $"{name}WindowValue{registration.WindowIndex.ToString(CultureInfo.InvariantCulture)}",
                registration.ReturnType
            );
            results.Add(registration.WindowIndex, result);
            var value = registration.ValueArguments is [var input, ..]
                ? ExecutionExpressionConverter.Convert(input, lookup)
                : null;
            steps.Add(new ExecutionWindowStep(result, registration.Streaming!, value));
        }

        var partition = pipeline.Registrations[0].PartitionKeys is [var key]
            ? ExecutionExpressionConverter.Convert(key, lookup)
            : null;
        var append = PhysicalLoweringImplementation.CreateWindowAppendRow(
            projection.WorkingTable,
            projection.WorkingShape,
            projection.MaterializedFields,
            lookup,
            aggregateFields,
            results,
            new ExecutionVariable("windowIndex", typeof(int)),
            pipeline.PreserveContexts(name)
        );
        if (!append.IsBuilt)
            return TableBuildResult.Unsupported(append.UnsupportedReason);

        var loop = new ExecutionForEach(source.Variable, source.Rows, new ExecutionBlock([append.Value]))
        {
            Windows = new ExecutionWindowStream(partition, steps.AsReadOnly()),
        };
        return PhysicalLoweringImplementation.CompleteTableBuild(
            [.. source.Shapes, .. projection.Shapes],
            [
                .. source.Setup,
                PhysicalLoweringImplementation.CreateTable(projection.WorkingTable, projection.WorkingShape),
                loop,
            ],
            projection.WorkingTable,
            projection.WorkingShape,
            projection.PostOperations,
            false,
            projection.FinalProjection
        );
    }
}
