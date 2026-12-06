using Musoq.Evaluator.Visitors.Helpers.Subqueries;
using Musoq.Parser;
using Musoq.Parser.Nodes;

namespace Musoq.Evaluator.Visitors;

internal sealed class AggregateIdentifierNode(string identifier, string displayName)
    : WordNode(identifier, TextSpan.Empty)
{
    public string DisplayName { get; } = displayName;

    internal AccessMethodNode? RefreshWithSubquery { get; private init; }

    internal AggregateAdvisoryEvidence? AdvisoryEvidence { get; private init; }

    internal static AggregateIdentifierNode ForResult(
        string identifier,
        string displayName,
        AccessMethodNode refresh,
        AggregateAdvisoryEvidence? advisoryEvidence
    ) =>
        new(identifier, displayName)
        {
            RefreshWithSubquery = ParserNodeChildTraversal.Contains<SubqueryApplyNode>(refresh) ? refresh : null,
            AdvisoryEvidence = advisoryEvidence,
        };
}

internal sealed record AggregateAdvisoryEvidence(bool CountsRows, AccessColumnNode? Measure, TextSpan Span);
