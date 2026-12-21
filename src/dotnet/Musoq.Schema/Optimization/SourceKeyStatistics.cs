using System.Runtime.CompilerServices;

namespace Musoq.Schema.Optimization;

/// <summary>
/// Optional planning statistics for an independently owned, reorderable typed source.
/// Counts describe rows after accepted source operations, before residual processing.
/// Referenced data must already be kept alive independently of a join index.
/// </summary>
public sealed class SourceKeyStatistics
{
    private SourceKeyStatistics(
        Type rowType,
        int rowBytes,
        string columnName,
        long distinctKeys,
        long nullRows,
        long duplicateKeys
    )
    {
        RowType = rowType;
        InlineRowBytes = rowBytes;
        ColumnName = columnName;
        DistinctKeys = distinctKeys;
        NullRows = nullRows;
        DuplicateKeys = duplicateKeys;
    }

    /// <summary>Concrete row type returned by the scan.</summary>
    public Type RowType { get; }

    /// <summary>Bytes in a row slot. A class contributes one managed reference.</summary>
    public int InlineRowBytes { get; }
    public string ColumnName { get; }

    /// <summary>Number of distinct non-null keys.</summary>
    public long DistinctKeys { get; }
    public long NullRows { get; }

    /// <summary>Number of distinct non-null keys occurring more than once.</summary>
    public long DuplicateKeys { get; }

    /// <summary>Declare the native row type without estimating the size of its referenced objects.</summary>
    public static SourceKeyStatistics ForRows<TRow>(
        string columnName,
        long distinctKeys,
        long nullRows = 0,
        long duplicateKeys = 0
    )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(columnName);
        return new(typeof(TRow), Unsafe.SizeOf<TRow>(), columnName, distinctKeys, nullRows, duplicateKeys);
    }
}
