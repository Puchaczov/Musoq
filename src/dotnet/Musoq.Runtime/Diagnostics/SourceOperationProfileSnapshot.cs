using Musoq.Schema.Diagnostics;

namespace Musoq.Runtime.Diagnostics;

public sealed record SourceOperationProfileSnapshot(
    string Name,
    SourceDiagnosticOperation Operation,
    long Count,
    TimeSpan ElapsedTime
);
