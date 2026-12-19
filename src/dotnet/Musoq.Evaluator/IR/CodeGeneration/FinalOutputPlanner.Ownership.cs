using System.Linq;
using Musoq.Evaluator.IR.Execution;
using Musoq.Evaluator.IR.Execution.Facts;

namespace Musoq.Evaluator.IR.CodeGeneration;

internal static partial class FinalOutputPlanner
{
    public static FinalOutputPlan SelectDynamicRows(ExecutionPlan plan, FinalOutputPlan output)
    {
        if (!output.IsSupported || output.UsesGeneratedRow)
            return output;
        if (output.OwnedBuffer is { SupportsResultRows: true })
            return output with { RowRepresentation = FinalOutputRowRepresentation.OwnedBufferRow };
        if (!HasFreshTerminalWrites(plan.Body, output.Result) && !CanProjectTerminalRecords(plan.Body, output.Result))
            return output;

        return output with
        {
            RowRepresentation = FinalOutputRowRepresentation.GeneratedRow,
        };
    }

    public static FinalOutputPlan SelectStream(
        ExecutionPlan plan,
        FinalOutputPlan output,
        FinalProjectionSinkPlan direct
    )
    {
        if (!output.IsSupported || !output.BufferFinalRows || output.OwnedBuffer != null)
            return output;

        if (direct.ProjectionLoop is { CanUseParallel: true })
            return output with { BufferFinalRows = false };

        if (
            ExecutionIrAnalysis
                .FlattenNodes(plan.Body)
                .Any(node =>
                    node is ExecutionParallelBlock or ExecutionParallelFilterProjectLoop
                    && ExecutionIrAnalysis.ContainsVariableUse(node, output.Result.TableName)
                )
        )
            return output;

        // Earlier operators may require replay. Only a read of the final buffer
        // prevents yielding its freshly constructed rows as soon as they exist.
        var target = output.Result.TableName;
        var writer = plan.Body.Nodes.LastOrDefault(node =>
            IsSupportedFinalShapePostOperation(node, target)
            || node is ExecutionProjectTable project && project.Target.Name == target
            || node is ExecutionSetOperation set && set.Target.Name == target
            || node is ExecutionMaterializeRecordListToTable records && records.Target.Name == target
        );
        var canYield =
            writer != null
                ? HasTerminalResultUse(plan.Body, writer, target)
                : HasFreshTerminalWrites(plan.Body, output.Result);
        return canYield ? output with { BufferFinalRows = false } : output;
    }

    // A terminal record projection already selects the visible fields in result order.
    // Construct its public row once, after ordering and paging have finished.
    private static bool CanProjectTerminalRecords(ExecutionBlock body, StreamResultInfo result)
    {
        var records = body
            .Nodes.OfType<ExecutionMaterializeRecordListToTable>()
            .LastOrDefault(node => node.Target.Name == result.TableName);
        return records != null
            && records.RowShape.TypeName == result.RowTypeName
            && records.FieldIndexes.Count == result.ShapeFields.Count
            && CanUseFinalShapeSourceBuffer(records.RowShape, result.ShapeFields)
            && HasTerminalResultUse(body, records, result.TableName);
    }

    private static bool HasFreshTerminalWrites(ExecutionBlock body, StreamResultInfo result)
    {
        var foundAppend = false;
        foreach (var node in ExecutionIrAnalysis.FlattenNodes(body))
        {
            if (
                node is ExecutionParallelBlock or ExecutionParallelFilterProjectLoop
                && ExecutionIrAnalysis.ContainsVariableUse(node, result.TableName)
            )
            {
                return false;
            }

            if (ExecutionIrAnalysis.ContainsVariableUse(ExecutionIrAnalysis.GetNodeExpressions(node), result.TableName))
                return false;

            if (node is ExecutionAppendRow append && append.Table.Name == result.TableName)
            {
                if (
                    append.RowShape.TypeName != result.RowTypeName
                    || append.Values.Count != result.ShapeFields.Count
                    || !CanUseFinalShapeSourceBuffer(append.RowShape, result.ShapeFields)
                )
                {
                    return false;
                }

                foundAppend = true;
                continue;
            }

            if (
                node is ExecutionReturnTable { Table.Name: var returned } && returned == result.TableName
                || node is ExecutionEnsureTableCapacity { Table.Name: var ensured } && ensured == result.TableName
            )
            {
                continue;
            }

            if (ExecutionNodeFacts.GetDirectVariableReferences(node).Any(variable => variable.Name == result.TableName))
                return false;
        }

        return foundAppend;
    }
}
