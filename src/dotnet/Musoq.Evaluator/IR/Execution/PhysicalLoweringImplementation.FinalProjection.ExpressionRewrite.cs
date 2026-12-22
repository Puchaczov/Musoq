using System.Collections.Generic;
using System.Linq;
using Musoq.Evaluator.IR.Bindings;
using Musoq.Evaluator.IR.Expressions;
using Musoq.Evaluator.IR.Logical.Nodes;
using Musoq.Evaluator.IR.Physical;
using Musoq.Evaluator.IR.Physical.Nodes;
using Musoq.Evaluator.IR.Planning;
using IrExpressionPrinter = Musoq.Evaluator.IR.Expressions.IrExpressionPrinter;

namespace Musoq.Evaluator.IR.Execution;

internal sealed partial class PhysicalLoweringImplementation
{
    private static Dictionary<string, IrExpression> CreateProducerProjectionExpressionMap(
        IReadOnlyList<ProjectedField> fields
    )
    {
        var expressions = new Dictionary<string, IrExpression>(StringComparer.OrdinalIgnoreCase);
        var ambiguousNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var field in fields)
        {
            AddProducerProjectionExpression(expressions, ambiguousNames, field.OutputName, field.Expression);
            AddProducerProjectionExpression(
                expressions,
                ambiguousNames,
                GetUnqualifiedProjectionName(field.OutputName),
                field.Expression
            );
            AddProducerProjectionExpression(
                expressions,
                ambiguousNames,
                IrExpressionPrinter.Print(field.Expression),
                field.Expression
            );

            if (field.Expression is ColumnRef columnRef)
            {
                AddProducerProjectionExpression(
                    expressions,
                    ambiguousNames,
                    CreateQualifiedColumnName(columnRef),
                    field.Expression
                );
            }
        }

        return expressions;
    }

    private static void AddProducerProjectionExpression(
        Dictionary<string, IrExpression> expressions,
        HashSet<string> ambiguousNames,
        string name,
        IrExpression expression
    )
    {
        if (string.IsNullOrWhiteSpace(name) || ambiguousNames.Contains(name))
            return;

        if (!expressions.TryGetValue(name, out var existingExpression))
        {
            expressions[name] = expression;
            return;
        }

        if (Equals(existingExpression, expression))
            return;

        expressions.Remove(name);
        ambiguousNames.Add(name);
    }

    private static string GetUnqualifiedProjectionName(string fieldName)
    {
        var separatorIndex = fieldName.LastIndexOf('.');
        return separatorIndex < 0 ? fieldName : fieldName[(separatorIndex + 1)..];
    }

    private readonly record struct FinalJoinBindings(
        IReadOnlyDictionary<string, IrExpression> Fields,
        PhysicalCteRefNode Source,
        PhysicalNode? RecursiveInput = null
    )
    {
        public bool IsRecursiveInnerJoin =>
            RecursiveInput
                is PhysicalHashJoinNode { Kind: JoinKind.Inner }
                    or PhysicalNestedLoopJoinNode { Kind: JoinKind.Inner }
                    or PhysicalSortMergeJoinNode { Kind: JoinKind.Inner };
    }

    private static IrExpression? RewriteFinalJoinExpression(
        IrExpression expression,
        IReadOnlyDictionary<string, IrExpression> projectedExpressions,
        PhysicalCteRefNode cteRef
    ) => RewriteFinalJoinExpression(expression, new FinalJoinBindings(projectedExpressions, cteRef));

    private static IrExpression[]? RewriteFinalJoinExpressions(
        IReadOnlyList<IrExpression> expressions,
        IReadOnlyDictionary<string, IrExpression> projectedExpressions,
        PhysicalCteRefNode cteRef
    ) => RewriteFinalJoinExpressions(expressions, new FinalJoinBindings(projectedExpressions, cteRef));

    private static IrExpression? RewriteFinalJoinExpression(IrExpression expression, FinalJoinBindings scope)
    {
        return expression switch
        {
            ColumnRef columnRef => RewriteFinalJoinColumnRef(columnRef, scope),
            Literal or WildcardLiteral or RowPresence => expression,
            ScriptParameterRef when scope.IsRecursiveInnerJoin => expression,
            BinaryOp binary => RewriteBinaryFinalJoinExpression(binary, scope),
            UnaryOp unary => RewriteUnaryFinalJoinExpression(unary, scope),
            StrictCast strictCast => RewriteStrictCastFinalJoinExpression(strictCast, scope),
            MethodCall methodCall => RewriteMethodFinalJoinExpression(methodCall, scope),
            SubqueryExpression subquery => RewriteSubqueryFinalJoinExpression(subquery, scope),
            IsNullCheck isNull => RewriteIsNullFinalJoinExpression(isNull, scope),
            InCheck inCheck => RewriteInFinalJoinExpression(inCheck, scope),
            PatternMatch pattern => RewritePatternFinalJoinExpression(pattern, scope),
            Between between => RewriteBetweenFinalJoinExpression(between, scope),
            CaseWhen caseWhen => RewriteCaseWhenFinalJoinExpression(caseWhen, scope),
            Coalesce coalesce => RewriteCoalesceFinalJoinExpression(coalesce, scope),
            ArrayAccess arrayAccess => RewriteArrayAccessFinalJoinExpression(arrayAccess, scope),
            _ => null,
        };
    }

    private static IrExpression? RewriteFinalJoinColumnRef(ColumnRef columnRef, FinalJoinBindings scope)
    {
        var qualifiedName = CreateQualifiedColumnName(columnRef);
        if (scope.Fields.TryGetValue(qualifiedName, out var qualifiedExpression))
            return qualifiedExpression;

        if (scope.Fields.TryGetValue(columnRef.ColumnName, out var columnExpression))
            return columnExpression;

        return IsCteColumnRef(columnRef, scope.Source) ? null : columnRef;
    }

    private static string CreateQualifiedColumnName(ColumnRef columnRef)
    {
        return string.IsNullOrWhiteSpace(columnRef.Alias)
            ? columnRef.ColumnName
            : $"{columnRef.Alias}.{columnRef.ColumnName}";
    }

    private static bool IsCteColumnRef(ColumnRef columnRef, PhysicalCteRefNode cteRef)
    {
        return string.IsNullOrWhiteSpace(columnRef.Alias)
            || string.Equals(columnRef.Alias, cteRef.Alias, StringComparison.OrdinalIgnoreCase)
            || string.Equals(columnRef.Alias, cteRef.CteName, StringComparison.OrdinalIgnoreCase);
    }

    private static IrExpression? RewriteBinaryFinalJoinExpression(BinaryOp binary, FinalJoinBindings scope)
    {
        var left = RewriteFinalJoinExpression(binary.Left, scope);
        var right = RewriteFinalJoinExpression(binary.Right, scope);

        return left == null || right == null ? null : binary with { Left = left, Right = right };
    }

    private static IrExpression? RewriteUnaryFinalJoinExpression(UnaryOp unary, FinalJoinBindings scope)
    {
        var operand = RewriteFinalJoinExpression(unary.Operand, scope);

        return operand == null ? null : unary with { Operand = operand };
    }

    private static IrExpression? RewriteStrictCastFinalJoinExpression(StrictCast strictCast, FinalJoinBindings scope)
    {
        var expression = RewriteFinalJoinExpression(strictCast.Expression, scope);

        return expression == null ? null : strictCast with { Expression = expression };
    }

    private static IrExpression? RewriteSubqueryFinalJoinExpression(
        SubqueryExpression subquery,
        FinalJoinBindings scope
    )
    {
        var bindings = RewriteFinalJoinExpressions(subquery.Bindings, scope);
        var operand = subquery.Operand is null ? null : RewriteFinalJoinExpression(subquery.Operand, scope);
        return bindings is null || subquery.Operand is not null && operand is null
            ? null
            : subquery with
            {
                Bindings = bindings,
                Operand = operand,
            };
    }

    private static IrExpression? RewriteMethodFinalJoinExpression(MethodCall methodCall, FinalJoinBindings scope)
    {
        var arguments = RewriteFinalJoinExpressions(methodCall.Arguments, scope);

        return arguments == null
            ? null
            : ByteBufferPlanRewrite.Projection(
                methodCall,
                arguments,
                input => RewriteFinalJoinExpression(input, scope)
            );
    }

    private static IrExpression? RewriteIsNullFinalJoinExpression(IsNullCheck isNull, FinalJoinBindings scope)
    {
        var expression = RewriteFinalJoinExpression(isNull.Expression, scope);

        return expression == null ? null : isNull with { Expression = expression };
    }

    private static IrExpression? RewriteInFinalJoinExpression(InCheck inCheck, FinalJoinBindings scope)
    {
        var expression = RewriteFinalJoinExpression(inCheck.Expression, scope);
        var values = RewriteFinalJoinExpressions(inCheck.Values, scope);

        return expression == null || values == null ? null : inCheck with { Expression = expression, Values = values };
    }

    private static IrExpression? RewritePatternFinalJoinExpression(PatternMatch pattern, FinalJoinBindings scope)
    {
        var expression = RewriteFinalJoinExpression(pattern.Expression, scope);
        var patternExpression = RewriteFinalJoinExpression(pattern.Pattern, scope);

        return expression == null || patternExpression == null
            ? null
            : pattern with
            {
                Expression = expression,
                Pattern = patternExpression,
            };
    }

    private static IrExpression? RewriteBetweenFinalJoinExpression(Between between, FinalJoinBindings scope)
    {
        var expression = RewriteFinalJoinExpression(between.Expression, scope);
        var low = RewriteFinalJoinExpression(between.Low, scope);
        var high = RewriteFinalJoinExpression(between.High, scope);

        return expression == null || low == null || high == null
            ? null
            : between with
            {
                Expression = expression,
                Low = low,
                High = high,
            };
    }

    private static IrExpression? RewriteCaseWhenFinalJoinExpression(CaseWhen caseWhen, FinalJoinBindings scope)
    {
        var branches = new CaseWhenBranch[caseWhen.Branches.Length];
        for (var index = 0; index < caseWhen.Branches.Length; index++)
        {
            var branch = caseWhen.Branches[index];
            var condition = RewriteFinalJoinExpression(branch.Condition, scope);
            var result = RewriteFinalJoinExpression(branch.Result, scope);
            if (condition == null || result == null)
                return null;

            branches[index] = branch with { Condition = condition, Result = result };
        }

        if (caseWhen.ElseExpression == null)
            return caseWhen with { Branches = branches };

        var elseExpression = RewriteFinalJoinExpression(caseWhen.ElseExpression, scope);
        return elseExpression == null ? null : caseWhen with { Branches = branches, ElseExpression = elseExpression };
    }

    private static IrExpression? RewriteCoalesceFinalJoinExpression(Coalesce coalesce, FinalJoinBindings scope)
    {
        var expressions = RewriteFinalJoinExpressions(coalesce.Expressions, scope);

        return expressions == null ? null : coalesce with { Expressions = expressions.ToArray() };
    }

    private static IrExpression? RewriteArrayAccessFinalJoinExpression(ArrayAccess arrayAccess, FinalJoinBindings scope)
    {
        var array = RewriteFinalJoinExpression(arrayAccess.Array, scope);
        var index = RewriteFinalJoinExpression(arrayAccess.Index, scope);

        return array == null || index == null ? null : arrayAccess with { Array = array, Index = index };
    }

    private static IrExpression[]? RewriteFinalJoinExpressions(
        IReadOnlyList<IrExpression> expressions,
        FinalJoinBindings scope
    )
    {
        var rewritten = new IrExpression[expressions.Count];
        for (var index = 0; index < expressions.Count; index++)
        {
            var expression = RewriteFinalJoinExpression(expressions[index], scope);
            if (expression == null)
                return null;

            rewritten[index] = expression;
        }

        return rewritten;
    }
}
