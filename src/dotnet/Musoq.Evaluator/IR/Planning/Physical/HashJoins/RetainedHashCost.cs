using Musoq.Schema.Optimization;

namespace Musoq.Evaluator.IR.Planning;

internal sealed record RetainedHashCost(long Rows, long Distinct, int SlotBytes, long Bytes, bool CountOnly)
{
    internal static RetainedHashCost? Estimate(long rows, SourceKeyStatistics stats, bool nullableKey, bool countOnly)
    {
        if (
            rows is <= 0 or > int.MaxValue
            || stats.NullRows < 0
            || stats.NullRows > rows
            || (!nullableKey && stats.NullRows != 0)
        )
            return null;
        long nonNull = rows - stats.NullRows;
        if (stats.DistinctKeys <= 0 || stats.DistinctKeys > nonNull)
            return null;
        long extra = nonNull - stats.DistinctKeys;
        if (
            stats.DuplicateKeys < 0
            || stats.DuplicateKeys > Math.Min(extra, stats.DistinctKeys)
            || (extra > 0 && stats.DuplicateKeys == 0)
        )
            return null;

        // Core reserves dictionary entries from the full scan capacity even when
        // null keys are skipped. Include bucket index, hash code, next link and key.
        var pointer = IntPtr.Size;
        long header = 8L + (nullableKey ? 8 : 4);
        long row = stats.InlineRowBytes;
        long slot = countOnly ? header + 4 : Align(header, pointer) + Align(row + pointer + 1, pointer);
        // Each repeated key owns one List and one live backing array. Charge
        // a conservative growth allowance above the number of additional rows.
        Int128 spill = countOnly
            ? 0
            : 56 * (Int128)stats.DuplicateKeys + 2 * ((Int128)extra + stats.DuplicateKeys) * row;
        var bytes = (Int128)rows * (4 + slot) + spill;
        if (bytes > long.MaxValue)
            return null;
        return new(rows, stats.DistinctKeys, countOnly ? sizeof(int) : stats.InlineRowBytes, (long)bytes, countOnly);
    }

    internal bool ClearlyCheaperThan(RetainedHashCost other) => (Int128)Bytes * 4 <= (Int128)other.Bytes * 3;

    private static long Align(long value, int alignment) => (value + alignment - 1) / alignment * alignment;
}
