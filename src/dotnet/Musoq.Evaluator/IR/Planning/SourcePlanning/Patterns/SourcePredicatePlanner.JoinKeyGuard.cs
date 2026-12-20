using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Musoq.Evaluator.IR.Analysis;
using Musoq.Evaluator.IR.Expressions;
using Musoq.Evaluator.IR.Logical;
using Musoq.Evaluator.IR.Logical.Nodes;
using Musoq.Evaluator.IR.SourcePlanning;
using Musoq.Schema;

namespace Musoq.Evaluator.IR.Planning;

internal static partial class SourcePredicatePlanner
{
    // A rewritten join can be a producer followed by a filter on its projected rows.
    // Follow the binding only for a single consumer and stable, direct column copies.
    private static void AddIntermediateGuard(MultiStatementNode statements, Dictionary<string, SourceFilter> sources)
    {
        if (
            statements.Statements
                is not [ProjectNode { IsDistinct: false, Input: JoinNode join } producer, ProjectNode consumer, ..]
            || producer.Fields.Any(field => field.Expression is not ColumnRef { Stability: ColumnStability.Stable })
        )
            return;

        var input = consumer.Input is AggregateNode aggregate ? aggregate.Input : consumer.Input;
        if (
            input is not FilterNode { Input: CteRefNode { IntermediateProducerId: { } id } reference } filter
            || !statements.IntermediateProducers.Any(p => p.StatementIndex == 0 && p.Source.ProducerId == id)
            || CountUses(statements, id) != 1
        )
            return;

        AddJoinGuard(join, filter.Predicate, sources, producer, reference.Alias);
    }

    private static int CountUses(LogicalNode node, IntermediateProducerId id) =>
        node is CteRefNode reference
            ? reference.IntermediateProducerId == id
                ? 1
                : 0
            : node.Children.Sum(child => CountUses(child, id));

    // Matched SQL equality keys are non-null. The leading comparison therefore
    // short-circuits the regex on every rejected pair. A nullable non-key comparison
    // can instead yield UNKNOWN and still evaluate the regex.
    private static void AddJoinGuard(
        JoinNode join,
        IrExpression predicate,
        Dictionary<string, SourceFilter> sources,
        ProjectNode? producer = null,
        string? intermediateAlias = null
    )
    {
        if (
            join
                is not {
                    Kind: JoinKind.Inner,
                    Left: SchemaScanNode left,
                    Right: SchemaScanNode right,
                    OnPredicate: BinaryOp
                    {
                        UsesSqlNullSemantics: true,
                        Kind: BinaryOpKind.Equal,
                        Left: ColumnRef a,
                        Right: ColumnRef b
                    }
                }
            || a.Alias == b.Alias
            || a.ReturnType != typeof(string)
            || b.ReturnType != typeof(string)
            || !PredicateMovementPlanner.IsTransferSafe(join.OnPredicate)
            || FindLeadingKeyGuard(predicate) is not { Left: ColumnRef key } guard
        )
            return;

        if (producer != null && key.Alias == intermediateAlias)
        {
            var fields = producer.Fields.Where(field => field.OutputName == key.ColumnName).Take(2).ToArray();
            if (fields is not [{ Expression: ColumnRef bound }])
                return;
            key = bound;
            guard = guard with { Left = bound };
        }

        if (!Matches(key, a) && !Matches(key, b))
            return;
        var scan =
            key.Alias == left.Alias ? left
            : key.Alias == right.Alias ? right
            : null;
        if (scan?.SourceContextId is { } sourceId)
            sources[sourceId] = new SourceFilter(false, guard);

        static bool Matches(ColumnRef key, ColumnRef column) =>
            column.Alias == key.Alias && column.ColumnName == key.ColumnName;
    }

    private static BinaryOp? FindLeadingKeyGuard(IrExpression predicate)
    {
        if (
            predicate is not BinaryOp { Kind: BinaryOpKind.And }
            || !SourcePredicateGraphValidator.IsWithinBudget(predicate, CancellationToken.None)
        )
            return null;

        var first = predicate;
        while (first is BinaryOp { Kind: BinaryOpKind.And } and)
            first = and.Left;
        if (
            first
                is not BinaryOp
                {
                    Kind: BinaryOpKind.Equal or BinaryOpKind.NotEqual,
                    Left: ColumnRef key,
                    Right: Literal { Value: string }
                } guard
            || key.ReturnType != typeof(string)
            || !PredicateMovementPlanner.IsTransferSafe(guard)
            || !ExpressionStabilityAnalyzer.IsStable(predicate)
        )
            return null;

        foreach (var term in ExtractNonNeutralPredicates(predicate))
        {
            if (
                term is PatternMatch
                {
                    Kind: PatternKind.RLike,
                    Expression: ColumnRef,
                    Pattern: Literal { Value: string }
                }
            )
                return guard;
            if (!PredicateMovementPlanner.IsTransferSafe(term))
                break;
        }
        return null;
    }
}
