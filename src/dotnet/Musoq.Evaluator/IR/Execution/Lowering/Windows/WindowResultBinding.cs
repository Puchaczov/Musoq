using System.Collections.Generic;
using System.Globalization;
using Musoq.Evaluator.IR.Expressions;

namespace Musoq.Evaluator.IR.Execution.Lowering.Windows;

internal static class WindowResultBinding
{
    internal static LoweringAttempt<ExecutionExpression> Read(
        WindowFunctionRef windowRef,
        IReadOnlyDictionary<int, ExecutionVariable> windowResults,
        ExecutionVariable windowIndex
    )
    {
        if (!windowResults.TryGetValue(windowRef.WindowIndex, out var results))
        {
            return LoweringAttempt<ExecutionExpression>.Unsupported(
                $"Execution IR window lowering cannot bind window reference {windowRef.WindowIndex.ToString(CultureInfo.InvariantCulture)} to a supported registration."
            );
        }

        if (results.Type.ResolveClrType() == windowRef.ReturnType)
            return LoweringAttempt<ExecutionExpression>.Built(new ExecutionVariableRead(results));

        return LoweringAttempt<ExecutionExpression>.Built(
            new ExecutionWindowValueRead(results, windowIndex, windowRef.ReturnType)
        );
    }
}
