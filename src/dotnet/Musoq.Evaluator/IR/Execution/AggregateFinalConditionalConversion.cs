using Musoq.Evaluator.IR.Expressions;

namespace Musoq.Evaluator.IR.Execution;

internal static class AggregateFinalConditionalConversion
{
    internal static LoweringAttempt<ExecutionExpression> Convert(
        CaseWhen expression,
        AggregateFinalizationContext context
    )
    {
        var branches = new ExecutionCaseWhenBranch[expression.Branches.Length];
        for (var index = 0; index < branches.Length; index++)
        {
            var branch = expression.Branches[index];
            var condition = PhysicalLoweringImplementation.ConvertAggregateFinalExpression(branch.Condition, context);
            if (!condition.IsBuilt)
                return condition;
            var result = PhysicalLoweringImplementation.ConvertAggregateFinalExpression(branch.Result, context);
            if (!result.IsBuilt)
                return result;
            branches[index] = new ExecutionCaseWhenBranch(condition.Value, result.Value);
        }

        ExecutionExpression? otherwise = null;
        if (expression.ElseExpression is { } alternative)
        {
            var result = PhysicalLoweringImplementation.ConvertAggregateFinalExpression(alternative, context);
            if (!result.IsBuilt)
                return result;
            otherwise = result.Value;
        }

        return LoweringAttempt<ExecutionExpression>.Built(ComputedValueBinding.Case(branches, otherwise, expression));
    }

    internal static LoweringAttempt<ExecutionExpression> Convert(
        Coalesce expression,
        AggregateFinalizationContext context
    )
    {
        var values = new ExecutionExpression[expression.Expressions.Length];
        for (var index = 0; index < values.Length; index++)
        {
            var result = PhysicalLoweringImplementation.ConvertAggregateFinalExpression(
                expression.Expressions[index],
                context
            );
            if (!result.IsBuilt)
                return result;
            values[index] = result.Value;
        }

        return LoweringAttempt<ExecutionExpression>.Built(ComputedValueBinding.Coalesce(values, expression));
    }
}
