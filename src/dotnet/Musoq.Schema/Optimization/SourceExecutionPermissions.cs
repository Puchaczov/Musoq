namespace Musoq.Schema.Optimization;

/// <summary>Explicit scheduling permissions declared by a datasource.</summary>
[Flags]
public enum SourceExecutionPermissions
{
    /// <summary>Requires serial source access and row processing.</summary>
    None = 0,

    /// <summary>Allows independent source access calls to overlap.</summary>
    ConcurrentAccess = 1,

    /// <summary>Allows already supplied rows to be read and processed concurrently.</summary>
    ConcurrentRowProcessing = 2,

    /// <summary>Allows the provider to supply ordered partitions to an execution-local typed consumer.</summary>
    OrderedPartitions = 4,

    /// <summary>Allows a single global row count to be offered to an IExactCountSource.</summary>
    ExactCount = 8,
}
