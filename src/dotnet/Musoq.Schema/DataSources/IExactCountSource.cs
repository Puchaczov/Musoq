using System.Threading;

namespace Musoq.Schema.DataSources;

/// <summary>Optional replacement for one complete enumeration of a row source.</summary>
public interface IExactCountSource
{
    /// <summary>
    /// Return the exact nonnegative number of rows after all accepted operations, including duplicates.
    /// Decline only before consuming any input or publishing any effects. When accepted, preserve warnings,
    /// progress, cancellation and failures, dispose all resources, and do not expect Chunks to be enumerated.
    /// A cardinality estimate is never sufficient. Advertise SourceExecutionPermissions.ExactCount to opt in.
    /// </summary>
    bool TryGetExactCount(CancellationToken token, out long count);
}
