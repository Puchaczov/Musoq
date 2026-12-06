using Musoq.Parser.Diagnostics;
using Musoq.Parser.Nodes;

namespace Musoq.Evaluator.Visitors;

internal static partial class PredicateAdvisoryAnalyzer
{
    private static bool TryReportNullTest(SemanticAdvisoryContext context, Node predicate)
    {
        if (!predicate.HasSpan)
            return false;

        if (
            predicate is IsNullNode { IsNegated: true, Expression: AccessColumnNode column }
            && IsStaticallyNonNullable(column.ReturnType)
            && context.IsStableColumn(column)
        )
        {
            context.Report(
                DiagnosticCode.MQ5010_TautologicalCondition,
                "IS NOT NULL always passes for this non-nullable column.",
                predicate.Span,
                new AdvisoryGuidance("Remove the redundant test or apply it to a column that can contain NULL.")
            );
            return true;
        }

        if (
            predicate is not (AndNode or OrNode)
            || predicate
                is not BinaryNode
                {
                    Left: IsNullNode { Expression: AccessColumnNode left } leftTest,
                    Right: IsNullNode { Expression: AccessColumnNode right } rightTest,
                }
            || leftTest.IsNegated == rightTest.IsNegated
            || !AdvisoryNumericFacts.SameColumn(left, right)
            || !context.IsStableColumn(left)
        )
            return false;

        if (predicate is OrNode)
            context.Report(
                DiagnosticCode.MQ5010_TautologicalCondition,
                "Predicate always evaluates to true because every value is either NULL or not NULL.",
                predicate.Span
            );
        else
            context.Report(
                DiagnosticCode.MQ5011_ContradictoryCondition,
                "Predicate cannot pass because the same value cannot be both NULL and not NULL.",
                predicate.Span
            );

        return true;
    }

    private static void TryReportNumericContradiction(
        SemanticAdvisoryContext context,
        PredicateConstantResolver resolver,
        Node predicate
    )
    {
        if (!predicate.HasSpan)
            return;
        var problem = GetNumericContradiction(context, resolver, predicate);
        if (problem is not null)
            context.Report(DiagnosticCode.MQ5011_ContradictoryCondition, problem, predicate.Span);
    }

    private static string? GetNumericContradiction(
        SemanticAdvisoryContext context,
        PredicateConstantResolver resolver,
        Node predicate
    )
    {
        if (
            predicate is BetweenNode { Expression: AccessColumnNode column } between
            && context.IsStableColumn(column)
            && (
                AdvisoryNumericFacts
                    .IntegralDomain(Nullable.GetUnderlyingType(column.ReturnType) ?? column.ReturnType)
                    .HasValue
                || (Nullable.GetUnderlyingType(column.ReturnType) ?? column.ReturnType) == typeof(decimal)
            )
            && AdvisoryNumericFacts.TryNumber(resolver.Resolve(between.Min), out var min)
            && AdvisoryNumericFacts.TryNumber(resolver.Resolve(between.Max), out var max)
            && min > max
        )
            return "The BETWEEN bounds are reversed, so no rows can pass this predicate.";

        if (AdvisoryNumericFacts.GetCondition(context, resolver, predicate) is { InDomain.IsEmpty: true })
            return "The comparison cannot match a value in the column's type range.";

        if (predicate is not AndNode and)
            return null;

        var left = AdvisoryNumericFacts.GetCondition(context, resolver, and.Left);
        var right = AdvisoryNumericFacts.GetCondition(context, resolver, and.Right);
        if (
            left is { } a
            && right is { } b
            && AdvisoryNumericFacts.SameColumn(a.Column, b.Column)
            && a.InDomain.Intersect(b.InDomain).IsEmpty
            && !HaveContradictoryFacts(context, resolver, and)
        )
        {
            // The existing scalar comparison proof covers ordinary disjoint ranges.
            // Report the narrower diagnosis when an integral column has no representable value.
            if (
                AdvisoryNumericFacts
                    .IntegralDomain(Nullable.GetUnderlyingType(a.Column.ReturnType) ?? a.Column.ReturnType)
                    .HasValue
            )
                return "The bounds leave no representable integral value, so no rows can pass this predicate.";
        }

        if (
            IsExcludedMembership(resolver, and.Left, and.Right, right)
            || IsExcludedMembership(resolver, and.Right, and.Left, left)
        )
            return "The equality requires a value outside the membership list, so no rows can pass this predicate.";

        return null;
    }

    private static bool IsExcludedMembership(
        PredicateConstantResolver resolver,
        Node membership,
        Node comparison,
        NumericCondition? equality
    )
    {
        if (
            membership is not InNode { Left: AccessColumnNode column, Right: ArgsListNode list }
            || comparison is not EqualityNode
            || equality is not { } exact
            || !AdvisoryNumericFacts.SameColumn(column, exact.Column)
        )
            return false;

        foreach (var member in list.Args)
        {
            var value = resolver.Resolve(member);
            if (value is NullNode)
                continue;
            if (!AdvisoryNumericFacts.TryNumber(value, out var number) || number == exact.Constraint.Lower)
                return false;
        }

        return true;
    }
}
