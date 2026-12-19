using System.Collections.Generic;
using System.Linq;
using Musoq.Evaluator.IR.Bindings;
using Musoq.Evaluator.IR.Expressions;
using Musoq.Evaluator.IR.Physical;
using Musoq.Evaluator.IR.Physical.Nodes;
using Musoq.Runtime.Ordering;
using Musoq.Schema;

namespace Musoq.Evaluator.IR.Optimization.Physical;

/// <summary>
/// A stable ordering across the whole stream. Partition-local orders are never promoted to
/// this property. A prefix is sufficient because sorting it again preserves encounter ties.
/// </summary>
internal sealed record GlobalOrdering(string Origin, IReadOnlyList<GlobalOrdering.Key> Keys)
{
    internal sealed record Key(string Alias, string Name, bool Descending, NullOrdering Nulls)
    {
        public bool Matches(ColumnRef column) =>
            column.Stability == ColumnStability.Stable
            && !column.IsNullSafePath
            && string.Equals(Alias, column.Alias, StringComparison.OrdinalIgnoreCase)
            && string.Equals(Name, column.ColumnName, StringComparison.OrdinalIgnoreCase);
    }

    public static GlobalOrdering? FromSource(PhysicalSchemaScanNode scan, SourcePlanResult result)
    {
        var accepted = result.AcceptedOrderBy.Count > 0;
        var order = accepted ? result.AcceptedOrderBy : result.GuaranteedOrder;
        if (order.Count == 0)
            return null;
        var keys = new List<Key>(order.Count);
        foreach (var field in order)
        {
            if (
                field?.Column is not { ReadModifiers.Count: 0 } column
                || string.IsNullOrEmpty(column.Name)
                || field.Direction is not (OrderDirection.Ascending or OrderDirection.Descending)
            )
                break;
            var descending = field.Direction == OrderDirection.Descending;
            keys.Add(new Key(scan.Alias, column.Name, descending, Normalize(NullOrdering.Default, descending)));
        }
        return keys.Count == 0 ? null : new(accepted ? "accepted source order" : "guaranteed source order", keys);
    }

    public static GlobalOrdering? FromSort(OrderField[] fields)
    {
        var keys = new List<Key>();
        foreach (var field in fields)
        {
            if (field.Expression is not ColumnRef { Stability: ColumnStability.Stable, IsNullSafePath: false } column)
                break;
            keys.Add(
                new Key(
                    column.Alias,
                    column.ColumnName,
                    field.Descending,
                    Normalize(field.NullOrdering, field.Descending)
                )
            );
        }
        return keys.Count == 0 ? null : new("upstream sort", keys);
    }

    public bool Satisfies(OrderField[] fields)
    {
        if (fields.Length == 0 || fields.Length > Keys.Count)
            return false;
        for (var i = 0; i < fields.Length; i++)
        {
            var field = fields[i];
            var key = Keys[i];
            if (
                field.Expression is not ColumnRef column
                || !key.Matches(column)
                || field.Descending != key.Descending
                || Normalize(field.NullOrdering, field.Descending) != key.Nulls
            )
                return false;
        }
        return true;
    }

    // Only the directly projected prefix survives storage. A hidden key cannot be
    // reconstructed by matching the text of an unrelated column on the next scan.
    public GlobalOrdering? Store(PhysicalNode producer, bool intermediate = false)
    {
        while (
            producer
                is PhysicalSortNode
                    or PhysicalTopNNode
                    or PhysicalTopOffsetNode
                    or PhysicalTakeNode
                    or PhysicalSkipNode
                    or PhysicalMaterializeNode
                    or PhysicalMultiStatementNode { Statements.Length: 1 }
        )
            producer = producer.Children[0];
        if (producer is not PhysicalProjectNode { IsDistinct: false } project)
            return null;

        var stored = new List<Key>();
        foreach (var key in Keys)
        {
            var field = project.Fields.FirstOrDefault(field =>
                field.Expression is ColumnRef column && key.Matches(column)
            );
            if (
                field == null
                || project.Fields.Count(candidate =>
                    string.Equals(candidate.OutputName, field.OutputName, StringComparison.OrdinalIgnoreCase)
                ) != 1
            )
                break;
            if (
                intermediate
                && !string.Equals(field.OutputName, $"{key.Alias}.{key.Name}", StringComparison.OrdinalIgnoreCase)
            )
                break;
            stored.Add(intermediate ? key : key with { Name = field.OutputName });
        }
        return stored.Count == 0 ? null : new(Origin, stored);
    }

    public GlobalOrdering Bind(string alias) =>
        new($"stored {Origin}", Keys.Select(key => key with { Alias = alias }).ToArray());

    private static NullOrdering Normalize(NullOrdering nulls, bool descending) =>
        nulls != NullOrdering.Default ? nulls
        : descending ? NullOrdering.Last
        : NullOrdering.First;
}
