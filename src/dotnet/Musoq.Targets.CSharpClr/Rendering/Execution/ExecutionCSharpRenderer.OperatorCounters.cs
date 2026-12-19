using System.Collections.Generic;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Musoq.Evaluator.Diagnostics;

namespace Musoq.Targets.CSharpClr;

public sealed partial class ExecutionCSharpRenderer
{
    private static IEnumerable<StatementSyntax> CreateOperatorRowCounterDeclarations(
        ExecutionPlanOperatorDescriptor descriptor,
        ExecutionNode node
    )
    {
        return OperatorProfileCounterFacts.UsesLoopRowCounters(node)
            ?
            [
                OperatorProfileCounterFacts.CreateLongCounterDeclaration(
                    OperatorProfileCounterFacts.CreateInputRowsVariableName(descriptor)
                ),
                OperatorProfileCounterFacts.CreateLongCounterDeclaration(
                    OperatorProfileCounterFacts.CreateOutputRowsVariableName(descriptor)
                ),
            ]
            : [];
    }

    private static IEnumerable<StatementSyntax> CreateOperatorCounterDeclarations(
        ExecutionPlanOperatorDescriptor descriptor,
        OperatorProfileUsage usage
    )
    {
        var inputRowsVariableName = OperatorProfileCounterFacts.CreateInputRowsVariableName(descriptor);
        if (usage.Contains(inputRowsVariableName))
            yield return OperatorProfileCounterFacts.CreateLongCounterDeclaration(inputRowsVariableName);

        var outputRowsVariableName = OperatorProfileCounterFacts.CreateOutputRowsVariableName(descriptor);
        if (usage.Contains(outputRowsVariableName))
            yield return OperatorProfileCounterFacts.CreateLongCounterDeclaration(outputRowsVariableName);
    }
}
