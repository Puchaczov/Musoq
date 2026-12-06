using Musoq.Parser.Diagnostics;
using Musoq.Parser.Exceptions;
using Musoq.Parser.Helpers;

namespace Musoq.Evaluator.Visitors;

internal static partial class ScriptVariableInitializerEvaluator
{
    private static ScriptConstantEvaluationResult EvaluateNumeric(
        object left,
        object right,
        ConstantOperatorKind operation
    )
    {
        if (!ConstantOperatorEvaluator.IsNumeric(left) || !ConstantOperatorEvaluator.IsNumeric(right))
            return InvalidOperandFailure("numeric expression");

        try
        {
            var leftType = left.GetType();
            var rightType = operation is ConstantOperatorKind.LeftShift or ConstantOperatorKind.RightShift
                ? leftType
                : right.GetType();
            var type = NodeHelpers.GetReturnTypeMap(leftType, rightType);
            var result = ConstantOperatorEvaluator.EvaluateNumeric(operation, left, right, type);
            return ScriptConstantEvaluationResult.Evaluated(result, type);
        }
        catch (Exception ex)
            when (ex
                    is InvalidCastException
                        or FormatException
                        or OverflowException
                        or DivideByZeroException
                        or InvalidOperandTypesException
            )
        {
            return ScriptConstantEvaluationResult.Failed(
                DiagnosticCode.MQ3065_InvalidScriptVariableInitializer,
                $"Script variable initializer numeric expression failed: {ex.Message}"
            );
        }
    }

    private static ScriptConstantEvaluationResult EvaluateBitwise(
        object? left,
        object? right,
        ConstantOperatorKind operation
    )
    {
        if (left == null || right == null)
            return ScriptConstantEvaluationResult.Evaluated(null, typeof(object));

        if (!ConstantOperatorEvaluator.IsInteger(left) || !ConstantOperatorEvaluator.IsInteger(right))
            return InvalidOperandFailure("integer bitwise expression");

        return EvaluateNumeric(left, right, operation);
    }

    private static ScriptConstantEvaluationResult EvaluateShift(
        object? left,
        object? right,
        ConstantOperatorKind operation
    )
    {
        if (left == null || right == null)
            return ScriptConstantEvaluationResult.Evaluated(null, typeof(object));

        if (!ConstantOperatorEvaluator.IsInteger(left) || !ConstantOperatorEvaluator.IsInteger(right))
            return InvalidOperandFailure("integer shift expression");

        return EvaluateNumeric(left, right, operation);
    }
}
