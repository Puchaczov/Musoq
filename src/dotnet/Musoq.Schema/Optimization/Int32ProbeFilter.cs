using System.Collections.Generic;
using System.Threading;

namespace Musoq.Schema.Optimization;

/// <summary>Optional late handoff on an execution-local row source, after a complete inner hash build.</summary>
public interface IInt32ProbeFilterSource
{
    /// <summary>
    /// Accept only before advancing the probe and only when skipping misses preserves
    /// order, multiplicity, diagnostics and all observable work. Never retain across runs.
    /// </summary>
    bool TryAccept(Int32ProbeFilter filter);
}

/// <summary>Read-only SQL equality membership valid only during the probe enumeration.</summary>
public sealed class Int32ProbeFilter
{
    private const int MaxKeys = 4096;
    private Func<int, bool>? _contains;

    private Int32ProbeFilter(string columnName, Func<int, bool> contains)
    {
        ColumnName = columnName;
        _contains = contains;
    }

    /// <summary>Exact provider column name bound by the planner.</summary>
    public string ColumnName { get; }

    /// <summary>Only false permits omission. An expired filter allows every row through.</summary>
    public bool MayContain(int? key)
    {
        var contains = Volatile.Read(ref _contains);
        return contains == null || (key.HasValue && contains(key.Value));
    }

    /// <summary>For generated code. Offer the completed integer index for one probe loop.</summary>
    public static IDisposable? Offer<T>(
        object source,
        string columnName,
        IReadOnlyDictionary<int, T> index,
        CancellationToken token
    ) =>
        source is IInt32ProbeFilterSource target && index.Count <= MaxKeys
            ? new Int32ProbeFilter(columnName, index.ContainsKey).Activate(target, token)
            : null;

    /// <summary>For generated code. Nulls cannot match under SQL equality.</summary>
    public static IDisposable? Offer<T>(
        object source,
        string columnName,
        IReadOnlyDictionary<int?, T> index,
        CancellationToken token
    ) =>
        source is IInt32ProbeFilterSource target && index.Count <= MaxKeys
            ? new Int32ProbeFilter(columnName, key => index.ContainsKey(key)).Activate(target, token)
            : null;

    private IDisposable? Activate(IInt32ProbeFilterSource target, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var lease = new Lease(this);
        bool accepted = false;
        try
        {
            accepted = target.TryAccept(this);
            return accepted ? lease : null;
        }
        finally
        {
            if (!accepted)
                lease.Dispose();
        }
    }

    private sealed class Lease(Int32ProbeFilter filter) : IDisposable
    {
        public void Dispose() => Volatile.Write(ref filter._contains, null);
    }
}
