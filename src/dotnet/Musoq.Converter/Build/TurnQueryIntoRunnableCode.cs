using System.Threading;
using Musoq.Converter.Exceptions;

namespace Musoq.Converter.Build;

public partial class TurnQueryIntoRunnableCode(BuildChain? successor) : BuildChain(successor)
{
    public override void Build(BuildItems items)
    {
        ArgumentNullException.ThrowIfNull(items);
        items.CancellationToken.ThrowIfCancellationRequested();
        var phase = EvaluatorPerformanceTelemetry.BeginPhase("emission");
        try
        {
            var artifacts = Finalize(
                items.RenderingArtifacts,
                items.EmitPdb,
                items.FinalizationPurpose,
                items.CancellationToken
            );
            items.CompilationArtifacts = artifacts;
            items.CancellationToken.ThrowIfCancellationRequested();

            if (!artifacts.FinalizationResult.Success)
                throw CompilationException.FromFinalization(
                    artifacts.FinalizationResult,
                    items.CancellationToken,
                    includeSourceSnippets: true
                );
            TargetDiagnosticReporter.Report(
                TargetDiagnosticReporter.CollectFinalizationWarnings(artifacts.FinalizationResult),
                items.DiagnosticContext
            );
        }
        finally
        {
            phase.Dispose();
        }

        items.CancellationToken.ThrowIfCancellationRequested();
        Successor?.Build(items);
    }

    private static CompilationBuildArtifacts Finalize(
        RenderingBuildArtifacts rendering,
        bool emitPdb,
        TargetFinalizationPurpose purpose,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var context =
            cancellationToken == CancellationToken.None
                ? new TargetFinalizationOptionsContext(emitPdb)
                : new TargetFinalizationOptionsContext(emitPdb, CancellationToken: cancellationToken);
        var options = ExecutionTargetCatalog.CreateFinalizationOptions(
            rendering.Artifact.TargetId,
            purpose == TargetFinalizationPurpose.Execution
                ? context
                : new TargetFinalizationOptionsContext(emitPdb, purpose, cancellationToken)
        );
        cancellationToken.ThrowIfCancellationRequested();
        return CompilationBuildArtifacts.From(ExecutionTargetCatalog.FinalizeArtifact(rendering.Artifact, options));
    }
}
