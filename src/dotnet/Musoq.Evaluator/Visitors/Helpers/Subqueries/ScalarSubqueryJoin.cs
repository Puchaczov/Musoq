using Musoq.Parser.Nodes;
using Musoq.Parser.Nodes.From;

namespace Musoq.Evaluator.Visitors.Helpers.Subqueries;

internal sealed record ScalarSubqueryJoin(
    InMemoryTableFromNode CteRef,
    Node JoinExpression,
    Node Replacement,
    JoinType JoinType,
    string? ScalarSubqueryId
)
{
    internal Parser.JoinFromNode AppendTo(FromNode source) =>
        new(source, CteRef, JoinExpression, JoinType) { ScalarSubqueryId = ScalarSubqueryId };
}
