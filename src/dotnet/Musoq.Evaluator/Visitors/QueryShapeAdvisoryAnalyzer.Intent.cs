using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Musoq.Parser;
using Musoq.Parser.Diagnostics;
using Musoq.Parser.Nodes;
using Musoq.Parser.Nodes.From;
using Musoq.Plugins;

namespace Musoq.Evaluator.Visitors;

internal sealed partial class QueryShapeAdvisoryAnalyzer
{
    private Dictionary<TextSpan, TextSpan>? _projectionLocations;

    private void CheckIntent(Node node, QueryNode? scope)
    {
        switch (node)
        {
            case QueryNode { Take: { } take, OrderBy: null } query:
                CheckUnorderedTake(take, query.Skip, KnownInputSize(query));
                break;
            case SetOperatorNode { ResultTake: { } take, ResultOrderBy: null } set:
                CheckUnorderedTake(take, set.ResultSkip, KnownSetSize(set));
                break;
            case AccessMethodNode method when scope is not null:
                CheckJoinAggregate(method, scope);
                break;
            case FSlashNode division:
                CheckIntegerDivision(division);
                break;
            case BetweenNode range:
                CheckDateOnlyEnd(range.Expression, range.Max);
                break;
            case LessOrEqualNode upper:
                CheckDateOnlyEnd(upper.Left, upper.Right);
                break;
            case GreaterOrEqualNode reversedUpper:
                CheckDateOnlyEnd(reversedUpper.Right, reversedUpper.Left);
                break;
        }
    }

    private void CheckUnorderedTake(TakeNode take, SkipNode? skip, long? inputSize)
    {
        var count = ReadCount(take.Expression);
        if (
            count is <= 0
            || skip is not null && ReadCount(skip.Expression) is not 0
            || inputSize is { } known && (known <= 1 || count >= known)
        )
            return;

        ReportHint(
            "unorderedTake",
            "TAKE without ORDER BY can select a different subset when the source encounter order changes.",
            take.FullSpan,
            "Add ORDER BY in the same query block using the keys that identify the rows you want."
        );
    }

    internal static AggregateAdvisoryEvidence? CaptureAggregateEvidence(
        AccessMethodNode authored,
        AccessMethodNode bound
    )
    {
        if (
            authored.HasFilter
            || authored.IsDistinct
            || authored.IsCompilerGenerated
            || !authored.HasSpan
            || bound.Method?.DeclaringType != typeof(LibraryBase)
        )
            return null;

        var span = authored.Span.Through(authored.Arguments.Span);
        return bound.Method.Name switch
        {
            nameof(LibraryBase.Count) when bound.Arguments.Args is [] or [AllColumnsNode] => new(true, null, span),
            nameof(LibraryBase.Sum) when bound.Arguments.Args is [AccessColumnNode measure] => new(
                false,
                measure,
                span
            ),
            _ => null,
        };
    }

    private void CheckJoinAggregate(AccessMethodNode method, QueryNode query)
    {
        if (
            method.Arguments.Args is not [AggregateIdentifierNode { AdvisoryEvidence: { } evidence }]
            || UnwrapSource(query.From) is not JoinFromNode join
        )
            return;

        if (evidence.CountsRows && join.JoinType == JoinType.OuterLeft)
            CheckCountRows(evidence.Span, query, join);
        else if (
            evidence.Measure is { } measure
            && query.Where is null
            && join.JoinType == JoinType.Inner
            && (query.GroupBy is null || query.GroupBy.Fields.All(field => GroupsRepeatedRowsTogether(field, measure)))
            && InlineValuesEvidence.RepeatsInput(context, join, measure)
        )
            ReportHint(
                "aggregationAfterJoinFanout",
                $"This join repeats an input row from '{measure.Alias}', so SUM includes its value more than once.",
                evidence.Span,
                "If each input row should contribute once, aggregate it before joining or make the opposite match key unique."
            );
    }

    private bool GroupsRepeatedRowsTogether(FieldNode field, AccessColumnNode measure) =>
        IsInvariant(field.Expression)
        || field.Expression is AccessColumnNode column
            && string.Equals(column.Alias, measure.Alias, StringComparison.Ordinal)
            && context.IsStableColumn(column);

    private void CheckCountRows(TextSpan span, QueryNode query, JoinFromNode join)
    {
        if (join.With is BinaryFromNode || !IsAuthored(join))
            return;

        var aliases = new AsOfJoinSourceReferences(join.Source, join.With);
        foreach (var term in AdvisoryPredicateTerms.Flatten(join.Expression, alternatives: false))
        {
            if (term is not EqualityNode { Left: AccessColumnNode left, Right: AccessColumnNode right })
                continue;
            if (aliases.GetSides(left) == AsOfJoinSourceReferences.Side.Right)
                (left, right) = (right, left);
            if (
                aliases.GetSides(left) != AsOfJoinSourceReferences.Side.Left
                || aliases.GetSides(right) != AsOfJoinSourceReferences.Side.Right
                || !context.IsStableColumn(right)
            )
                continue;
            if (
                query.Where is { Expression: { } predicate }
                && OuterJoinAdvisoryAnalyzer.RejectsMissingRow(context, predicate, right.Alias)
            )
                return;

            ReportHint(
                "countRowsAfterLeftJoin",
                "COUNT(*) can include unmatched rows from the preserved side of this LEFT JOIN.",
                span,
                $"To count only matches, use Count({right.Alias}.{right.Name}) with the right-side match column."
            );
            return;
        }
    }

    private void CheckOutputLabels(Node node)
    {
        switch (node)
        {
            case StatementsArrayNode statements:
                foreach (var statement in statements.Statements)
                    CheckOutputLabels(statement.Node);
                break;
            case MultiStatementNode statements:
                foreach (var statement in statements.Nodes)
                    CheckOutputLabels(statement);
                break;
            case CteExpressionNode cte:
                CheckOutputLabels(cte.OuterExpression);
                break;
            case SingleSetNode single:
                CheckOutputLabels(single.Query);
                break;
            case SetOperatorNode set:
                CheckOutputLabels(set.Left);
                break;
            case QueryNode query:
                CheckOutputFields(query.Select.Fields);
                break;
        }
    }

    private void CheckOutputFields(FieldNode[] fields)
    {
        var firstByLabel = new Dictionary<string, FieldNode>(StringComparer.Ordinal);
        foreach (var field in fields)
        {
            if (firstByLabel.TryAdd(field.FieldName, field))
                continue;

            ReportHint(
                "duplicateOutputLabels",
                $"The result contains more than one column labeled '{field.FieldName}'. A consumer that reads columns by name can select the wrong column.",
                GetProjectionLocation(field),
                "Give the columns distinct explicit aliases in the final SELECT list.",
                new AdvisoryRelatedSpan(
                    GetProjectionLocation(firstByLabel[field.FieldName]),
                    "Previous output column with this label."
                )
            );
        }
    }

    private TextSpan GetProjectionLocation(FieldNode field)
    {
        if (_projectionLocations is null)
        {
            _projectionLocations = new Dictionary<TextSpan, TextSpan>();
            CollectProjectionLocations(context.AuthoredQuery, _projectionLocations);
        }

        return _projectionLocations.GetValueOrDefault(field.Span, field.FullSpan);
    }

    private static void CollectProjectionLocations(Node node, Dictionary<TextSpan, TextSpan> locations)
    {
        if (node is SelectNode select)
            foreach (var field in select.Fields)
                if (field.HasExplicitFieldName && field.HasSpan)
                    locations.TryAdd(field.Span, field.FullSpan);

        foreach (var child in ParserNodeTraversalRegistry.EnumerateChildren(node))
            CollectProjectionLocations(child, locations);
    }

    private void CheckIntegerDivision(FSlashNode division)
    {
        if (
            division.ReturnType is not { } type
            || !AdvisoryNumericFacts.IntegralDomain(type).HasValue
            || !AdvisoryNumericFacts.TryNumber(context.Constants.Resolve(division.Left), out var left)
            || !AdvisoryNumericFacts.TryNumber(context.Constants.Resolve(division.Right), out var right)
            || right == 0
            || left % right == 0
        )
            return;

        ReportHint(
            "truncatingIntegerDivision",
            "This integer division discards a nonzero remainder.",
            division.Span,
            "Convert an operand to decimal before dividing if the fraction is needed."
        );
    }

    private void CheckDateOnlyEnd(Node timestamp, Node bound)
    {
        if (
            timestamp.ReturnType is not { } type
            || (Nullable.GetUnderlyingType(type) ?? type) != typeof(DateTime)
            || bound is not AccessMethodNode { Name: "ToDateTime", ArgsCount: 1 } conversion
            || conversion.Arguments.Args[0] is not { HasSpan: true } argument
            || conversion.Span != argument.Span
            || !context.Literals.TryResolve(argument, out var origin)
            || !DateTime.TryParseExact(
                origin.Value,
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var day
            )
            || day == DateTime.MaxValue.Date
        )
            return;

        ReportHint(
            "dateOnlyTimestampEnd",
            "The inclusive date-only end converts to midnight, so later timestamps on that date do not pass.",
            origin.Span,
            "To include the entire date, use an exclusive upper bound at the start of the next day."
        );
    }

    private void ReportHint(
        string rule,
        string message,
        TextSpan span,
        string repair,
        AdvisoryRelatedSpan? related = null
    ) =>
        context.Report(
            DiagnosticCode.MQ5101_QueryIntentHint,
            message,
            span,
            new AdvisoryGuidance(repair, rule, Related: related)
        );
}
