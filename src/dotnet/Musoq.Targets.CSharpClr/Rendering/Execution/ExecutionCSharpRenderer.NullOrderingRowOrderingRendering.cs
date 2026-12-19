using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Musoq.Evaluator.Helpers;
using Musoq.Evaluator.IR.Bindings;
using Musoq.Runtime.Ordering;

namespace Musoq.Targets.CSharpClr;

public sealed partial class ExecutionCSharpRenderer
{
    private static bool HasExplicitNullOrdering(IReadOnlyList<ExecutionOrderField> keys)
    {
        return keys.Any(static key => key.NullOrdering != NullOrdering.Default);
    }

    private InvocationExpressionSyntax CreateExplicitNullOrderedRowsExpression(
        ExecutionVariable source,
        IReadOnlyList<ExecutionOrderField> keys,
        ExecutionRenderContext context
    )
    {
        return CreateEvaluationHelperInvocation(
            nameof(EvaluationHelper.OrderRows),
            CreateTableRowsRead(source.Name),
            CreateArrayCreation(nameof(RowOrderKey), keys.Select(CreateRowOrderKeyCreation))
        );
    }
}
