using System;
using System.Linq;
using System.Threading;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter.Build;
using Musoq.Converter.Tests.Components;
using Musoq.Evaluator;
using Musoq.Evaluator.IR.CodeGeneration;
using Musoq.Parser.Diagnostics;
using Musoq.Schema;

namespace Musoq.Converter.Tests;

[TestClass]
[DoNotParallelize]
public sealed class CompileTimeCancellationContractTests
{
    [TestMethod]
    public void SemanticPreparationHit_ShouldKeepPlanningRequestTokensTransient()
    {
        var query = $"select i.Value from #artifact.items() i where i.Value = '{Guid.NewGuid():N}'";
        var provider = new ArtifactSchemaProvider(new ArtifactSchema("snapshot"));
        var options = new CompilationOptions();
        using var cancellation = new CancellationTokenSource();

        var result = InstanceCreator.CompileWithDiagnostics(
            query,
            $"CancellationSnapshot_{Guid.NewGuid():N}",
            provider,
            new TestsLoggerResolver(),
            options,
            cancellation.Token
        );

        try
        {
            Assert.IsTrue(result.Succeeded, string.Join(Environment.NewLine, result.Errors));
            Assert.IsNotNull(result.BuildItems?.SemanticArtifacts);
        }
        finally
        {
            result.CompiledQuery?.Dispose();
        }

        var key = new SemanticTemplateCacheKey(query, ParsedQueryTemplateCache.DefaultParserContract);
        Assert.IsTrue(SemanticTemplateCache.TryGet(key, CancellationToken.None, out _));

        var snapshot = result.BuildItems!.SemanticArtifacts;
        Assert.IsNotEmpty(snapshot.SourcePlanRequestsPerSchema);
        Assert.IsTrue(
            snapshot.SourcePlanRequestsPerSchema.Values.All(static request =>
                request.CancellationToken == CancellationToken.None
            )
        );
        Assert.IsTrue(
            snapshot.Phase.Metadata.SourcePlanRequestsPerSchema.Values.All(static request =>
                request.CancellationToken == CancellationToken.None
            )
        );
    }

    [TestMethod]
    public void SemanticCacheKey_ShouldNotVaryWithInvocationToken()
    {
        var query = $"select i.Value from #artifact.items() i where i.Value = '{Guid.NewGuid():N}'";
        using var firstCancellation = new CancellationTokenSource();
        using var secondCancellation = new CancellationTokenSource();

        var context = TransformPipelineContext.From(
            new BuildItems
            {
                RawQuery = query,
                AssemblyName = "CancellationKey",
                SchemaProvider = new ArtifactSchemaProvider(new ArtifactSchema("key")),
                DiagnosticContext = new DiagnosticContext(new SourceText(query)),
                CancellationToken = firstCancellation.Token,
                EmitPdb = false,
            }
        );
        var first = SemanticTemplateCache.CreateKey(query, context);
        var second = SemanticTemplateCache.CreateKey(
            query,
            context with
            {
                CancellationToken = secondCancellation.Token,
            }
        );

        Assert.IsTrue(first.HasValue);
        Assert.AreEqual(first, second);
    }

    [TestMethod]
    public void ExecutionCacheKey_ShouldNotVaryWithInvocationToken()
    {
        const string query = "select i.Value from #artifact.items() i";
        var provider = new ArtifactSchemaProvider(new ArtifactSchema("key"));
        var options = new CompilationOptions();
        using var firstCancellation = new CancellationTokenSource();
        using var secondCancellation = new CancellationTokenSource();

        var first = InstanceCreator.CreateExecutionCompilationCacheKeyTestSignature(
            query,
            provider,
            options,
            ExecutionTargetIds.CSharpClr,
            TargetRenderProfile.ExecutionFast,
            firstCancellation.Token
        );
        var second = InstanceCreator.CreateExecutionCompilationCacheKeyTestSignature(
            query,
            provider,
            options,
            ExecutionTargetIds.CSharpClr,
            TargetRenderProfile.ExecutionFast,
            secondCancellation.Token
        );

        Assert.AreEqual(first, second);
    }

    [TestMethod]
    public void CanonicalExecutionContract_ShouldNotVaryWithInvocationToken()
    {
        const string query = "select i.Value from #artifact.items() i";
        var provider = new ArtifactSchemaProvider(new ArtifactSchema("contract"));
        var options = new CompilationOptions();
        using var firstCancellation = new CancellationTokenSource();
        using var secondCancellation = new CancellationTokenSource();
        var result = InstanceCreator.CompileWithDiagnostics(
            query,
            $"CancellationContract_{Guid.NewGuid():N}",
            provider,
            new TestsLoggerResolver(),
            options,
            firstCancellation.Token
        );

        try
        {
            Assert.IsTrue(result.Succeeded, string.Join(Environment.NewLine, result.Errors));
            Assert.IsNotNull(result.BuildItems);

            var first = InstanceCreator.CreateCanonicalExecutionContractForTests(
                result.BuildItems!,
                provider,
                firstCancellation.Token
            );
            var second = InstanceCreator.CreateCanonicalExecutionContractForTests(
                result.BuildItems!,
                provider,
                secondCancellation.Token
            );

            Assert.AreEqual(first, second);
        }
        finally
        {
            result.CompiledQuery?.Dispose();
        }
    }
}
