using Musoq.Evaluator;
using Musoq.Evaluator.TemporarySchemas;
using Musoq.Evaluator.Visitors;
using Musoq.Evaluator.Visitors.Helpers.CteDependencyGraph;
using Musoq.Parser.Diagnostics;
using Musoq.Parser.Nodes;
using Musoq.Runtime;

namespace Musoq.Converter.Build;

public partial class TransformTree(BuildChain successor, ILoggerResolver loggerResolver) : BuildChain(successor)
{
    public override void Build(BuildItems items)
    {
        ArgumentNullException.ThrowIfNull(items);
        items.CancellationToken.ThrowIfCancellationRequested();
        var telemetry = EvaluatorPerformanceTelemetry.BeginPhase("semantic-pipeline");
        try
        {
            var context = TransformPipelineContext.From(items) with
            {
                SchemaProvider = new TransitionSchemaProvider(items.SchemaProvider),
            };
            context.CancellationToken.ThrowIfCancellationRequested();
            items.SchemaProvider = context.SchemaProvider;

            var parsedQueryTree = items.ParseArtifacts.RawQueryTree;
            var semanticKey = items.RetainSemanticCacheState
                ? SemanticTemplateCache.CreateKey(items.RawQuery, context)
                : null;
            var (preparation, publication) = PrepareSemanticQuery(parsedQueryTree, context, semanticKey);
            items.SemanticCachePublication = publication;
            if (preparation is null)
                return;

            SemanticMetadataPhaseResult? metadataPhase = null;
            try
            {
                var initialPreparation = preparation;
                using (EvaluatorPerformanceTelemetry.BeginPhase("semantic.metadata-binding"))
                    (metadataPhase, preparation) = BindSemanticQuery(parsedQueryTree, initialPreparation, context);
                if (!ReferenceEquals(preparation, initialPreparation))
                    items.SemanticCachePublication = null;
                context = context.AppendTrace(preparation.Trace);
                context.CancellationToken.ThrowIfCancellationRequested();
            }
            catch (Exception ex)
            {
                if (ex is OperationCanceledException)
                    throw;

                context.CancellationToken.ThrowIfCancellationRequested();

                DataSourceDiagnosticReporter.ReportOrRethrowProviderFailure(ex, context.DiagnosticContext);

                if (EvaluatorExceptionTaxonomy.IsExpectedQueryFailure(ex) && !context.DiagnosticContext.HasErrors)
                    context.DiagnosticContext.ReportException(ex);
                else if (!context.DiagnosticContext.HasErrors && !EvaluatorExceptionTaxonomy.IsExpectedQueryFailure(ex))
                    context.DiagnosticContext.ReportException(InternalDiagnosticException.ForCompiler(ex));
            }

            if (context.DiagnosticContext.HasErrors || metadataPhase is null)
                return;

            context.CancellationToken.ThrowIfCancellationRequested();
            var normalizedQueryTree = preparation.NormalizedRoot;
            var queryTree = metadataPhase.Query;
            new SemanticAdvisoryPhaseCoordinator().Analyze(
                metadataPhase.Query,
                metadataPhase.Metadata,
                context.DiagnosticContext,
                normalizedQueryTree,
                parsedQueryTree,
                context.CancellationToken,
                context.CompilationOptions.EnableQueryIntentHints
            );

            if (context.DiagnosticContext.HasErrors)
                return;

            context.CancellationToken.ThrowIfCancellationRequested();

            var metadataQueryTree = queryTree;
            var semanticMetadata = metadataPhase.Metadata;

            CteExecutionPlan? cteExecutionPlan;
            context.CancellationToken.ThrowIfCancellationRequested();
            using (EvaluatorPerformanceTelemetry.BeginPhase("semantic.cte-facts"))
                cteExecutionPlan = context.CompilationOptions.UseCteParallelization
                    ? ComputeCteExecutionPlan(queryTree, context.CancellationToken)
                    : null;
            context.CancellationToken.ThrowIfCancellationRequested();
            items.CteExecutionPlan = cteExecutionPlan;

            var metadataScopeArtifact = metadataPhase.Scope;
            RootNode rewrittenQueryTree;
            try
            {
                context.CancellationToken.ThrowIfCancellationRequested();
                using (EvaluatorPerformanceTelemetry.BeginPhase("semantic.rewrite"))
                    rewrittenQueryTree = new SemanticRewritePhaseCoordinator().Rewrite(
                        queryTree,
                        metadataScopeArtifact,
                        context.CompilationOptions
                    );
            }
            catch (Exception ex) when (EvaluatorExceptionTaxonomy.IsExpectedQueryFailure(ex))
            {
                context.CancellationToken.ThrowIfCancellationRequested();
                if (!context.DiagnosticContext.HasErrors)
                    context.DiagnosticContext.ReportException(ex);
                return;
            }
            queryTree = rewrittenQueryTree;
            context.CancellationToken.ThrowIfCancellationRequested();

            SemanticBuildArtifacts semanticArtifacts;
            using (EvaluatorPerformanceTelemetry.BeginPhase("semantic.artifact-freeze"))
                semanticArtifacts = BuildSemanticArtifacts(
                    parsedQueryTree,
                    normalizedQueryTree,
                    metadataQueryTree,
                    rewrittenQueryTree,
                    semanticMetadata,
                    metadataScopeArtifact,
                    cteExecutionPlan,
                    context.DiagnosticContext.Diagnostics,
                    context.CancellationToken
                );
            items.SemanticArtifacts = semanticArtifacts;
            context.CancellationToken.ThrowIfCancellationRequested();
            bool sourceContractsValid;
            using (EvaluatorPerformanceTelemetry.BeginPhase("semantic.source-contracts"))
                sourceContractsValid = ValidateGeneratedExecutionSourceContracts(
                    context,
                    queryTree,
                    metadataScopeArtifact,
                    semanticMetadata,
                    semanticArtifacts
                );
            context.CancellationToken.ThrowIfCancellationRequested();
            if (!sourceContractsValid)
                return;

            var scopeArtifact = semanticArtifacts.ScopeArtifact;

            PlanningStageBuildResult? planningStage;
            context.CancellationToken.ThrowIfCancellationRequested();
            using (EvaluatorPerformanceTelemetry.BeginPhase("semantic.planning"))
                planningStage = BuildPlans(semanticArtifacts, context, preparation.RequiredColumns);
            context.CancellationToken.ThrowIfCancellationRequested();
            PlanningBuildArtifacts? planningArtifacts = null;
            if (planningStage != null)
            {
                context = planningStage.Context;
                semanticArtifacts = planningStage.SemanticArtifacts;
                planningArtifacts = planningStage.Artifacts;
                items.UsedWhereNodes = semanticArtifacts.UsedWhereNodes;
                items.PlanningArtifacts = planningArtifacts;
                if (
                    PlannedInterpretationReaders.Generate(
                        context.SchemaRegistry,
                        context.CompilationOptions.InterpretationLimits,
                        planningArtifacts.PhysicalPlan
                    ) is
                    { } plannedSource
                )
                {
                    items.InterpreterSourceCode = plannedSource;
                    context = context with { InterpreterSourceCode = plannedSource };
                }
            }

            if (context.DiagnosticContext is { HasErrors: true } || context.StopAfterPlanning)
                return;

            if (planningArtifacts == null)
                return;

            ExecutionStageBuildResult executionStage;
            context.CancellationToken.ThrowIfCancellationRequested();
            using (EvaluatorPerformanceTelemetry.BeginPhase("semantic.execution-ir"))
                executionStage = BuildExecutionInspection(context, semanticArtifacts, planningArtifacts);
            context.CancellationToken.ThrowIfCancellationRequested();
            context = executionStage.Context;
            items.ExecutionArtifacts = executionStage.Artifacts;

            RenderingStageBuildResult? renderingStage;
            context.CancellationToken.ThrowIfCancellationRequested();
            using (EvaluatorPerformanceTelemetry.BeginPhase("semantic.rendering"))
                renderingStage = BuildWithIrRenderer(
                    context,
                    semanticArtifacts,
                    planningArtifacts,
                    executionStage.Artifacts,
                    scopeArtifact
                );
            context.CancellationToken.ThrowIfCancellationRequested();
            if (renderingStage == null)
                return;

            context = renderingStage.Context;
            items.OptimizerTraceText = context.OptimizerTraceText;
            items.RenderingArtifacts = renderingStage.Artifacts;
        }
        finally
        {
            telemetry.Dispose();
        }

        items.CancellationToken.ThrowIfCancellationRequested();
        Successor?.Build(items);
    }
}
