using Musoq.Evaluator.IR.Analysis;
using Musoq.Evaluator.IR.Expressions;

namespace Musoq.Evaluator.IR.Execution;

internal static class ExecutionBinaryLowering
{
    internal static ExecutionExpression Create(BinaryOp binary, ExecutionExpression left, ExecutionExpression right)
    {
        if (binary.Kind == BinaryOpKind.SqlStringConcatenate)
            return new ExecutionStringConcatenation([left, right]);
        if (
            IrExpressionNullSemantics.IsSqlComparison(binary.Kind)
            && ComparisonOperandBinding.DecimalFloatingType(binary.Left.ReturnType, binary.Right.ReturnType)
                is { } floating
        )
            return LowerMixedDecimalComparison(left, right, binary.Kind, floating);

        var kind = ComparisonKind(
            binary.Kind,
            binary.IsMaterializedMembershipEquality,
            left.ReturnType,
            right.ReturnType
        );
        return new ExecutionBinary(kind, left, right, binary.ReturnType)
        {
            UsesSqlNullSemantics = binary.UsesSqlNullSemantics,
        };
    }

    private static ExecutionMethodCall LowerMixedDecimalComparison(
        ExecutionExpression left,
        ExecutionExpression right,
        BinaryOpKind operation,
        Type floating
    )
    {
        var leftType = left.ReturnType.ResolveClrType();
        var decimalFirst = (Nullable.GetUnderlyingType(leftType) ?? leftType) == typeof(decimal);
        var method = (decimalFirst, floating == typeof(float)) switch
        {
            (true, true) => (
                (Func<decimal?, float?, BinaryOpKind, bool?>)Operators.SqlCompareDecimalFloating<float>
            ).Method,
            (true, false) => (
                (Func<decimal?, double?, BinaryOpKind, bool?>)Operators.SqlCompareDecimalFloating<double>
            ).Method,
            (false, true) => (
                (Func<float?, decimal?, BinaryOpKind, bool?>)Operators.SqlCompareDecimalFloating<float>
            ).Method,
            _ => ((Func<double?, decimal?, BinaryOpKind, bool?>)Operators.SqlCompareDecimalFloating<double>).Method,
        };

        return new ExecutionMethodCall(
            method,
            [left, right, new ExecutionLiteral(operation, typeof(BinaryOpKind))],
            null,
            typeof(bool?)
        );
    }

    internal static BinaryOpKind ComparisonKind(
        BinaryOpKind kind,
        bool materializedMembership,
        ExecutionTypeRef left,
        ExecutionTypeRef right
    ) =>
        kind == BinaryOpKind.Equal && materializedMembership && IsFloating(left) && IsFloating(right)
            ? BinaryOpKind.FloatingMembershipEqual
            : kind;

    private static bool IsFloating(ExecutionTypeRef type)
    {
        var clr = type.ResolveClrType();
        return Type.GetTypeCode(Nullable.GetUnderlyingType(clr) ?? clr) is TypeCode.Single or TypeCode.Double;
    }
}
