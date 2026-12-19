using System.Collections.Generic;
using System.Linq;
using Musoq.Runtime.Tables;

namespace Musoq.Runtime.Helpers;

public static partial class EvaluationHelper
{
    public static List<Row> DistinctRows<TKey>(IEnumerable<Row> rows, Func<Row, TKey> key)
    {
        ArgumentNullException.ThrowIfNull(rows);
        ArgumentNullException.ThrowIfNull(key);
        return rows.DistinctBy(key).ToList();
    }

    public static List<Row> DistinctRows(IEnumerable<Row> rows) => DistinctRows(rows, static row => row);

    public static IReadOnlyList<Row> SelectTopOffsetRows(
        IEnumerable<Row> rows,
        int skipCount,
        int takeCount,
        IReadOnlyList<RowOrderKey> orderKeys
    )
    {
        ArgumentNullException.ThrowIfNull(rows);
        ArgumentNullException.ThrowIfNull(orderKeys);
        if (takeCount <= 0)
            return Array.Empty<Row>();

        if (orderKeys.Count == 0)
            return CopySlicedRows(rows, skipCount, takeCount);

        var limit = CalculateTopOffsetLimit(skipCount, takeCount);
        if (limit <= 0)
            return Array.Empty<Row>();

        var queue = CollectTopOffsetCandidates(rows, limit, orderKeys);
        return CopySelectedTopOffsetRows(queue, skipCount, takeCount);
    }

    public static void AppendTopOffsetRowsDirect(
        IEnumerable<Row> rows,
        List<Row> target,
        int skipCount,
        int takeCount,
        IReadOnlyList<RowOrderKey> orderKeys
    )
    {
        ArgumentNullException.ThrowIfNull(rows);
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(orderKeys);
        if (takeCount <= 0)
            return;

        if (orderKeys.Count == 0)
        {
            AppendSlicedRowsDirect(rows, target, skipCount, takeCount);
            return;
        }

        var limit = CalculateTopOffsetLimit(skipCount, takeCount);
        if (limit <= 0)
            return;

        var queue = CollectTopOffsetCandidates(rows, limit, orderKeys);
        AppendSelectedTopOffsetRowsDirect(queue, target, skipCount, takeCount);
    }

    public static List<T> SelectTopRecords<T>(List<T> rows, int takeCount, IComparer<T> comparer)
    {
        ArgumentNullException.ThrowIfNull(rows);
        ArgumentNullException.ThrowIfNull(comparer);
        if (takeCount <= 0)
            return [];

        if (takeCount >= rows.Count)
        {
            rows.Sort(comparer);
            return rows;
        }

        var queue = CollectTopOffsetCandidates(rows, takeCount, comparer);
        return CopySelectedTopOffsetRecords(queue, 0, takeCount);
    }

    public static List<T> SelectTopOffsetRecords<T>(List<T> rows, int skipCount, int takeCount, IComparer<T> comparer)
    {
        ArgumentNullException.ThrowIfNull(rows);
        ArgumentNullException.ThrowIfNull(comparer);
        if (takeCount <= 0)
            return [];

        var limit = CalculateTopOffsetLimit(skipCount, takeCount);
        if (limit <= 0)
            return [];

        if (limit >= rows.Count)
        {
            rows.Sort(comparer);
            return CopySelectedTopOffsetRecords(rows, skipCount, takeCount);
        }

        var queue = CollectTopOffsetCandidates(rows, limit, comparer);
        return CopySelectedTopOffsetRecords(queue, skipCount, takeCount);
    }
}
