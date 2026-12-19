namespace Musoq.Evaluator.IR.CodeGeneration;

public readonly record struct QueryMethodRenderMetadata(
    FinalResultSinkKind FinalResultSinkKind,
    QueryResultRowPathKind RowPathKind,
    bool BuffersFinalRows,
    FinalProjectionSinkRejectionKind FinalSinkRejectionKind = FinalProjectionSinkRejectionKind.None,
    string? FinalSinkRejectionReason = null
)
{
    public static QueryMethodRenderMetadata Unknown { get; } =
        new(FinalResultSinkKind.Metadata, QueryResultRowPathKind.Unknown, false);
}
