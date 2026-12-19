using System.Linq;
using Musoq.Evaluator.IR.Execution;

namespace Musoq.Evaluator.IR.CodeGeneration;

internal static class FinalProjectionSinkPlanner
{
    public static FinalProjectionSinkPlans Plan(ExecutionPlan plan, StreamResultInfo resultInfo)
    {
        var output = FinalOutputPlanner.Plan(plan, resultInfo);
        var dynamicOutput = FinalOutputPlanner.SelectDynamicRows(plan, output);
        var typedOutput = output;
        if (output.IsSupported && !output.UsesGeneratedRow && HasTypedLibraryWindow(plan))
        {
            typedOutput = output with { RowRepresentation = FinalOutputRowRepresentation.SelectValueShape };
        }
        var directRows = AnalyzeDirectProjection(plan, resultInfo, FinalProjectionSinkTarget.DynamicRows);
        var directTyped = AnalyzeDirectProjection(plan, resultInfo, FinalProjectionSinkTarget.TypedRows);
        return new FinalProjectionSinkPlans(
            directRows,
            directTyped,
            AnalyzePostOperations(plan, resultInfo, FinalProjectionSinkTarget.TypedRows),
            BindStream(plan, dynamicOutput, directRows),
            BindTypedStream(plan, typedOutput, directTyped)
        );
    }

    private static FinalOutputPlan BindTypedStream(
        ExecutionPlan plan,
        FinalOutputPlan output,
        FinalProjectionSinkPlan direct
    )
    {
        var bound = BindStream(plan, output, direct);
        if (
            bound.Stream is not { RequiresBuffer: false } stream
            || bound.ReuseStoredRows
            || bound.OwnedBuffer != null
            || bound.SourceBuffers.Count != 0
            || SerialHashJoinProjection.Match(stream.Body) is not { Append: var append }
        )
            return bound;

        // Only a single serial writer can bypass the intermediate shape and adapter.
        return stream.EmitRow.Accepts(append.Table.Name) && append.Values.Count == bound.Result.ShapeFields.Count
            ? bound with
            {
                EmitsTypedRowsDirectly = true,
            }
            : bound;
    }

    private static FinalOutputPlan BindStream(
        ExecutionPlan plan,
        FinalOutputPlan output,
        FinalProjectionSinkPlan direct
    )
    {
        var selected = FinalOutputPlanner.SelectStream(plan, output, direct);
        if (!selected.IsSupported || plan.FinalResult == null)
            return selected;
        return selected with
        {
            Stream = new ExecutionResultStream(
                plan.Body,
                plan.FinalResult,
                selected.BufferFinalRows,
                selected.OwnedBuffer?.SourceName
            ),
        };
    }

    private static bool HasTypedLibraryWindow(ExecutionPlan plan) =>
        ExecutionIrAnalysis
            .CollectNodes<ExecutionWindowAggregateKernel>(plan.Body)
            .Any(static kernel => kernel.Descriptor.LibraryKernel is not null)
        || ExecutionIrAnalysis
            .CollectNodes<ExecutionComputePluginWindow>(plan.Body)
            .Any(static kernel => kernel.LibraryGet is not null)
        || ExecutionIrAnalysis
            .CollectNodes<ExecutionComputeRankingWindow>(plan.Body)
            .Any(static kernel => kernel.LibraryGet is not null);

    public static FinalProjectionSinkPlan AnalyzeDirectProjection(
        ExecutionPlan plan,
        StreamResultInfo resultInfo,
        FinalProjectionSinkTarget target
    )
    {
        return FinalProjectionDirectProjectionAnalyzer.Analyze(plan, resultInfo, target);
    }

    public static FinalProjectionSinkPlan AnalyzePostOperations(
        ExecutionPlan plan,
        StreamResultInfo resultInfo,
        FinalProjectionSinkTarget target
    )
    {
        return FinalProjectionPostOperationAnalyzer.Analyze(plan, resultInfo, target);
    }
}
