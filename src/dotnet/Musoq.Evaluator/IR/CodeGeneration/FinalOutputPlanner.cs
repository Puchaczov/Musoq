using System.Collections.Frozen;
using System.Collections.Generic;
using System.Linq;
using Musoq.Evaluator.IR.Execution;

namespace Musoq.Evaluator.IR.CodeGeneration;

internal static partial class FinalOutputPlanner
{
    public static FinalOutputPlan Plan(ExecutionPlan plan, StreamResultInfo result)
    {
        var serial = CanStreamSerialFinalAppendRows(plan, result);
        var supported =
            plan.Body.Nodes.OfType<ExecutionReturnTable>().LastOrDefault()?.Table.Name == result.TableName
            && (serial || HasSupportedFinalShapeWriter(plan.Body, result.TableName, result.Columns.Count));
        var empty = !supported && IsEmptyResult(plan.Body, result.TableName);
        var generatedRows = FinalGeneratedRowSinkPolicy.CanUse(plan, result.TableName);
        IReadOnlyDictionary<string, string> sourceBuffers;
        IReadOnlyDictionary<string, string> sortedSources;
        if (generatedRows)
        {
            sourceBuffers = new Dictionary<string, string>(StringComparer.Ordinal);
            sortedSources = plan
                .Body.Nodes.OfType<ExecutionSortTable>()
                .ToDictionary(static sort => sort.Target.Name, static sort => sort.Source.Name, StringComparer.Ordinal);
        }
        else
        {
            sourceBuffers = CreateFinalShapeSourceBuffers(
                plan.Body,
                result.TableName,
                result.ShapeTypeName,
                result.ShapeFields
            );
            sortedSources = new Dictionary<string, string>(StringComparer.Ordinal);
        }

        var output = new FinalOutputPlan(
            result,
            supported || empty,
            generatedRows ? FinalOutputRowRepresentation.GeneratedRow : FinalOutputRowRepresentation.SelectShape,
            !generatedRows && !serial && !empty,
            generatedRows,
            sourceBuffers.ToFrozenDictionary(StringComparer.Ordinal),
            sortedSources.ToFrozenDictionary(StringComparer.Ordinal)
        )
        {
            EmitsNoRows = empty,
        };
        return SelectOwnedTerminalBuffer(plan, output);
    }

    private static bool IsEmptyResult(ExecutionBlock body, string name)
    {
        if (
            body.Nodes.OfType<ExecutionReturnTable>().LastOrDefault()?.Table.Name != name
            || !body.Nodes.OfType<ExecutionCreateTable>().Any(create => create.Table.Name == name)
        )
            return false;
        foreach (var node in ExecutionIrAnalysis.FlattenNodes(body))
        {
            if (node is ExecutionCreateTable or ExecutionReturnTable or ExecutionEnsureTableCapacity)
                continue;
            if (ExecutionIrAnalysis.ContainsVariableUse(node, name))
                return false;
        }
        return true;
    }
}
