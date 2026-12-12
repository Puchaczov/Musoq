using System.Collections.Generic;
using System.Linq;
using Musoq.Parser;
using Musoq.Parser.Diagnostics;
using Musoq.Parser.Nodes;
using Musoq.Parser.Nodes.From;
using Musoq.Plugins;

namespace Musoq.Evaluator.Visitors;

internal sealed partial class QueryShapeAdvisoryAnalyzer(SemanticAdvisoryContext context)
{
    private HashSet<(JoinType Type, TextSpan Span)>? _authoredJoinPredicates;
    private Dictionary<TextSpan, long>? _setSliceCardinalities;

    public static void Analyze(SemanticAdvisoryContext context)
    {
        var analyzer = new QueryShapeAdvisoryAnalyzer(context);
        analyzer.Visit(context.Query.Expression, null);
        if (context.EnableQueryIntentHints)
            analyzer.CheckOutputLabels(context.Query.Expression);
    }

    private void Visit(Node node, QueryNode? scope)
    {
        context.ThrowIfCancellationRequested();
        switch (node)
        {
            case QueryNode query:
                scope = query;
                if (query.OrderBy is not null && (query.Skip is not null || query.Take is not null))
                    CheckSlice(query.OrderBy, query.Skip, query.Take, KnownSliceSize(query));
                break;
            case SetOperatorNode set:
                if (set.ResultOrderBy is not null && (set.ResultSkip is not null || set.ResultTake is not null))
                    CheckSlice(set.ResultOrderBy, set.ResultSkip, set.ResultTake, KnownSetSize(set));
                break;
            case WindowFunctionNode window when scope is not null:
                CheckWindow(window, scope);
                break;
            case JoinFromNode join:
                CheckJoin(join);
                break;
        }

        if (context.EnableQueryIntentHints)
            CheckIntent(node, scope);

        foreach (var child in ParserNodeTraversalRegistry.EnumerateChildren(node))
            Visit(child, scope);
    }

    private static long? KnownInputSize(QueryNode query)
    {
        if (
            (query.GroupBy is null || query.GroupBy is { Fields: [{ HasSpan: false }], Having: null })
            && query.Select.Fields.Any(field => ContainsAggregate(field.Expression))
        )
            return 1;

        return UnwrapSource(query.From) is ValuesFromNode values ? values.Rows.Count : null;
    }

    private static long? KnownSetSize(Node node) =>
        node switch
        {
            QueryNode query => KnownInputSize(query),
            SingleSetNode single => KnownInputSize(single.Query),
            SetOperatorNode set => KnownSetSize(set.Left) + KnownSetSize(set.Right),
            _ => null,
        };

    private long? KnownSliceSize(QueryNode query)
    {
        if (KnownInputSize(query) is { } known)
            return known;
        if (
            UnwrapSource(query.From) is not InMemoryTableFromNode
            || (query.Take?.Expression ?? query.Skip?.Expression) is not { HasSpan: true } count
        )
            return null;

        // The computed set-result ordering rewrite moves the slice to a generated query.
        // Its count token still identifies the original set result and its row bound.
        if (_setSliceCardinalities is null)
        {
            _setSliceCardinalities = [];
            CollectSetSliceCardinalities(context.AuthoredQuery, _setSliceCardinalities);
        }

        return _setSliceCardinalities.TryGetValue(count.Span, out var bound) ? bound : null;
    }

    private static void CollectSetSliceCardinalities(Node node, Dictionary<TextSpan, long> cardinalities)
    {
        if (
            node is SetOperatorNode set
            && (set.ResultTake?.Expression ?? set.ResultSkip?.Expression) is { HasSpan: true } count
            && KnownSetSize(set) is { } bound
        )
            cardinalities.TryAdd(count.Span, bound);

        foreach (var child in ParserNodeTraversalRegistry.EnumerateChildren(node))
            CollectSetSliceCardinalities(child, cardinalities);
    }

    private static FromNode UnwrapSource(FromNode source) =>
        source switch
        {
            ExpressionFromNode expression => UnwrapSource(expression.Expression),
            JoinNode join => join.Join,
            _ => source,
        };

    private static bool ContainsAggregate(Node node)
    {
        if (node is AccessMethodNode { IsAggregate: true })
            return true;
        if (node is WindowFunctionNode or ScalarSubqueryNode or QueryNode)
            return false;

        return ParserNodeTraversalRegistry.EnumerateChildren(node).Any(ContainsAggregate);
    }

    private void CheckSlice(OrderByNode order, SkipNode? skipNode, TakeNode? takeNode, long? inputSize)
    {
        if (order.Fields.Length == 0)
            return;

        var skip = ReadCount(skipNode?.Expression);
        var take = ReadCount(takeNode?.Expression);
        if (
            takeNode is not null && take == 0
            || inputSize is { } known && (known <= 1 || skip >= known || skip == 0 && take >= known)
        )
            return;
        if (skip == 0 && takeNode is null)
            return;
        if (!order.Fields.All(field => IsInvariant(field.Expression)))
            return;

        ReportConstantOrdering(order.Fields[0].Expression, "The slice");
    }

    private decimal? ReadCount(Node? expression)
    {
        if (expression is null)
            return 0;
        return AdvisoryNumericFacts.TryNumber(context.Constants.Resolve(expression), out var value) ? value : null;
    }

    private void CheckWindow(WindowFunctionNode window, QueryNode scope)
    {
        if (
            window.FunctionCall.Method?.DeclaringType != typeof(LibraryBase)
            || !string.Equals(window.FunctionCall.Method.Name, nameof(LibraryBase.RowNumber), StringComparison.Ordinal)
            || KnownInputSize(scope) is <= 1
        )
            return;

        var specification =
            window.WindowSpecification
            ?? scope
                .Window?.Definitions.FirstOrDefault(definition =>
                    string.Equals(definition.Name, window.WindowName, StringComparison.OrdinalIgnoreCase)
                )
                ?.Specification;
        if (
            specification is not { OrderByFields.Length: > 0 }
            || !specification.OrderByFields.All(field => IsInvariant(field.Expression))
        )
            return;
        if (
            UnwrapSource(scope.From) is ValuesFromNode values
            && specification.PartitionFields.Any(field =>
                field.Expression is AccessColumnNode column && InlineValuesEvidence.IsUniqueLiteralKey(values, column)
            )
        )
            return;

        var location = window.IsNamedWindowReference ? window : specification.OrderByFields[0].Expression;
        ReportConstantOrdering(location, "ROW_NUMBER");
    }

    private bool IsInvariant(Node expression)
    {
        if (context.Constants.Resolve(expression) is ConstantValueNode or NullNode)
            return true;

        return expression is StarNode product
            && AdvisoryNumericFacts.IntegralDomain(product.ReturnType!).HasValue
            && (
                IsIntegralZero(product.Left) && IsStableNonNullableIntegralColumn(product.Right)
                || IsIntegralZero(product.Right) && IsStableNonNullableIntegralColumn(product.Left)
            );
    }

    private bool IsIntegralZero(Node expression) =>
        expression.ReturnType is { } type
        && AdvisoryNumericFacts.IntegralDomain(type).HasValue
        && AdvisoryNumericFacts.TryNumber(context.Constants.Resolve(expression), out var value)
        && value == 0;

    private bool IsStableNonNullableIntegralColumn(Node expression) =>
        expression is AccessColumnNode column
        && AdvisoryNumericFacts.IntegralDomain(column.ReturnType).HasValue
        && context.IsStableColumn(column);

    private void ReportConstantOrdering(Node source, string operation)
    {
        context.Report(
            DiagnosticCode.MQ5029_AmbiguousRowSelection,
            $"{operation} sorts by keys that have the same value on every eligible row, so selection can depend on source encounter order.",
            source.Span,
            new AdvisoryGuidance(
                "Order by a varying key and add a tie-breaker when the choice among tied rows matters.",
                "constantOrderingKeys"
            )
        );
    }

    private void CheckJoin(JoinFromNode join)
    {
        if (join.JoinType is JoinType.AsOf or JoinType.AsOfLeft)
        {
            if (
                join is { TieBreak: null, Source: ValuesFromNode, With: ValuesFromNode }
                && IsAuthored(join)
                && InlineValuesEvidence.HasNearestTie(context, join)
            )
                context.Report(
                    DiagnosticCode.MQ5029_AmbiguousRowSelection,
                    "ASOF JOIN has multiple nearest right-side rows at the same match key. The selected row depends on source encounter order.",
                    join.Expression.Span,
                    new AdvisoryGuidance(
                        "Add TIE BREAK BY using a right-side key that distinguishes the nearest candidates.",
                        "asofNearestMatchTie"
                    )
                );
            return;
        }

        if (
            join.JoinType is not (JoinType.Inner or JoinType.OuterLeft or JoinType.OuterRight or JoinType.OuterFull)
            || !join.Expression.HasSpan
            || !IsAuthored(join)
            || PredicateAdvisoryAnalyzer.FindDominatingOperand(join.Expression, outcome: true) is not null
        )
            return;

        ReportUnrestrictedSide(join);
    }

    private void ReportUnrestrictedSide(JoinFromNode join)
    {
        var sources = new AsOfJoinSourceReferences(join.Source, join.With);
        foreach (var branch in AdvisoryPredicateTerms.Flatten(join.Expression, alternatives: true))
        {
            if (
                !branch.HasSpan
                || !IsStableBranch(branch)
                || PredicateAdvisoryAnalyzer.FindDominatingOperand(branch, outcome: false) is not null
                || AdvisoryNumericFacts.GetCondition(context, context.Constants, branch) is { InDomain.IsEmpty: true }
            )
                continue;
            var side = sources.GetSides(branch);
            if (side is not (AsOfJoinSourceReferences.Side.Left or AsOfJoinSourceReferences.Side.Right))
                continue;
            var unrestricted = side == AsOfJoinSourceReferences.Side.Left ? join.With.Alias : join.Source.Alias;
            context.Report(
                DiagnosticCode.MQ5028_UnrestrictedJoinSide,
                $"This JOIN ON condition can match every row from '{unrestricted}' when the other input satisfies it.",
                branch.Span,
                new AdvisoryGuidance(
                    "Add the intended match predicate between the two inputs, or group the Boolean conditions to keep that predicate required."
                )
            );
        }
    }

    private bool IsStableBranch(Node node) =>
        node switch
        {
            AccessMethodNode { FunctionToken: Musoq.Parser.Tokens.IntervalPredicateToken } interval =>
                interval.Arguments.Args.All(IsStableBranch),
            AccessColumnNode column => context.IsStableColumn(column),
            ConstantValueNode or NullNode => true,
            AndNode
            or OrNode
            or NotNode
            or IsNullNode
            or EqualityNode
            or DiffNode
            or GreaterNode
            or GreaterOrEqualNode
            or LessNode
            or LessOrEqualNode => ParserNodeTraversalRegistry.EnumerateChildren(node).All(IsStableBranch),
            _ => false,
        };

    private bool IsAuthored(JoinFromNode join)
    {
        if (_authoredJoinPredicates is null)
        {
            _authoredJoinPredicates = [];
            CollectAuthoredJoins(context.AuthoredQuery.Expression, _authoredJoinPredicates);
        }

        return _authoredJoinPredicates.Contains((join.JoinType, join.Expression.Span));
    }

    private static void CollectAuthoredJoins(Node node, HashSet<(JoinType, TextSpan)> predicates)
    {
        if (node is JoinFromNode { Expression.HasSpan: true } join)
            predicates.Add((join.JoinType, join.Expression.Span));

        foreach (var child in ParserNodeTraversalRegistry.EnumerateChildren(node))
            CollectAuthoredJoins(child, predicates);
    }
}
