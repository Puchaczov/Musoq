using Musoq.Evaluator.IR.Expressions;
using Musoq.Evaluator.Visitors;

namespace Musoq.Evaluator.IR.Optimization.Logical;

internal sealed partial class LogicalConstantExpressionFolder
{
    private bool TryFoldBinary(BinaryOp node, out IrExpression folded)
    {
        folded = node;

        if (node.Left is not Literal left || node.Right is not Literal right)
            return false;

        if (TryFoldNullBinary(node, left.Value, right.Value, out folded))
            return true;

        if (
            left.Value is null
            || right.Value is null
            || ComparisonOperandBinding.DecimalFloatingType(left.ReturnType, right.ReturnType) != null
        )
            return false;

        try
        {
            return node.Kind switch
            {
                BinaryOpKind.And when left.Value is bool leftBool && right.Value is bool rightBool => Succeed(
                    CreateFoldedLiteral(leftBool && rightBool, node),
                    out folded
                ),
                BinaryOpKind.Or when left.Value is bool leftBool && right.Value is bool rightBool => Succeed(
                    CreateFoldedLiteral(leftBool || rightBool, node),
                    out folded
                ),
                BinaryOpKind.Equal or BinaryOpKind.IsNotDistinctFrom => Succeed(
                    CreateFoldedLiteral(CompareLiteralValues(left.Value, right.Value) == 0, node),
                    out folded
                ),
                BinaryOpKind.NotEqual or BinaryOpKind.IsDistinctFrom => Succeed(
                    CreateFoldedLiteral(CompareLiteralValues(left.Value, right.Value) != 0, node),
                    out folded
                ),
                BinaryOpKind.GreaterThan => Succeed(
                    CreateFoldedLiteral(CompareLiteralValues(left.Value, right.Value) > 0, node),
                    out folded
                ),
                BinaryOpKind.LessThan => Succeed(
                    CreateFoldedLiteral(CompareLiteralValues(left.Value, right.Value) < 0, node),
                    out folded
                ),
                BinaryOpKind.GreaterOrEqual => Succeed(
                    CreateFoldedLiteral(CompareLiteralValues(left.Value, right.Value) >= 0, node),
                    out folded
                ),
                BinaryOpKind.LessOrEqual => Succeed(
                    CreateFoldedLiteral(CompareLiteralValues(left.Value, right.Value) <= 0, node),
                    out folded
                ),
                BinaryOpKind.SqlStringConcatenate or BinaryOpKind.StringConcatenate => Succeed(
                    CreateFoldedLiteral(string.Concat(left.Value, right.Value), node),
                    out folded
                ),
                BinaryOpKind.Add when node.ReturnType == typeof(string) => Succeed(
                    CreateFoldedLiteral(string.Concat(left.Value, right.Value), node),
                    out folded
                ),
                _ => TryFoldNumericBinary(node, left.Value, right.Value, out folded),
            };
        }
        catch (OverflowException)
        {
            ReportArithmeticOverflow(node);
            return false;
        }
        catch (ArithmeticException)
        {
            return false;
        }
        catch (InvalidCastException)
        {
            return false;
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private bool TryFoldNullBinary(BinaryOp node, object? left, object? right, out IrExpression folded)
    {
        folded = node;

        if (left is not null && right is not null)
            return false;

        if (
            knownValues != null
            && node.ReturnType == typeof(string)
            && node.Kind is BinaryOpKind.Add or BinaryOpKind.StringConcatenate
        )
            return Succeed(CreateFoldedLiteral(string.Concat(left, right), node), out folded);

        return node.Kind switch
        {
            BinaryOpKind.Equal
            or BinaryOpKind.NotEqual
            or BinaryOpKind.GreaterThan
            or BinaryOpKind.LessThan
            or BinaryOpKind.GreaterOrEqual
            or BinaryOpKind.LessOrEqual when node.UsesSqlNullSemantics => Succeed(
                CreateFoldedLiteral(null, node),
                out folded
            ),
            BinaryOpKind.Equal or BinaryOpKind.IsNotDistinctFrom => Succeed(
                CreateFoldedLiteral(left is null && right is null, node),
                out folded
            ),
            BinaryOpKind.NotEqual or BinaryOpKind.IsDistinctFrom => Succeed(
                CreateFoldedLiteral(left is not null || right is not null, node),
                out folded
            ),
            BinaryOpKind.Add
            or BinaryOpKind.Subtract
            or BinaryOpKind.Multiply
            or BinaryOpKind.Divide
            or BinaryOpKind.Modulo
            or BinaryOpKind.SqlStringConcatenate
            or BinaryOpKind.StringConcatenate => Succeed(CreateFoldedLiteral(null, node), out folded),
            _ => false,
        };
    }

    private bool TryFoldNumericBinary(BinaryOp node, object left, object right, out IrExpression folded)
    {
        folded = node;

        if (!ConstantOperatorEvaluator.IsNumeric(left) || !ConstantOperatorEvaluator.IsNumeric(right))
            return false;

        var operation = node.Kind switch
        {
            BinaryOpKind.Add => ConstantOperatorKind.Add,
            BinaryOpKind.Subtract => ConstantOperatorKind.Subtract,
            BinaryOpKind.Multiply => ConstantOperatorKind.Multiply,
            BinaryOpKind.Divide => ConstantOperatorKind.Divide,
            BinaryOpKind.Modulo => ConstantOperatorKind.Modulo,
            BinaryOpKind.BitwiseAnd => ConstantOperatorKind.BitwiseAnd,
            BinaryOpKind.BitwiseOr => ConstantOperatorKind.BitwiseOr,
            BinaryOpKind.BitwiseXor => ConstantOperatorKind.BitwiseXor,
            BinaryOpKind.LeftShift => ConstantOperatorKind.LeftShift,
            BinaryOpKind.RightShift => ConstantOperatorKind.RightShift,
            _ => (ConstantOperatorKind?)null,
        };

        if (operation is null)
            return false;

        if (
            (operation == ConstantOperatorKind.Divide || operation == ConstantOperatorKind.Modulo)
            && ConstantOperatorEvaluator.IsNonFloatingZero(left, right)
        )
        {
            ReportDivisionByZero(node);
            return false;
        }

        var value = ConstantOperatorEvaluator.EvaluateNumeric(operation.Value, left, right, node.ReturnType);
        return Succeed(CreateFoldedLiteral(value, node), out folded);
    }

    private static int? CompareLiteralValues(object left, object right)
    {
        return ConstantOperatorEvaluator.CompareValues(left, right);
    }
}
