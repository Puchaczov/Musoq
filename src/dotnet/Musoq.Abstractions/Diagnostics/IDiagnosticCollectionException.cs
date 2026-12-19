using System.Collections.Generic;

namespace Musoq.Abstractions.Diagnostics;

/// <summary>
/// Identifies engine failures that carry multiple diagnostics. Preserve the original
/// exception across execution boundaries instead of collapsing it into a generic failure.
/// </summary>
internal interface IDiagnosticCollectionException
{
    IReadOnlyList<Diagnostic> Diagnostics { get; }
}
