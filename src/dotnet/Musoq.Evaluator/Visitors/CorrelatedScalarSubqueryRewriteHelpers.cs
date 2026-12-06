using System.Collections.Generic;
using System.Linq;
using Musoq.Evaluator.Visitors.Helpers.Subqueries;
using Musoq.Parser.Nodes;
using Musoq.Parser.Tokens;

namespace Musoq.Evaluator.Visitors;

public partial class SubqueryToCteRewriteVisitor
{
    private static bool CanPartitionScalarByInnerKeys(Node[] predicates, IReadOnlySet<string> localAliases)
    {
        // Grouping by raw inner fields is valid only when each binding selects a single key tuple.
        return predicates.Length > 0
            && predicates.All(predicate =>
                predicate is EqualityNode equality
                && (IsKey(equality.Left, equality.Right) || IsKey(equality.Right, equality.Left))
            );

        bool IsKey(Node inner, Node outer) =>
            SubqueryCorrelationFactBuilder.TryGetDirectColumn(inner, out var column)
            && localAliases.Contains(column.Alias)
            && !SubqueryCorrelationUtilities.ReferencesAnyAlias(outer, localAliases);
    }

    internal static bool RequiresResultMaterialization(QueryNode query)
    {
        return query.GroupBy != null
            || query.OrderBy != null
            || query.Skip != null
            || query.Take != null
            || query.Window != null
            || query.Qualify != null
            || query.Select.IsDistinct;
    }

    internal static bool RequiresPerBindingScalarPaging(QueryNode query)
    {
        if (query.Skip is { Expression: not IntegerNode } || query.Take is { Expression: not IntegerNode })
            return true;

        // Partitioned RowNumber requires an authored order. A zero skip needs no window.
        return query.OrderBy is null && (query.Take is not null || query.Skip is { Value: > 0 });
    }

    private static bool RequiresUnsupportedCombinedScalarShape(QueryNode query)
    {
        var hasSlicing = query.Skip != null || query.Take != null;
        var hasPreSliceShaping =
            query.GroupBy != null || query.Window != null || query.Qualify != null || query.Select.IsDistinct;
        return hasSlicing && hasPreSliceShaping;
    }

    private static AccessMethodNode CreateDeferredCorrelatedScalarAggregate(Node expression)
    {
        return new AccessMethodNode(
            new FunctionToken(CorrelatedScalarSubqueryAggregateName, default),
            new ArgsListNode([expression]),
            null,
            false
        )
        {
            IsScalarSubqueryValueWrapper = true,
            IsCompilerGenerated = true,
        };
    }

    private static AccessMethodNode CreateCorrelatedScalarResultAccessor(Node expression, string libraryAlias)
    {
        return new AccessMethodNode(
            new FunctionToken(CorrelatedScalarSubqueryResultName, default),
            new ArgsListNode([expression]),
            null,
            false,
            alias: libraryAlias
        )
        {
            IsCompilerGenerated = true,
        };
    }
}
