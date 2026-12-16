namespace Musoq.Evaluator.IR.Execution;

internal sealed partial class PhysicalLoweringImplementation
{
    private JoinSource PruneFusedHashPayload(
        JoinSource build,
        ExecutionBlock matchedBody,
        ExecutionExpression? payloadKey
    )
    {
        if (build.FusedHashPayload is not { } payload)
            return build;

        if (!CanApplyHashBuildRowWidthPruning())
            return build;

        if (
            !new SingleUseHashBuildFusionPlanner().TryPruneFusedHashPayload(
                payload,
                build.Shapes,
                matchedBody,
                build.Variable.Name,
                out var pruning,
                payloadKey
            )
        )
        {
            return build;
        }

        return build with
        {
            FusedHashPayload = pruning.Payload,
            Shapes = pruning.Shapes,
        };
    }

    private static JoinSources ReplaceBuildSource(JoinSources sources, JoinSource oldBuild, JoinSource newBuild)
    {
        return string.Equals(sources.Left.Variable.Name, oldBuild.Variable.Name, StringComparison.Ordinal)
            ? sources with
            {
                Left = newBuild,
            }
            : sources with
            {
                Right = newBuild,
            };
    }
}
