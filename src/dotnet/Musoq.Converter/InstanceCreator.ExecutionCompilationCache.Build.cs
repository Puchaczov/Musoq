using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using Musoq.Converter.Build;
using Musoq.Converter.Exceptions;
using Musoq.Evaluator;
using Musoq.Parser.Diagnostics;
using Musoq.Runtime;
using Musoq.Schema;

namespace Musoq.Converter;

public static partial class InstanceCreator
{
    private static BuildResult? TryCreateCachedExecutionBuildResult(
        string script,
        string assemblyName,
        ISchemaProvider schemaProvider,
        ILoggerResolver loggerResolver,
        CompilationOptions compilationOptions,
        ExecutionCompilationCacheKey cacheKey,
        EvaluatorPerformanceTelemetry.CompilationScope telemetry,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var lookupStarted = Stopwatch.GetTimestamp();
        using var cacheReader = TryAcquireExecutionCompilationReader(cacheKey, out var entry);
        if (cacheReader is null || entry is null)
        {
            telemetry.AddPhase("cache-lookup", lookupStarted);
            return null;
        }

        var cachedCompilation = entry.Compilation;
        telemetry.AddPhase("cache-lookup", lookupStarted);
        var diagnosticContext = new DiagnosticContext(new SourceText(script));
        var items = CreateBuildItems(script, assemblyName, schemaProvider, diagnosticContext, cancellationToken);
        if (entry.Preparation is { } prepared)
        {
            var started = Stopwatch.GetTimestamp();
            if (cacheKey.Identity != ReadCompilationIdentity(schemaProvider))
                return null;
            items.SchemaProvider = new global::Musoq.Evaluator.TemporarySchemas.TransitionSchemaProvider(
                schemaProvider
            );
            items.CompilationOptions = compilationOptions;
            items.ScriptParameterDefinitions = prepared.Parameters;
            items.SourceRuntimeSettingsBySourceContextId = prepared.Settings;
            items.SourceRuntimeSettingDescriptionsBySourceContextId = prepared.Descriptions;
            telemetry.SetSemanticContractFingerprint(cachedCompilation.SemanticContractFingerprint);
            telemetry.AddPhase("cache-hit-prepared", started);
            return ActivateCachedExecution(entry, items, script, loggerResolver, [], telemetry, cancellationToken);
        }

        using var semanticCacheScope = new SemanticCacheScope(items);
        items.EmitPdb = Debugger.IsAttached;
        items.CompilationOptions = compilationOptions;
        items.StopAfterPlanning = true;
        items.RetainSemanticCacheState = true;

        Exception? caughtException = null;
        var cachedBuildStarted = Stopwatch.GetTimestamp();
        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            Build(items, CreateExecutableBuildChain(loggerResolver));
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (CompilationException ce)
        {
            cancellationToken.ThrowIfCancellationRequested();
            caughtException = ce;
            TargetDiagnosticReporter.ReportCompilationFailure(ce, diagnosticContext);
        }
        catch (AstValidationException ave)
        {
            cancellationToken.ThrowIfCancellationRequested();
            caughtException = ave;
            diagnosticContext.ReportException(ave);
        }
        catch (MultiStatementQueryException mse)
        {
            cancellationToken.ThrowIfCancellationRequested();
            caughtException = mse;
            diagnosticContext.ReportException(mse);
        }
        catch (Exception ex) when (EvaluatorExceptionTaxonomy.IsExpectedQueryFailure(ex))
        {
            cancellationToken.ThrowIfCancellationRequested();
            caughtException = ex;
            diagnosticContext.ReportException(ex);
        }
        catch (Exception ex)
        {
            cancellationToken.ThrowIfCancellationRequested();
            caughtException = ex;
            if (!diagnosticContext.HasErrors)
                diagnosticContext.ReportException(InternalDiagnosticException.ForCompiler(ex));
        }
        finally
        {
            telemetry.AddPhase("cache-hit-planning", cachedBuildStarted);
        }

        var diagnostics = diagnosticContext.Diagnostics.ToList();
        cancellationToken.ThrowIfCancellationRequested();
        if (diagnosticContext.HasErrors)
            return BuildResult.Failure(diagnostics, script, caughtException, items);

        var semanticContractFingerprint = CreateSemanticExecutionContractFingerprint(
            items,
            schemaProvider,
            cancellationToken
        );
        cancellationToken.ThrowIfCancellationRequested();
        telemetry.SetSemanticContractFingerprint(semanticContractFingerprint);
        if (
            !string.Equals(
                cachedCompilation.SemanticContractFingerprint,
                semanticContractFingerprint,
                StringComparison.Ordinal
            )
        )
            return null;

        if (!CanUseExecutionCompilationCache(items))
        {
            return null;
        }

        return ActivateCachedExecution(entry, items, script, loggerResolver, diagnostics, telemetry, cancellationToken);
    }

    private static BuildResult ActivateCachedExecution(
        ExactExecutionCompilation entry,
        BuildItems items,
        string script,
        ILoggerResolver loggerResolver,
        List<Diagnostic> diagnostics,
        EvaluatorPerformanceTelemetry.CompilationScope telemetry,
        CancellationToken cancellationToken
    )
    {
        var cachedCompilation = entry.Compilation;
        items.ExecutableArtifact = cachedCompilation.Template.ExecutableArtifact;
        IRowRunnable? runnable = null;
        CompiledQuery? compiledQuery = null;
        try
        {
            var runnableStarted = Stopwatch.GetTimestamp();
            cancellationToken.ThrowIfCancellationRequested();
            runnable = CreateRunnable(cachedCompilation, items, entry.Preparation?.Plans);
            runnable.Logger = loggerResolver.ResolveLogger();
            cancellationToken.ThrowIfCancellationRequested();
            telemetry.AddPhase("cache-hit-runnable", runnableStarted);
            telemetry.SetArtifactIdentity(
                cachedCompilation.Template.RunnableTypeName,
                emitted: false,
                loaded: entry.Preparation?.QueryScopedRows ?? ContainsQueryScopedRowTransfer(items)
            );
            telemetry.SetBindingIdentity(
                $"{items.SchemaProvider.GetType().AssemblyQualifiedName}|{items.QueryResultMode}"
            );
            compiledQuery = new CompiledQuery(runnable);
            runnable = null;
            cancellationToken.ThrowIfCancellationRequested();
            if (entry.Preparation is null)
                CompleteSemanticCache(items, commit: true, cancellationToken: CancellationToken.None);
            diagnostics.AddRange(
                cachedCompilation.Template.FinalizationWarnings.Select(TargetDiagnosticReporter.Convert)
            );
            return BuildResult.Success(compiledQuery, diagnostics, script, items);
        }
        catch
        {
            compiledQuery?.Dispose();
            (runnable as IDisposable)?.Dispose();
            throw;
        }
    }
}
