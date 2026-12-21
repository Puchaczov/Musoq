using System.Linq;
using System.Text;
using System.Threading;
using Musoq.Evaluator.IR.Planning;

namespace Musoq.Converter.Build;

internal static class TargetArtifactSemanticFactsFactory
{
    public static TargetArtifactSemanticFacts From(BuildItems items)
    {
        return From(items, CancellationToken.None);
    }

    public static TargetArtifactSemanticFacts From(BuildItems items, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(items);
        cancellationToken.ThrowIfCancellationRequested();

        var sourcePlanning = items.PlanningResult?.Facts.SourcePlanning;
        var facts = new TargetArtifactSemanticFacts(
            items.QueryResultMode,
            items.OutputType,
            items.ScriptParameterDefinitions,
            items.ScriptVariableDefinitions,
            items.UsedColumns,
            items.PipelineInferredColumns,
            items.SourcePlanRequestsPerSchema.ToDictionary(
                entry => entry.Key,
                entry =>
                    sourcePlanning?.SourcePlanRequestsBySourceId.TryGetValue(entry.Key.Id, out var planned) == true
                    && planned.RequestedComputedProjections.Count > 0
                        ? entry.Value with
                        {
                            RequestedComputedProjections = planned.RequestedComputedProjections,
                        }
                        : entry.Value
            ),
            cancellationToken,
            sourcePlanning?.SourceDescriptorsBySourceId.ToDictionary(
                static source => source.Key,
                static source => source.Value.ExecutionPermissions
            ),
            sourcePlanning?.SourcePlanResultsBySourceId
        )
        {
            SubqueryReuseSignature = GetSubqueryReuseSignature(items.PlanningResult, cancellationToken),
        };

        cancellationToken.ThrowIfCancellationRequested();
        return facts;
    }

    private static string? GetSubqueryReuseSignature(PlanningResult? result, CancellationToken cancellationToken)
    {
        if (result?.SubqueryReuse is not { Count: > 0 } contracts)
            return null;

        var signature = new StringBuilder();
        foreach (var contract in contracts)
        {
            cancellationToken.ThrowIfCancellationRequested();
            signature
                .Append(contract.Identifier)
                .Append(':')
                .Append(contract.Strategy)
                .Append(':')
                .Append(contract.Permission?.Length ?? 0)
                .Append(':')
                .Append(contract.Permission);
            if (contract.ArgumentIdentity is { Length: > 0 } arguments)
                signature.Append(':').Append(arguments);
            signature.AppendLine();
        }
        return CompiledQueryArtifactSupport.ComputeHash(signature.ToString());
    }
}
