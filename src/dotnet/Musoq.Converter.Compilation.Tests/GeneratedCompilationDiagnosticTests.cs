using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter.Tests.Components;
using Musoq.Converter.Tests.Schema;
using Musoq.Parser;
using Musoq.Parser.Diagnostics;
using Musoq.Plugins;
using Musoq.Plugins.Attributes;
using Musoq.Schema;
using Musoq.Schema.DataSources;
using Musoq.Schema.Managers;

namespace Musoq.Converter.Tests;

[TestClass]
public sealed class GeneratedCompilationDiagnosticTests
{
    private const string Query = "select RemovedValue() from #diagnostic.dual()";
    private const string LegacyQuery = "select LegacyValue() from #diagnostic.dual()";
    private const string Control = "select CurrentValue() from #diagnostic.dual()";
    private const string MixedDiagnosticsQuery = "select LegacyValue(), RemovedValue() from #diagnostic.dual()";
    private const string LiteralSentinel = "synthetic-literal-30";

    [TestMethod]
    [DataRow("LegacyValue", true, "CS0618", DiagnosticCode.MQ8003_GeneratedSourceWarning)]
    [DataRow("RemovedValue", false, "CS0619", DiagnosticCode.MQ8001_CodeGenerationFailed)]
    public void GeneratedDiagnostics_DoNotExposeSqlArgumentValues(
        string callable,
        bool succeeded,
        string targetCode,
        DiagnosticCode code
    )
    {
        var result = InstanceCreator.CompileWithDiagnostics(
            $"select {callable}('{LiteralSentinel}') from #diagnostic.dual()",
            nameof(GeneratedDiagnostics_DoNotExposeSqlArgumentValues),
            new DiagnosticSchemaProvider(),
            new TestsLoggerResolver()
        );

        Assert.AreEqual(succeeded, result.Succeeded, string.Join(" | ", result.Diagnostics));
        using var compiled = result.CompiledQuery;
        var diagnostic = result.Diagnostics.Single();
        Assert.AreEqual(code, diagnostic.Code, diagnostic.ToDetailedString());
        Assert.AreEqual(succeeded ? DiagnosticSeverity.Warning : DiagnosticSeverity.Error, diagnostic.Severity);
        Assert.AreEqual(DiagnosticSourceKind.GeneratedSource, diagnostic.SourceKind);
        Assert.AreEqual(targetCode, diagnostic.Arguments["targetCode"]);
        Assert.Contains(callable, diagnostic.Message);
        Assert.Contains("Use CurrentValue", diagnostic.Message);
        Assert.IsTrue(diagnostic.Location.IsValid);
        Assert.EndsWith(".g.cs", diagnostic.Location.FilePath!);
        Assert.IsNotNull(diagnostic.ContextSnippet);
        Assert.Contains(callable, diagnostic.ContextSnippet);
        Assert.DoesNotContain(LiteralSentinel, diagnostic.ToDetailedString());
        var envelope = result.ToAllEnvelopes().Single();
        Assert.DoesNotContain(LiteralSentinel, envelope.Message);
        Assert.DoesNotContain(LiteralSentinel, envelope.Snippet ?? "");
    }

    [TestMethod]
    public void GeneratedDiagnostics_DistinctCallsInBothExecutionPaths_ReportOncePerSqlCall()
    {
        var result = InstanceCreator.CompileWithDiagnostics(
            "select LegacyValue('first') as A, LegacyValue('second') as B from #diagnostic.dual()",
            nameof(GeneratedDiagnostics_DistinctCallsInBothExecutionPaths_ReportOncePerSqlCall),
            new DiagnosticSchemaProvider(),
            new TestsLoggerResolver()
        );
        using var compiled = result.CompiledQuery;
        Assert.IsTrue(result.Succeeded);
        Assert.HasCount(2, result.Warnings);
        Assert.AreNotEqual(result.Warnings[0].Location, result.Warnings[1].Location);
    }

    [TestMethod]
    public void GeneratedDiagnostics_CurrentProviderCallWithAnArgument_Compiles()
    {
        var result = InstanceCreator.CompileWithDiagnostics(
            $"select CurrentValue('{LiteralSentinel}') from #diagnostic.dual()",
            nameof(GeneratedDiagnostics_CurrentProviderCallWithAnArgument_Compiles),
            new DiagnosticSchemaProvider(),
            new TestsLoggerResolver()
        );

        Assert.IsTrue(result.Succeeded, string.Join(" | ", result.Diagnostics));
        using var compiled = result.CompiledQuery;
        Assert.IsEmpty(result.Diagnostics);
    }

    [TestMethod]
    public void ExecutionCompilation_WithObsoleteProviderCall_PreservesTheGeneratedWarning()
    {
        var result = InstanceCreator.CompileWithDiagnostics(
            LegacyQuery,
            nameof(ExecutionCompilation_WithObsoleteProviderCall_PreservesTheGeneratedWarning),
            new DiagnosticSchemaProvider(),
            new TestsLoggerResolver()
        );

        Assert.IsTrue(result.Succeeded, string.Join(" | ", result.Diagnostics));
        using var compiled = result.CompiledQuery;
        var nativeWarnings = result.BuildItems!.EmitResult.Diagnostics;
        Assert.IsTrue(nativeWarnings.Any(static item => item.Id == "CS0618"));
        Assert.HasCount(1, result.Warnings, string.Join(" | ", nativeWarnings));
        AssertObsoleteWarning(result.Warnings.Single());
    }

    [TestMethod]
    public void ArtifactCompilation_WithObsoleteProviderCall_PreservesTheGeneratedWarning()
    {
        var result = InstanceCreator.CompileArtifactWithDiagnostics(
            LegacyQuery,
            nameof(ArtifactCompilation_WithObsoleteProviderCall_PreservesTheGeneratedWarning),
            new DiagnosticSchemaProvider(),
            new TestsLoggerResolver()
        );

        Assert.IsTrue(result.Succeeded, string.Join(" | ", result.Diagnostics));
        Assert.HasCount(1, result.Warnings);
        AssertObsoleteWarning(result.Warnings.Single());
    }

    [TestMethod]
    public void ObsoleteWarningWithCustomId_UsesTheProvidersDiagnosticId()
    {
        const string query = "select LegacyValueWithId() from #diagnostic.dual()";
        const string targetCode = "MUSOQTEST001";
        var result = InstanceCreator.CompileWithDiagnostics(
            query,
            nameof(ObsoleteWarningWithCustomId_UsesTheProvidersDiagnosticId),
            new DiagnosticSchemaProvider(),
            new TestsLoggerResolver()
        );

        Assert.IsTrue(result.Succeeded, string.Join(" | ", result.Diagnostics));
        using var compiled = result.CompiledQuery;
        var emitted = result.BuildItems!.EmitResult.Diagnostics.Where(item => item.Id == targetCode).ToArray();
        Assert.HasCount(2, emitted);
        var native = emitted[0];
        Assert.AreEqual(native.GetMessage(), emitted[1].GetMessage());
        Assert.HasCount(
            1,
            result.Warnings,
            $"Native descriptor {native.Descriptor.Id}: {native.Descriptor.Title}. Native tags {string.Join(", ", native.Descriptor.CustomTags)}. Help {native.Descriptor.HelpLinkUri}"
        );
        var warning = result.Warnings.Single();
        Assert.AreEqual(DiagnosticCode.MQ8003_GeneratedSourceWarning, warning.Code);
        Assert.AreEqual(DiagnosticSeverity.Warning, warning.Severity);
        Assert.AreEqual(DiagnosticPhase.CodeGeneration, warning.Phase);
        Assert.AreEqual(DiagnosticSourceKind.GeneratedSource, warning.SourceKind);
        Assert.AreEqual(targetCode, warning.Arguments["targetCode"]);
        Assert.Contains("LegacyValueWithId", warning.Message);
        Assert.Contains("Use CurrentValue", warning.Message);
        Assert.IsTrue(warning.Location.IsValid);
        Assert.EndsWith(".g.cs", warning.Location.FilePath!);
    }

    [TestMethod]
    public void ExecutionCompilation_WithObsoleteProviderCall_PreservesWarningOnCacheHits()
    {
        var resultColumn = $"V{Guid.NewGuid():N}";
        var firstQuery = $"select LegacyValue() as {resultColumn} from #diagnostic.dual()";
        var provider = new CacheableDiagnosticSchemaProvider();
        var logger = new TestsLoggerResolver();
        var first = InstanceCreator.CompileWithDiagnostics(firstQuery, "ObsoleteCacheFirst", provider, logger);
        Assert.IsTrue(first.Succeeded, string.Join(" | ", first.Diagnostics));
        using var firstCompiled = first.CompiledQuery;
        var firstWarning = first.Warnings.Single();
        AssertObsoleteWarning(firstWarning);
        Assert.IsNotNull(first.BuildItems!.FinalizationResult);

        foreach (var query in new[] { firstQuery, firstQuery + " /* separate cache key */" })
        {
            var replay = InstanceCreator.CompileWithDiagnostics(query, "ObsoleteCacheReplay", provider, logger);
            Assert.IsTrue(replay.Succeeded, string.Join(" | ", replay.Diagnostics));
            using var replayCompiled = replay.CompiledQuery;
            Assert.IsNull(replay.BuildItems!.FinalizationResult, "A cached artifact should skip finalization.");
            var warning = replay.Warnings.Single();
            AssertObsoleteWarning(warning);
            Assert.AreEqual(firstWarning.Location, warning.Location);
            Assert.AreEqual(firstWarning.EndLocation, warning.EndLocation);
        }
    }

    [TestMethod]
    public void ExecutionCompilation_WithCachedWarning_PreservesFactsIndependentlyOfEarlierResults()
    {
        var query = $"select LegacyValue() as V{Guid.NewGuid():N} from #diagnostic.dual()";
        var provider = new CacheableDiagnosticSchemaProvider();
        var logger = new TestsLoggerResolver();
        var first = InstanceCreator.CompileWithDiagnostics(query, "WarningFactsFirst", provider, logger);
        Assert.IsTrue(first.Succeeded, string.Join(" | ", first.Diagnostics));
        using var firstCompiled = first.CompiledQuery;
        var firstWarning = first.Warnings.Single();
        AssertObsoleteWarning(firstWarning);
        (firstWarning.Arguments as IDictionary<string, string>)?.Remove("targetCode");

        var replay = InstanceCreator.CompileWithDiagnostics(query, "WarningFactsReplay", provider, logger);

        Assert.IsTrue(replay.Succeeded, string.Join(" | ", replay.Diagnostics));
        using var replayCompiled = replay.CompiledQuery;
        Assert.IsNull(replay.BuildItems!.FinalizationResult, "A cached artifact should skip finalization.");
        var replayWarning = replay.Warnings.Single();
        Assert.IsTrue(replayWarning.Arguments.ContainsKey("targetCode"), replayWarning.ToDetailedString());
        AssertObsoleteWarning(replayWarning);
        Assert.AreEqual(firstWarning.Location, replayWarning.Location);
    }

    [TestMethod]
    public void ExecutionCompilation_WhenRoslynRejectsProviderCall_PreservesTheGeneratedDiagnostic()
    {
        var result = InstanceCreator.CompileWithDiagnostics(
            Query,
            nameof(ExecutionCompilation_WhenRoslynRejectsProviderCall_PreservesTheGeneratedDiagnostic),
            new DiagnosticSchemaProvider(),
            new TestsLoggerResolver()
        );

        Assert.IsFalse(result.Succeeded);
        AssertGeneratedDiagnostic(result.Errors.Single());
    }

    [TestMethod]
    public void ArtifactCompilation_WhenRoslynRejectsProviderCall_PreservesTheGeneratedDiagnostic()
    {
        var result = InstanceCreator.CompileArtifactWithDiagnostics(
            Query,
            nameof(ArtifactCompilation_WhenRoslynRejectsProviderCall_PreservesTheGeneratedDiagnostic),
            new DiagnosticSchemaProvider(),
            new TestsLoggerResolver()
        );

        Assert.IsFalse(result.Succeeded);
        AssertGeneratedDiagnostic(result.Errors.Single());
    }

    [TestMethod]
    public void ExecutionCompilation_WithIndependentProviderCalls_PreservesWarningAndError()
    {
        var result = InstanceCreator.CompileWithDiagnostics(
            MixedDiagnosticsQuery,
            nameof(ExecutionCompilation_WithIndependentProviderCalls_PreservesWarningAndError),
            new DiagnosticSchemaProvider(),
            new TestsLoggerResolver()
        );

        Assert.IsFalse(result.Succeeded);
        AssertGeneratedDiagnostic(result.Errors.Single());
        Assert.HasCount(1, result.Warnings);
        AssertObsoleteWarning(result.Warnings.Single());
    }

    [TestMethod]
    public void ArtifactCompilation_WithIndependentProviderCalls_PreservesWarningAndError()
    {
        var result = InstanceCreator.CompileArtifactWithDiagnostics(
            MixedDiagnosticsQuery,
            nameof(ArtifactCompilation_WithIndependentProviderCalls_PreservesWarningAndError),
            new DiagnosticSchemaProvider(),
            new TestsLoggerResolver()
        );

        Assert.IsFalse(result.Succeeded);
        AssertGeneratedDiagnostic(result.Errors.Single());
        Assert.HasCount(1, result.Warnings);
        AssertObsoleteWarning(result.Warnings.Single());
    }

    [TestMethod]
    public void ExecutionCompilation_WhenProviderCallIsCurrent_Compiles()
    {
        var result = InstanceCreator.CompileWithDiagnostics(
            Control,
            nameof(ExecutionCompilation_WhenProviderCallIsCurrent_Compiles),
            new DiagnosticSchemaProvider(),
            new TestsLoggerResolver()
        );

        Assert.IsTrue(result.Succeeded, string.Join(" | ", result.Diagnostics));
        using var compiled = result.CompiledQuery;
        Assert.IsEmpty(result.Errors);
        Assert.IsEmpty(result.Warnings);
    }

    [TestMethod]
    public void NonRegexOverloadNamedMatch_DoesNotProduceRegexAdvice()
    {
        const string query = @"select Match('a\bword') from #diagnostic.dual()";
        var result = InstanceCreator.CompileWithDiagnostics(
            query,
            nameof(NonRegexOverloadNamedMatch_DoesNotProduceRegexAdvice),
            new DiagnosticSchemaProvider(),
            new TestsLoggerResolver()
        );

        Assert.IsTrue(result.Succeeded, string.Join(" | ", result.Diagnostics));
        using var compiled = result.CompiledQuery;
        Assert.IsEmpty(result.Warnings, string.Join(" | ", result.Diagnostics));
    }

    [TestMethod]
    [DataRow(
        @"select Match('C:\foo\bbar') from #diagnostic.dual()",
        @"\f",
        DiagnosticCode.MQ5014_SuspiciousOrdinaryStringEscape
    )]
    [DataRow(
        @"select Match('\bword', Dummy) from #diagnostic.dual()",
        @"\b",
        DiagnosticCode.MQ5015_SuspiciousRegexEscape
    )]
    public void MatchOverload_ReportsTheWarningForTheBoundSignature(
        string query,
        string escape,
        DiagnosticCode expectedCode
    )
    {
        var result = InstanceCreator.CompileWithDiagnostics(
            query,
            nameof(MatchOverload_ReportsTheWarningForTheBoundSignature),
            new DiagnosticSchemaProvider(),
            new TestsLoggerResolver()
        );

        Assert.IsTrue(result.Succeeded, string.Join(" | ", result.Diagnostics));
        using var compiled = result.CompiledQuery;
        var warning = result.Warnings.Single();
        Assert.AreEqual(expectedCode, warning.Code, warning.ToDetailedString());
        Assert.AreEqual(DiagnosticSeverity.Warning, warning.Severity);
        Assert.AreEqual(DiagnosticSourceKind.Query, warning.SourceKind);
        Assert.AreEqual(new TextSpan(query.IndexOf(escape, StringComparison.Ordinal), 2), warning.Span);
    }

    [TestMethod]
    [DataRow("HiddenValue", "HiddenLibrary", "not public")]
    [DataRow("ConfiguredValue", "ConfiguredLibrary", "public parameterless constructor")]
    public void RenderingCallOnUnconstructibleLibrary_ExplainsTheRequiredClrContract(
        string callable,
        string library,
        string reason
    )
    {
        var query = $"select {callable}() from #diagnostic.dual()";
        var result = InstanceCreator.CompileWithDiagnostics(
            query,
            nameof(RenderingCallOnUnconstructibleLibrary_ExplainsTheRequiredClrContract),
            new DiagnosticSchemaProvider(),
            new TestsLoggerResolver()
        );

        Assert.IsFalse(result.Succeeded);
        var error = result.Errors.Single();
        Assert.AreEqual(DiagnosticCode.MQ8001_CodeGenerationFailed, error.Code, error.ToDetailedString());
        Assert.AreEqual(DiagnosticSeverity.Error, error.Severity);
        Assert.AreEqual(DiagnosticPhase.CodeGeneration, error.Phase);
        Assert.AreEqual(DiagnosticSourceKind.GeneratedSource, error.SourceKind);
        Assert.AreEqual("MT1003", error.Arguments["targetCode"]);
        Assert.Contains("create an instance", error.Message);
        Assert.Contains(library, error.Message);
        Assert.Contains(reason, error.Message);
        Assert.AreEqual(SourceLocation.None, error.Location);
    }

    private static void AssertGeneratedDiagnostic(Diagnostic error)
    {
        Assert.AreEqual(DiagnosticCode.MQ8001_CodeGenerationFailed, error.Code, error.ToDetailedString());
        Assert.AreEqual(DiagnosticSeverity.Error, error.Severity);
        Assert.AreEqual(DiagnosticPhase.CodeGeneration, error.Phase);
        Assert.AreEqual(DiagnosticSourceKind.GeneratedSource, error.SourceKind);
        Assert.AreEqual("CS0619", error.Arguments["targetCode"]);
        Assert.Contains("RemovedValue", error.Message);
        Assert.Contains("Use CurrentValue", error.Message);
        Assert.IsTrue(error.Location.IsValid);
        Assert.EndsWith(".g.cs", error.Location.FilePath!);
        Assert.IsGreaterThan(error.Location.Offset, error.EndLocation.Offset);
    }

    private static void AssertObsoleteWarning(Diagnostic warning)
    {
        Assert.AreEqual(DiagnosticCode.MQ8003_GeneratedSourceWarning, warning.Code);
        Assert.AreEqual(DiagnosticSeverity.Warning, warning.Severity);
        Assert.AreEqual(DiagnosticPhase.CodeGeneration, warning.Phase);
        Assert.AreEqual(DiagnosticSourceKind.GeneratedSource, warning.SourceKind);
        Assert.AreEqual("CS0618", warning.Arguments["targetCode"]);
        Assert.Contains("LegacyValue", warning.Message);
        Assert.Contains("Use CurrentValue", warning.Message);
        Assert.IsTrue(warning.Location.IsValid);
        Assert.EndsWith(".g.cs", warning.Location.FilePath!);
        Assert.IsGreaterThan(warning.Location.Offset, warning.EndLocation.Offset);
    }

    private sealed class DiagnosticSchemaProvider : ISchemaProvider
    {
        public ISchema GetSchema(string schema) => new DiagnosticSchema();
    }

    public sealed class CacheableDiagnosticSchemaProvider : ISchemaProvider
    {
        public ISchema GetSchema(string schema) => new DiagnosticSchema();
    }

    private sealed class DiagnosticSchema() : SchemaBase("diagnostic", CreateFunctions())
    {
        public override ISchemaTable GetTableByName(
            string name,
            SourceMetadataContext metadataContext,
            params object?[] parameters
        ) => new DualTable();

        public override RowSource<T> GetRowSource<T, TArguments>(
            string name,
            SourceExecutionContext executionContext,
            TArguments nativeArguments
        ) => throw new AssertFailedException("Compilation must not open the datasource.");

        private static MethodsAggregator CreateFunctions()
        {
            var methods = new MethodsManager();
            methods.RegisterLibraries(new DiagnosticLibrary());
            methods.RegisterLibraries(new HiddenLibrary());
            methods.RegisterLibraries(new ConfiguredLibrary(1));
            return new MethodsAggregator(methods);
        }
    }

    public sealed class DiagnosticLibrary : LibraryBase
    {
        [BindableMethod]
        [Obsolete("Use CurrentValue.", error: true)]
        public int RemovedValue() => 1;

        [BindableMethod]
        public int CurrentValue() => 1;

        [BindableMethod]
        public int CurrentValue(string value) => value.Length;

        [BindableMethod]
        [Obsolete("Use CurrentValue.")]
        public int LegacyValue(string value) => value.Length;

        [BindableMethod]
        [Obsolete("Use CurrentValue.", error: true)]
        public int RemovedValue(string value) => value.Length;

        [BindableMethod]
        [Obsolete("Use CurrentValue.")]
        public int LegacyValue() => 1;

        [BindableMethod]
        [Obsolete("Use CurrentValue.", DiagnosticId = "MUSOQTEST001")]
        public int LegacyValueWithId() => 1;

        [BindableMethod]
        public string Match(string value) => value;
    }

    private sealed class HiddenLibrary : LibraryBase
    {
        [BindableMethod]
        public int HiddenValue() => 1;
    }

    public sealed class ConfiguredLibrary(int value) : LibraryBase
    {
        [BindableMethod]
        public int ConfiguredValue() => value;
    }
}
