using System.Collections.Generic;
using System.Linq;
using Musoq.Runtime.Tables;

namespace Musoq.Runtime;

public abstract class BaseOperations
{
    protected static void SortIntegerRecords<T>(
        List<T> records,
        IComparer<T> comparer,
        Func<T, int> key,
        bool descending
    )
    {
        Helpers.IntegerRecordOrdering.SortIfUnordered(records, comparer, key, descending);
    }

    public IOrderedEnumerable<Row> OrderBy<T>(IEnumerable<Row> table, Func<Row, T> selector)
    {
        return table.OrderBy(selector, OrdinalFallbackComparer<T>.Instance);
    }

    public IOrderedEnumerable<Row> OrderByDescending<T>(IEnumerable<Row> table, Func<Row, T> selector)
    {
        return table.OrderByDescending(selector, OrdinalFallbackComparer<T>.Instance);
    }

    public IOrderedEnumerable<Row> ThenBy<T>(IOrderedEnumerable<Row> table, Func<Row, T> selector)
    {
        return table.ThenBy(selector, OrdinalFallbackComparer<T>.Instance);
    }

    public IOrderedEnumerable<Row> ThenByDescending<T>(IOrderedEnumerable<Row> table, Func<Row, T> selector)
    {
        return table.ThenByDescending(selector, OrdinalFallbackComparer<T>.Instance);
    }

    /// <summary>
    ///     A comparer that uses ordinal comparison for strings and falls back to the default comparer for other types.
    ///     This ensures consistent, culture-independent sorting behavior across all environments.
    /// </summary>
    private sealed class OrdinalFallbackComparer<TKey> : IComparer<TKey>
    {
        public static readonly OrdinalFallbackComparer<TKey> Instance = new();

        public int Compare(TKey? x, TKey? y)
        {
            if (x is string sx && y is string sy)
                return string.Compare(sx, sy, StringComparison.Ordinal);

            return Comparer<TKey>.Default.Compare(x, y);
        }
    }
}
