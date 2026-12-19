using System.Collections.Generic;

namespace Musoq.Runtime.Diagnostics;

public sealed record QueryProfileSnapshot(
    TimeSpan TotalElapsed,
    IReadOnlyList<SourceProfileSnapshot> Sources,
    IReadOnlyList<OperatorProfileSnapshot> Operators
)
{
    public bool IsComplete { get; init; } = true;

    public string? QueryId { get; init; }

    public static QueryProfileSnapshot Empty { get; } =
        new(TimeSpan.Zero, Array.Empty<SourceProfileSnapshot>(), Array.Empty<OperatorProfileSnapshot>());
}
