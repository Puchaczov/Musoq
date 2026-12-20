using System.Collections.Generic;
using Musoq.Evaluator.IR.Bindings;
using Musoq.Evaluator.IR.Expressions;
using Musoq.Evaluator.IR.Physical;
using Musoq.Evaluator.IR.Physical.Nodes;
using Musoq.Runtime.Ordering;
using Musoq.Schema;

namespace Musoq.Evaluator.IR.Planning.Subqueries;

internal sealed record OrderedLookupPlan(
    PhysicalNode Candidates,
    string ReuseKey,
    BinaryOpKind Comparison,
    int RangeBinding,
    int? PartitionBinding,
    Type? PartitionType,
    bool NullablePartition,
    bool? TieDescending,
    NullOrdering TieNulls
);

/// <summary>Recognizes a single nearest row with an optional equality partition and tie key.</summary>
internal static class OrderedLookupPlanner
{
    private sealed record Key(ColumnRef Column, int Binding, BinaryOpKind Comparison);

    public static OrderedLookupPlan? TryPlan(SubqueryExpression query, PlanningResult result)
    {
        if (
            query.Kind != SubqueryResultKind.Scalar
            || query.Bindings.Length is not (1 or 2)
            || result.PhysicalArtifacts.OptimizedPhysicalPlan
                is not PhysicalMultiStatementNode { Statements: [var statement] }
        )
            return null;
        var (input, keys) = statement switch
        {
            PhysicalTopNNode { N.Constant: 1 } top => (top.Input, top.Keys),
            PhysicalTakeNode { Count.Constant: 1, Input: PhysicalSortNode sort } => (sort.Input, sort.Keys),
            _ => (null, null),
        };
        if (
            input
                is not PhysicalProjectNode
                {
                    IsDistinct: false,
                    Fields: [{ Expression: ColumnRef value }],
                    Input: PhysicalFilterNode filter
                }
            || filter.Input is not PhysicalSchemaScanNode scan
            || ReusableSubquerySource.GetReuseKey(result, scan) is not { } permission
            || !IsStable(value, scan)
            || keys is not { Length: 1 or 2 }
            || keys[0].Expression is not ColumnRef order
            || !IsStable(order, scan)
        )
            return null;

        var (range, partition) = MatchKeys(filter.Predicate, query, scan);
        if (
            range == null
            || !string.Equals(range.Column.ColumnName, order.ColumnName, StringComparison.OrdinalIgnoreCase)
            || (range.Comparison is BinaryOpKind.GreaterOrEqual or BinaryOpKind.GreaterThan) != keys[0].Descending
            || range.Comparison == BinaryOpKind.Equal
            || query.Bindings.Length != (partition == null ? 1 : 2)
        )
            return null;

        var fields = new List<ProjectedField> { new("LookupValue", value, 0), new("LookupKey", range.Column, 1) };
        if (partition != null)
            fields.Add(new("LookupPartition", partition.Column, fields.Count));
        var tie = keys.Length == 2 ? keys[1] : null;
        if (tie != null)
        {
            if (
                tie.Expression is not ColumnRef column
                || !IsStable(column, scan)
                || !ReusableSubquerySource.IsExactNumber(
                    Nullable.GetUnderlyingType(column.ReturnType) ?? column.ReturnType
                )
            )
                return null;
            fields.Add(new("LookupTie", column, fields.Count));
        }

        // Removing the binding predicate and limit is valid only for this candidate scan.
        // The ASOF probe enforces both and resolves ties by original input position.
        var candidates = new PhysicalMultiStatementNode([new PhysicalProjectNode(fields.ToArray(), scan)]);
        var partitionType = partition?.Column.ReturnType;
        var underlying = partitionType == null ? null : Nullable.GetUnderlyingType(partitionType);
        return new OrderedLookupPlan(
            candidates,
            permission,
            range.Comparison,
            range.Binding,
            partition?.Binding,
            underlying ?? partitionType,
            underlying != null,
            tie?.Descending,
            tie?.NullOrdering ?? NullOrdering.Default
        );
    }

    private static (Key? Range, Key? Partition) MatchKeys(
        IrExpression predicate,
        SubqueryExpression query,
        PhysicalSchemaScanNode scan
    )
    {
        if (predicate is not BinaryOp { Kind: BinaryOpKind.And } andPredicate)
            return (MatchKey(predicate, query, scan), null);
        var left = MatchKey(andPredicate.Left, query, scan);
        var right = MatchKey(andPredicate.Right, query, scan);
        if (left == null || right == null || left.Binding == right.Binding)
            return default;
        if (left.Comparison == BinaryOpKind.Equal)
            return (right, left);
        if (right.Comparison == BinaryOpKind.Equal)
            return (left, right);
        return default;
    }

    private static Key? MatchKey(IrExpression expression, SubqueryExpression query, PhysicalSchemaScanNode scan)
    {
        if (expression is not BinaryOp binary)
            return null;
        // ASOF compares the probe (outer) to the indexed key (inner).
        var key = binary switch
        {
            { Left: SubqueryParameterRef outer, Right: ColumnRef inner } => new Key(inner, outer.Index, binary.Kind),
            { Left: ColumnRef inner, Right: SubqueryParameterRef outer } => new Key(
                inner,
                outer.Index,
                Reverse(binary.Kind)
            ),
            _ => null,
        };
        if (
            key == null
            || key.Comparison
                is not (
                    BinaryOpKind.LessThan
                    or BinaryOpKind.LessOrEqual
                    or BinaryOpKind.GreaterThan
                    or BinaryOpKind.GreaterOrEqual
                    or BinaryOpKind.Equal
                )
            || !IsStable(key.Column, scan)
            || (uint)key.Binding >= (uint)query.Bindings.Length
            || query.Bindings[key.Binding]
                is not ColumnRef { Stability: ColumnStability.Stable, IsNullSafePath: false } binding
            || binding.ReturnType != key.Column.ReturnType
            || !ReusableSubquerySource.IsExactNumber(
                Nullable.GetUnderlyingType(binding.ReturnType) ?? binding.ReturnType
            )
        )
            return null;
        return key;
    }

    private static BinaryOpKind Reverse(BinaryOpKind kind) =>
        kind switch
        {
            BinaryOpKind.LessThan => BinaryOpKind.GreaterThan,
            BinaryOpKind.LessOrEqual => BinaryOpKind.GreaterOrEqual,
            BinaryOpKind.GreaterThan => BinaryOpKind.LessThan,
            BinaryOpKind.GreaterOrEqual => BinaryOpKind.LessOrEqual,
            _ => kind,
        };

    private static bool IsStable(ColumnRef column, PhysicalSchemaScanNode scan) =>
        column.Stability == ColumnStability.Stable
        && !column.IsNullSafePath
        && string.Equals(column.Alias, scan.Alias, StringComparison.OrdinalIgnoreCase);
}
