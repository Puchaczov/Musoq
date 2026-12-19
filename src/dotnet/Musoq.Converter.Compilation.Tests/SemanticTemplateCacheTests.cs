using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter.Tests.Components;
using Musoq.Converter.Tests.Schema;
using Musoq.Evaluator;
using Musoq.Evaluator.IR.Logical;
using Musoq.Runtime;
using Musoq.Schema;
using Musoq.Schema.Optimization;
using Musoq.Tests.Common;

namespace Musoq.Converter.Tests;

[TestClass]
[DoNotParallelize]
public sealed class SemanticTemplateCacheTests
{
    [TestMethod]
    public void SharedPreparation_WhenReused_ShouldCloneSyntaxAndBindCurrentSchema()
    {
        var sql = $"select i.Value from #artifact.items() i where i.Value <> '{Guid.NewGuid():N}'";
        var provider = new ArtifactSchemaProvider(new ArtifactSchema("same"));
        var logger = new TestsLoggerResolver();
        var first = InstanceCreator.CompileWithDiagnostics(sql, "SemanticTemplateFirst", provider, logger);
        using var firstQuery = first.CompiledQuery;

        var key = CreateKey(sql);
        Assert.IsTrue(first.Succeeded, string.Join(Environment.NewLine, first.Errors));
        Assert.IsTrue(SemanticTemplateCache.TryGet(key, CancellationToken.None, out var cached));

        var second = InstanceCreator.CompileWithDiagnostics(sql, "SemanticTemplateSecond", provider, logger);
        using var secondQuery = second.CompiledQuery;
        Assert.IsTrue(second.Succeeded, string.Join(Environment.NewLine, second.Errors));
        var firstSemantic = first.BuildItems!.SemanticArtifacts;
        var secondSemantic = second.BuildItems!.SemanticArtifacts;
        Assert.AreNotSame(cached.NormalizedRoot, secondSemantic.Phase.NormalizedQuery);
        Assert.AreNotSame(firstSemantic.Phase.NormalizedQuery, secondSemantic.Phase.NormalizedQuery);
        Assert.AreNotSame(firstSemantic.Phase.MetadataQuery, secondSemantic.Phase.MetadataQuery);
        Assert.AreNotSame(firstSemantic.TransformedQueryTree, secondSemantic.TransformedQueryTree);
    }

    [TestMethod]
    public void SharedPreparation_WhenOptionsChange_ShouldApplyCurrentOptimizerOptions()
    {
        var sql = $"select 1 + 2 as Total from #system.dual() d where d.Dummy <> '{Guid.NewGuid():N}'";
        var provider = new SystemSchemaProvider();
        var logger = new TestsLoggerResolver();
        var first = InstanceCreator.CompileWithDiagnostics(sql, "SemanticTemplateOptions", provider, logger);
        using var firstQuery = first.CompiledQuery;
        var second = InstanceCreator.CompileWithDiagnostics(
            sql,
            "SemanticTemplateOptions",
            provider,
            logger,
            new CompilationOptions(useConstantFolding: false)
        );
        using var secondQuery = second.CompiledQuery;

        Assert.IsTrue(first.Succeeded, string.Join(Environment.NewLine, first.Errors));
        Assert.IsTrue(second.Succeeded, string.Join(Environment.NewLine, second.Errors));
        Assert.AreNotEqual(
            LogicalPlanPrinter.Print(first.BuildItems!.LogicalPlan!),
            LogicalPlanPrinter.Print(second.BuildItems!.LogicalPlan!)
        );
    }

    [TestMethod]
    public void ArtifactLoad_WhenTheSameProviderChangesSchema_ShouldRejectTheOldArtifact()
    {
        const string sql = "select i.Value as Value from #artifact.items() i";
        var provider = new MutableArtifactProvider(new ArtifactSchema("text"));
        var logger = new TestsLoggerResolver();
        var initial = InstanceCreator.CompileArtifactWithDiagnostics(sql, "ChangingSchema", provider, logger);
        Assert.IsTrue(initial.Succeeded, string.Join(Environment.NewLine, initial.Errors));
        Assert.IsTrue(SemanticTemplateCache.TryGet(CreateKey(sql), CancellationToken.None, out _));

        provider.Schema = new ArtifactIntSchema(42);
        var loaded = InstanceCreator.CreateExecutableFromArtifactWithDiagnostics(
            sql,
            initial.Artifact!,
            provider,
            logger
        );
        Assert.IsFalse(loaded.Succeeded);
        Assert.IsTrue(
            loaded.Errors.Any(static error =>
                error.Message.Contains(
                    CompiledQueryArtifactSupport.MetadataSemanticShapeSha256,
                    StringComparison.Ordinal
                )
            ),
            string.Join(Environment.NewLine, loaded.Errors)
        );

        using var query = InstanceCreator.CompileForExecution(sql, "ChangingSchema", provider, logger);
        using var rows = query.RunTable();
        Assert.AreEqual(42, rows.Single().GetValue<int>(0));
    }

    [TestMethod]
    public void ArtifactLoad_WithWarmPreparation_ShouldRecheckSettingsAndSourcePermissions()
    {
        const string sql = "select s.Token from #settings.items() s";
        var provider = new SettingsArtifactSchemaProvider();
        var logger = new TestsLoggerResolver();
        var package = InstanceCreator.CompileArtifactWithDiagnostics(
            sql,
            "ChangingPermissions",
            provider,
            logger,
            new CompilationOptions(sourceRuntimeSettingsResolver: new TokenSettingsResolver("compile"))
        );
        Assert.IsTrue(package.Succeeded, string.Join(Environment.NewLine, package.Errors));
        Assert.IsTrue(SemanticTemplateCache.TryGet(CreateKey(sql), CancellationToken.None, out _));
        var loadOptions = new CompilationOptions(sourceRuntimeSettingsResolver: new TokenSettingsResolver("load"));
        var first = InstanceCreator.CreateExecutableFromArtifactWithDiagnostics(
            sql,
            package.Artifact!,
            provider,
            logger,
            loadOptions
        );
        Assert.IsTrue(first.Succeeded, string.Join(Environment.NewLine, first.Errors));
        using var loaded = first.CompiledQuery!;
        using var rows = loaded.RunTable();
        Assert.AreEqual("load", rows.Single().GetValue<string>(0));
        var previousPlanCount = provider.Schema.PlanCount;

        provider.Schema.ExecutionPermissions = SourceExecutionPermissions.ConcurrentRowProcessing;
        var changed = InstanceCreator.CreateExecutableFromArtifactWithDiagnostics(
            sql,
            package.Artifact!,
            provider,
            logger,
            loadOptions
        );
        Assert.AreEqual(previousPlanCount + 1, provider.Schema.PlanCount);
        Assert.IsFalse(changed.Succeeded);
        Assert.IsTrue(
            changed.Errors.Any(static error =>
                error.Message.Contains(
                    CompiledQueryArtifactSupport.MetadataSemanticShapeSha256,
                    StringComparison.Ordinal
                )
            ),
            string.Join(Environment.NewLine, changed.Errors)
        );
    }

    [TestMethod]
    public async Task ArtifactLoads_WhenConcurrent_ShouldUseCurrentProviderAndParameterValues()
    {
        const string sql =
            "param(expected: string) select i.Value as Value from #artifact.items() i where i.Value = $expected";
        var logger = new TestsLoggerResolver();
        var original = InstanceCreator.CompileArtifactWithDiagnostics(
            sql,
            "ConcurrentSyntaxPreparation",
            new ArtifactSchemaProvider(new ArtifactSchema("initial")),
            logger
        );
        Assert.IsTrue(original.Succeeded, string.Join(Environment.NewLine, original.Errors));

        var values = await Task.WhenAll(
            Enumerable
                .Range(0, 8)
                .Select(index =>
                    Task.Run(() =>
                    {
                        var expected = $"request-{index}";
                        using var cancellation = new CancellationTokenSource();
                        var loaded = InstanceCreator.CreateExecutableFromArtifactWithDiagnostics(
                            sql,
                            original.Artifact!,
                            new ArtifactSchemaProvider(new ArtifactSchema(expected)),
                            logger,
                            cancellation.Token
                        );
                        Assert.IsTrue(loaded.Succeeded, string.Join(Environment.NewLine, loaded.Errors));
                        using var query = loaded.CompiledQuery!;
                        using var rows = query.RunTable(
                            new TypedQueryRunOptions(
                                cancellation.Token,
                                NativeParameterFixture.Capture(
                                    new Dictionary<string, object?> { ["expected"] = expected }
                                )
                            )
                        );
                        return rows.Single().GetValue<string>(0);
                    })
                )
        );

        CollectionAssert.AreEqual(Enumerable.Range(0, 8).Select(index => $"request-{index}").ToArray(), values);
    }

    private static SemanticTemplateCacheKey CreateKey(string sql) =>
        new(sql, ParsedQueryTemplateCache.DefaultParserContract);

    private sealed class MutableArtifactProvider(ISchema schema) : ISchemaProvider
    {
        public ISchema Schema { get; set; } = schema;

        public ISchema GetSchema(string schemaName) => Schema;
    }
}
