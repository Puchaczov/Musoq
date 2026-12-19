using System.Linq;
using System.Runtime.CompilerServices;
using Musoq.Evaluator.IR.Execution;

namespace Musoq.Evaluator.IR.CodeGeneration;

internal static class StreamResultInfoResolver
{
    private static readonly ConditionalWeakTable<ExecutionPlan, StreamRenderPlan> Plans = new();

    // Standalone IR can return a declared buffer without a separate final shape.
    // Bind that declaration before selecting sinks so the buffer stays internal.
    public static ExecutionPlan BindReturnedRows(ExecutionPlan plan)
    {
        if (plan.FinalResult != null || plan.Body.Nodes.LastOrDefault() is not ExecutionReturnTable returned)
            return plan;

        var declaration = plan
            .Body.Nodes.OfType<ExecutionCreateTable>()
            .LastOrDefault(create => create.Table.Name == returned.Table.Name);
        if (declaration == null)
            return plan;

        var shape = declaration.RowShape;
        var metadata =
            declaration.ColumnMetadata
            ?? new ExecutionColumnMetadata(
                returned.Table.Name,
                shape.Fields.Select(ExecutionColumnMetadataFields.FromFieldBinding).ToArray(),
                ExecutionColumnMetadataKind.TableColumns
            );
        return plan with { FinalResult = new FinalShapeResult(returned.Table.Name, returned.Table, shape, metadata) };
    }

    public static bool TryResolveRenderPlan(ExecutionPlan plan, out StreamRenderPlan renderPlan)
    {
        if (Plans.TryGetValue(plan, out renderPlan!))
            return true;
        if (!TryResolve(plan, out var resultInfo))
        {
            renderPlan = null!;
            return false;
        }

        // Plans are immutable. Identity-based storage also keeps record copies with a new body independent.
        renderPlan = Plans.GetValue(
            plan,
            key => new StreamRenderPlan(resultInfo, FinalProjectionSinkPlanner.Plan(key, resultInfo))
        );
        return true;
    }

    public static bool TryResolve(ExecutionPlan plan, out StreamResultInfo resultInfo)
    {
        if (plan.FinalResult == null)
        {
            resultInfo = null!;
            return false;
        }

        resultInfo = new StreamResultInfo(
            plan.FinalResult.TableName,
            plan.FinalResult.Shape.TypeName,
            FinalSelectShapeNaming.CreateTypeName(plan.FinalResult),
            plan.FinalResult.Shape.Fields,
            plan.FinalResult.ColumnMetadata.Fields
        );
        return true;
    }
}
