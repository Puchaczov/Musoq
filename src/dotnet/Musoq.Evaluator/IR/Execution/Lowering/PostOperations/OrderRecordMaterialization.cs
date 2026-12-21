using System.Collections.Generic;
using System.Linq;
using Musoq.Evaluator.IR.Physical.Nodes;

namespace Musoq.Evaluator.IR.Execution;

internal sealed record OrderRecordMaterialization(ExecutionRowValue[] Inputs, ExecutionRowValue[] Outputs)
{
    private const string Item = "pageRecord";

    public static OrderRecordMaterialization Lower(
        BoundedPageProjection? plan,
        PhysicalProjectNode project,
        ExecutionRowValue[] values,
        GeneratedRecordShape record,
        IReadOnlyList<ExecutionOrderField> order
    )
    {
        var outputCount = project.Fields.Length;
        if (plan == null || !ReferenceEquals(plan.Project, project))
            return new(values, []);
        var inputs = values.ToArray();
        var outputs = new ExecutionRowValue[outputCount];
        for (int i = 0; i < outputCount; i++)
        {
            var field = record.Fields[i];
            var read = new ExecutionFieldRead(Item, field.Name, field.Type, field.AccessStrategy);
            ExecutionExpression output = read;
            if (plan.Indexes.Contains(i))
            {
                if (
                    order.Any(key => key.OutputIndex == i)
                    || values[i].Value
                        is not ExecutionMethodCall { Arguments: [ExecutionFieldRead input], InjectedSource: null } call
                )
                    return new(values, []);
                inputs[i] = values[i] with { Value = input };
                output = call with { Arguments = [read] };
            }
            outputs[i] = values[i] with { Value = output };
        }
        return new(inputs, outputs);
    }

    public void AddOutput(
        List<ExecutionNode> nodes,
        ExecutionVariable records,
        GeneratedRecordShape record,
        ExecutionVariable target,
        GeneratedRowShape shape,
        ExecutionOrderRecordSelection selection,
        IReadOnlyList<int> renumberIndexes,
        ExecutionAppendMode mode
    )
    {
        var hint = CapacityHint(selection, target, records);
        if (Outputs.Length == 0)
        {
            nodes.Add(
                new ExecutionMaterializeRecordListToTable(
                    records,
                    target,
                    record,
                    shape,
                    Enumerable.Range(0, shape.Fields.Count).ToArray(),
                    renumberIndexes,
                    hint,
                    mode
                )
            );
            return;
        }
        nodes.Add(new ExecutionCreateTable(target, shape, hint));
        var append = new ExecutionAppendRow(target, shape, Outputs, mode);
        nodes.Add(
            new ExecutionForEach(
                new ExecutionVariable(Item, typeof(object), record.TypeName),
                new ExecutionVariableRead(records),
                new ExecutionBlock([append])
            )
        );
    }

    private static ExecutionCapacityHint? CapacityHint(
        ExecutionOrderRecordSelection selection,
        ExecutionVariable finalTable,
        ExecutionVariable recordList
    ) =>
        selection switch
        {
            ExecutionTakeOrderRecordSelection take => ExecutionCapacityHintCandidates.CreateConstantCandidate(
                finalTable,
                take.Count
            ),
            ExecutionSkipTakeOrderRecordSelection skipTake => ExecutionCapacityHintCandidates.CreateConstantCandidate(
                finalTable,
                skipTake.TakeCount
            ),
            _ => ExecutionCapacityHintCandidates.CreateCollectionCountCandidate(finalTable, recordList),
        };
}
