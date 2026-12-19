namespace Musoq.Targets.CSharpClr;

public sealed partial class CSharpRenderer
{
    private static QueryMethodRenderMetadata CreateDescriptionMetadata()
    {
        return new QueryMethodRenderMetadata(FinalResultSinkKind.Metadata, QueryResultRowPathKind.Unknown, false);
    }

    private static QueryMethodRenderMetadata CreateRejectedSinkMetadata(
        FinalProjectionSinkPlan? rejectedSinkPlan = null
    )
    {
        return new QueryMethodRenderMetadata(
            FinalResultSinkKind.RowEnumerable,
            QueryResultRowPathKind.Unknown,
            false,
            rejectedSinkPlan?.RejectionKind ?? FinalProjectionSinkRejectionKind.None,
            rejectedSinkPlan?.RejectionReason
        );
    }
}
