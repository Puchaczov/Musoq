using System.Collections.Generic;
using Musoq.Evaluator.IR.Expressions;

namespace Musoq.Evaluator.IR.Planning;

// Bounds describe comparisons from the left input's perspective. No ordering
// between a row's two endpoint values is implied by the SQL.
internal sealed record PairedRangeKeys(NormalizedSortMergeKey Upper, NormalizedSortMergeKey Lower);

internal static partial class PhysicalStrategyRules
{
    internal static PairedRangeKeys? FindPairedRangeKeys(
        IrExpression predicate,
        HashSet<string> leftAliases,
        HashSet<string> rightAliases
    )
    {
        NormalizedSortMergeKey? upper = null;
        NormalizedSortMergeKey? lower = null;
        Visit(predicate);
        return upper.HasValue && lower.HasValue ? new(upper.Value, lower.Value) : null;

        void Visit(IrExpression term)
        {
            if (term is not BinaryOp binary)
                return;
            if (binary.Kind == BinaryOpKind.And)
            {
                Visit(binary.Left);
                if (!upper.HasValue || !lower.HasValue)
                    Visit(binary.Right);
                return;
            }
            if (!TryNormalizeSortMergeRange(binary, leftAliases, rightAliases, out var key))
                return;
            if (key.ComparisonKind is BinaryOpKind.LessThan or BinaryOpKind.LessOrEqual)
                upper ??= key;
            else
                lower ??= key;
        }
    }
}
