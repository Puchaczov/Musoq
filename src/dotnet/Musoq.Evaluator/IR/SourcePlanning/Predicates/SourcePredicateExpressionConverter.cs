using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using Musoq.Evaluator.IR.Expressions;

namespace Musoq.Evaluator.IR.SourcePlanning;

internal static partial class SourcePredicateExpressionConverter
{
    public static bool TryConvertPredicate(
        IrExpression expression,
        string sourceAlias,
        [NotNullWhen(true)] out SourcePredicateExpression? predicate,
        TimeSpan? regexMatchTimeout = null
    )
    {
        if (!SourcePredicateGraphValidator.IsWithinBudget(expression, System.Threading.CancellationToken.None))
        {
            predicate = null;
            return false;
        }
        return TryConvertPredicateCore(
            expression,
            sourceAlias,
            regexMatchTimeout ?? Musoq.Runtime.RuntimeCacheOptions.DefaultRegexTimeout,
            out predicate
        );
    }

    private static bool TryConvertPredicateCore(
        IrExpression expression,
        string sourceAlias,
        TimeSpan regexMatchTimeout,
        [NotNullWhen(true)] out SourcePredicateExpression? predicate
    )
    {
        switch (expression)
        {
            case ColumnRef columnRef
                when string.Equals(columnRef.Alias, sourceAlias, StringComparison.OrdinalIgnoreCase):
                predicate = new SourcePredicateColumn(new SourceColumnRef(columnRef.ColumnName));
                return true;
            case Literal literal:
                predicate = new SourcePredicateLiteral(literal.Value);
                return true;
            case BinaryOp { Kind: BinaryOpKind.And or BinaryOpKind.Or } logical:
                if (
                    TryConvertPredicateCore(logical.Left, sourceAlias, regexMatchTimeout, out var leftLogical)
                    && TryConvertPredicateCore(logical.Right, sourceAlias, regexMatchTimeout, out var rightLogical)
                )
                {
                    predicate = new SourcePredicateLogical(
                        logical.Kind == BinaryOpKind.And
                            ? SourcePredicateLogicalOperator.And
                            : SourcePredicateLogicalOperator.Or,
                        leftLogical,
                        rightLogical
                    );
                    return true;
                }

                break;
            case BinaryOp comparison when TryConvertComparisonOperator(comparison.Kind, out var comparisonOperator):
                if (
                    ComparisonOperandBinding.DecimalFloatingType(
                        comparison.Left.ReturnType,
                        comparison.Right.ReturnType
                    ) != null
                )
                    break;

                var comparisonEnum = comparison.Left.EnumType ?? comparison.Right.EnumType;
                if (
                    comparisonEnum != null
                    && comparisonOperator
                        is not (SourcePredicateComparisonOperator.Equal or SourcePredicateComparisonOperator.NotEqual)
                )
                {
                    break;
                }

                if (
                    TryConvertPredicateOperand(
                        comparison.Left,
                        sourceAlias,
                        comparisonEnum,
                        regexMatchTimeout,
                        out var leftComparison
                    )
                    && TryConvertPredicateOperand(
                        comparison.Right,
                        sourceAlias,
                        comparisonEnum,
                        regexMatchTimeout,
                        out var rightComparison
                    )
                )
                {
                    predicate = new SourcePredicateComparison(comparisonOperator, leftComparison, rightComparison);
                    return true;
                }

                break;
            case InCheck inCheck when inCheck.SqlSemantics:
                if (TryConvertPredicateCore(inCheck.Expression, sourceAlias, regexMatchTimeout, out var inExpression))
                {
                    var values = new List<SourcePredicateExpression>(inCheck.Values.Count);
                    foreach (var value in inCheck.Values)
                    {
                        if (
                            !TryConvertPredicateOperand(
                                value,
                                sourceAlias,
                                inCheck.Expression.EnumType,
                                regexMatchTimeout,
                                out var convertedValue
                            )
                        )
                        {
                            predicate = null;
                            return false;
                        }

                        values.Add(convertedValue);
                    }

                    predicate = new SourcePredicateIn(inExpression, values, inCheck.IsNegated);
                    return true;
                }

                break;
            case MethodCall methodCall
                when TryConvertEnumFlagsPredicate(methodCall, sourceAlias, regexMatchTimeout, out predicate):
                return true;
            case PatternMatch patternMatch:
                if (
                    TryConvertPatternMatch(
                        patternMatch,
                        sourceAlias,
                        regexMatchTimeout,
                        isNegated: false,
                        out predicate
                    )
                )
                    return true;

                break;
            case UnaryOp { Kind: UnaryOpKind.Not, Operand: PatternMatch patternMatch }:
                if (
                    TryConvertPatternMatch(patternMatch, sourceAlias, regexMatchTimeout, isNegated: true, out predicate)
                )
                {
                    return true;
                }

                break;
            case IsNullCheck nullCheck:
                if (
                    TryConvertPredicateCore(
                        nullCheck.Expression,
                        sourceAlias,
                        regexMatchTimeout,
                        out var nullExpression
                    )
                )
                {
                    predicate = new SourcePredicateNullCheck(nullExpression, nullCheck.IsNegated);
                    return true;
                }

                break;
        }

        predicate = null;
        return false;
    }
}
