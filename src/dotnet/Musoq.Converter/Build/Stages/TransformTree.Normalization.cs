using System.Collections.Generic;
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

        var preparation = NormalizeSemanticQuery(queryTree, context);
        if (preparation is null)
            return (null, null);
        if (key is not { } publishKey)
            return (preparation, null);

        using var phase = EvaluatorPerformanceTelemetry.BeginPhase("semantic.template-capture");
        var publication = SemanticTemplateCache.PreparePublication(publishKey, preparation, context.CancellationToken);
        return (preparation with { RequiredColumns = publication?.RequiredColumns }, publication);
    }

    private static SemanticPreparation? NormalizeSemanticQuery(
        RootNode queryTree,
        TransformPipelineContext context,
        IReadOnlySet<string>? mixedKeyScalarSubqueries = null
    )
    {
        PreLogicalNormalizationResult? normalization;
        using (EvaluatorPerformanceTelemetry.BeginPhase("semantic.normalization"))
        {
            if (
                !new PreLogicalNormalizer(mixedKeyScalarSubqueries).TryNormalize(
                    queryTree,
                    context.DiagnosticContext,
                    out normalization
                )
            )
                return null;
        }

        context.CancellationToken.ThrowIfCancellationRequested();
        var rawColumns = new ExtractRawColumnsVisitor();
        using (EvaluatorPerformanceTelemetry.BeginPhase("semantic.raw-columns"))
            normalization!.NormalizedRoot.Accept(new ExtractRawColumnsTraverseVisitor(rawColumns));

        context.CancellationToken.ThrowIfCancellationRequested();
        return new SemanticPreparation(normalization.NormalizedRoot, rawColumns.Columns, normalization.Trace);
    }

    private (SemanticMetadataPhaseResult Metadata, SemanticPreparation Preparation) BindSemanticQuery(
        RootNode parsedQuery,
        SemanticPreparation preparation,
        TransformPipelineContext context
    )
    {
        var visitor = CreateMetadataVisitor(context, preparation.RawColumns);
        var coordinator = new SemanticMetadataPhaseCoordinator();
        var metadata = coordinator.Analyze(preparation.NormalizedRoot, visitor, parsedQuery);
        if (context.DiagnosticContext.HasErrors || visitor.MixedKeyScalarSubqueries is not { Count: > 0 } mixedKeys)
            return (metadata, preparation);

        // Distinct inner keys can compare equal to the same outer key after numeric promotion.
        // Partitioning those rows before evaluating the bound comparison would change the scalar result.
        var refined = NormalizeSemanticQuery(parsedQuery, context, mixedKeys);
        if (refined is null)
            return (metadata, preparation);
        return (
            coordinator.Analyze(
                refined.NormalizedRoot,
                CreateMetadataVisitor(context, refined.RawColumns),
                parsedQuery
            ),
            refined
        );
    }
}
