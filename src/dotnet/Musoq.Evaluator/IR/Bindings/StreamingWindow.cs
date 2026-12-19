namespace Musoq.Evaluator.IR.Bindings;

internal enum StreamingWindowKind
{
    RowNumber,
    Lag,
    FirstValue,
    Count,
    Sum,
}

/// <summary>A null lookback includes every preceding row in the partition.</summary>
internal sealed record StreamingWindow(StreamingWindowKind Kind, int? Lookback);
