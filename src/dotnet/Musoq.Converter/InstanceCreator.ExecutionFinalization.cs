using System.Collections.Immutable;
using Musoq.Converter.Build;
using Musoq.Converter.Exceptions;

namespace Musoq.Converter;

public static partial class InstanceCreator
{
    private static ImmutableArray<TargetDiagnostic> FinalizeExecutionArtifacts(BuildItems items)
    {
        ArgumentNullException.ThrowIfNull(items);

        var rendering = items.RenderingArtifacts;
        var options = ExecutionTargetCatalog.CreateFinalizationOptions(
            rendering.Artifact.TargetId,
            new TargetFinalizationOptionsContext(items.EmitPdb, CancellationToken: items.CancellationToken)
        );
        var finalization = ExecutionTargetCatalog.FinalizeArtifact(rendering.Artifact, options);
        items.CancellationToken.ThrowIfCancellationRequested();
        items.CompilationArtifacts = CompilationBuildArtifacts.From(finalization);

        if (finalization.Success)
            return TargetDiagnosticReporter.CollectFinalizationWarnings(finalization);

        throw CompilationException.FromFinalization(finalization, items.CancellationToken);
    }
}
