using Musoq.Evaluator.IR.Optimization.Logical;
using Musoq.Evaluator.Visitors;
using Musoq.Parser.Nodes;

namespace Musoq.Converter.Build;

public partial class TransformTree
{
    private static (
        SemanticPreparation? Preparation,
        SemanticTemplateCachePublication? Publication
    ) PrepareSemanticQuery(RootNode queryTree, TransformPipelineContext context, SemanticTemplateCacheKey? key)
    {
        using (EvaluatorPerformanceTelemetry.BeginPhase("semantic.template-lookup"))
        {
            if (
                key is { } cachedKey
                && SemanticTemplateCache.TryGet(cachedKey, context.CancellationToken, out var cached)
            )
                return (cached, null);
        }

        PreLogicalNormalizationResult? normalization;
        using (EvaluatorPerformanceTelemetry.BeginPhase("semantic.normalization"))
        {
            if (!new PreLogicalNormalizer().TryNormalize(queryTree, context.DiagnosticContext, out normalization))
                return (null, null);
        }

        context.CancellationToken.ThrowIfCancellationRequested();
        var rawColumns = new ExtractRawColumnsVisitor();
        using (EvaluatorPerformanceTelemetry.BeginPhase("semantic.raw-columns"))
            normalization!.NormalizedRoot.Accept(new ExtractRawColumnsTraverseVisitor(rawColumns));

        context.CancellationToken.ThrowIfCancellationRequested();
        var preparation = new SemanticPreparation(
            normalization.NormalizedRoot,
            rawColumns.Columns,
            normalization.Trace
        );
        if (key is not { } publishKey)
            return (preparation, null);

        using var phase = EvaluatorPerformanceTelemetry.BeginPhase("semantic.template-capture");
        var publication = SemanticTemplateCache.PreparePublication(publishKey, preparation, context.CancellationToken);
        return (preparation with { RequiredColumns = publication?.RequiredColumns }, publication);
    }
}
