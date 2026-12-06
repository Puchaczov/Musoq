using System.Collections.Generic;
using Musoq.Parser.Diagnostics;
using Musoq.Parser.Nodes;

namespace Musoq.Evaluator.Visitors;

internal static partial class PredicateAdvisoryAnalyzer
{
    private static void ReportProvenAnd(
        SemanticAdvisoryContext context,
        PredicateConstantResolver resolver,
        AndNode node
    )
    {
        if (!HaveContradictoryFacts(context, resolver, node))
            return;

        context.Report(
            DiagnosticCode.MQ5011_ContradictoryCondition,
            "Predicate conditions cannot be true at the same time.",
            node.Span
        );
    }

    private static bool HaveContradictoryFacts(
        SemanticAdvisoryContext context,
        PredicateConstantResolver resolver,
        AndNode node
    ) =>
        TryCreateFact(resolver, node.Left, out var left)
        && TryCreateFact(resolver, node.Right, out var right)
        && AdvisoryNumericFacts.SameColumn(left.Column, right.Column)
        && context.IsStableColumn(left.Column)
        && FactsContradict(left, right);

    private static bool TryCreateFact(PredicateConstantResolver resolver, Node node, out PredicateFact fact)
    {
        if (node is not BinaryNode comparison || !IsComparison(node) || node is DiffNode)
        {
            fact = default;
            return false;
        }

        if (
            comparison.Left is AccessColumnNode leftColumn
            && TryGetValue(resolver, comparison.Right, leftColumn, out var rightValue)
        )
        {
            fact = CreateFact(leftColumn, node, rightValue, false);
            return true;
        }

        if (
            comparison.Right is AccessColumnNode rightColumn
            && TryGetValue(resolver, comparison.Left, rightColumn, out var leftValue)
        )
        {
            fact = CreateFact(rightColumn, node, leftValue, true);
            return true;
        }

        fact = default;
        return false;
    }

    private static PredicateFact CreateFact(AccessColumnNode column, Node comparison, object? value, bool reversed)
    {
        var kind = comparison switch
        {
            EqualityNode => FactKind.Equal,
            GreaterNode => reversed ? FactKind.Upper : FactKind.Lower,
            GreaterOrEqualNode => reversed ? FactKind.UpperInclusive : FactKind.LowerInclusive,
            LessNode => reversed ? FactKind.Lower : FactKind.Upper,
            LessOrEqualNode => reversed ? FactKind.LowerInclusive : FactKind.UpperInclusive,
            _ => FactKind.Equal,
        };
        return new PredicateFact(column, kind, value);
    }

    private static bool FactsContradict(PredicateFact left, PredicateFact right)
    {
        if (left.Kind == FactKind.Equal && right.Kind == FactKind.Equal)
            return !ValuesEqual(left.Value, right.Value);

        if (left.Kind == FactKind.Equal)
            return !Satisfies(left.Value, right);

        if (right.Kind == FactKind.Equal)
            return !Satisfies(right.Value, left);

        return IsLower(left) && IsUpper(right)
            ? BoundsContradict(left, right)
            : IsLower(right) && IsUpper(left) && BoundsContradict(right, left);
    }

    private static bool Satisfies(object? value, PredicateFact fact)
    {
        if (
            !AdvisoryNumericFacts.TryNumber(value, out var actual)
            || !AdvisoryNumericFacts.TryNumber(fact.Value, out var bound)
        )
            return true;

        return fact.Kind switch
        {
            FactKind.Lower => actual > bound,
            FactKind.LowerInclusive => actual >= bound,
            FactKind.Upper => actual < bound,
            FactKind.UpperInclusive => actual <= bound,
            _ => true,
        };
    }

    private static bool BoundsContradict(PredicateFact lower, PredicateFact upper)
    {
        if (
            !AdvisoryNumericFacts.TryNumber(lower.Value, out var low)
            || !AdvisoryNumericFacts.TryNumber(upper.Value, out var high)
        )
            return false;

        return low > high || low == high && (lower.Kind == FactKind.Lower || upper.Kind == FactKind.Upper);
    }

    private static bool TryGetValue(
        PredicateConstantResolver resolver,
        Node node,
        AccessColumnNode column,
        out object? value
    )
    {
        var resolved = resolver.Resolve(node);
        if (resolved is not ConstantValueNode constant || resolved is NullNode)
        {
            value = null;
            return false;
        }

        value = constant.ObjValue;
        var type = Nullable.GetUnderlyingType(column.ReturnType) ?? column.ReturnType;
        if (type == typeof(decimal) || AdvisoryNumericFacts.IntegralDomain(type).HasValue)
            return AdvisoryNumericFacts.TryNumber(value, out _);
        return (type == typeof(string) || type == typeof(bool)) && value?.GetType() == type;
    }

    private static bool TryFindNullOperand(PredicateConstantResolver resolver, Node node, out Node nullOperand)
    {
        if (node is not BinaryNode comparison)
        {
            nullOperand = null!;
            return false;
        }

        if (resolver.Resolve(comparison.Left) is NullNode leftNull)
        {
            nullOperand = leftNull;
            return true;
        }

        if (resolver.Resolve(comparison.Right) is NullNode rightNull)
        {
            nullOperand = rightNull;
            return true;
        }

        nullOperand = null!;
        return false;
    }

    private static bool HasNullConstant(Node node, IReadOnlyDictionary<string, ScriptVariableDefinition> variables)
    {
        if (node is not BinaryNode comparison)
            return false;

        return IsNullValue(comparison.Left, variables) || IsNullValue(comparison.Right, variables);
    }

    private static bool IsNullValue(Node node, IReadOnlyDictionary<string, ScriptVariableDefinition> variables)
    {
        if (node is NullNode)
            return true;

        if (node is ParameterReferenceNode parameter && variables.TryGetValue(parameter.Name, out var definition))
            return definition.Value is null;

        if (node is ScriptVariableReferenceNode variable && variables.TryGetValue(variable.Name, out definition))
            return definition.Value is null;

        return false;
    }

    private static string ColumnKey(AccessColumnNode column) => $"{column.Alias}.{column.Name}";

    private static bool IsLower(PredicateFact fact) => fact.Kind is FactKind.Lower or FactKind.LowerInclusive;

    private static bool IsUpper(PredicateFact fact) => fact.Kind is FactKind.Upper or FactKind.UpperInclusive;

    private static bool ValuesEqual(object? left, object? right)
    {
        if (
            AdvisoryNumericFacts.TryNumber(left, out var leftNumber)
            && AdvisoryNumericFacts.TryNumber(right, out var rightNumber)
        )
            return leftNumber == rightNumber;

        return Equals(left, right);
    }

    private enum FactKind
    {
        Equal,
        Lower,
        LowerInclusive,
        Upper,
        UpperInclusive,
    }

    private readonly record struct PredicateFact(AccessColumnNode Column, FactKind Kind, object? Value);
}
