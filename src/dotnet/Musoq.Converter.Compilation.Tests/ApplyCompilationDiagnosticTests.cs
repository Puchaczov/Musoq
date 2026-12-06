using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter.Tests.Components;
using Musoq.Converter.Tests.Schema;
using Musoq.Parser;
using Musoq.Parser.Diagnostics;

namespace Musoq.Converter.Tests;

[TestClass]
public sealed class ApplyCompilationDiagnosticTests
{
    private const string QueryPrefix = "select 1 from values { (Seed: 1) } s cross apply ";
    private const string Modifier = "with ordinality";

    [TestMethod]
    [DataRow("values { (Ordinal: 7) }")]
    [DataRow("(select Ordinal from values { (Ordinal: 7) } t)")]
    public void OrdinalityCollision_IdentifiesTheAuthoredModifier(string source)
    {
        var query = $"{QueryPrefix}{source} item {Modifier}";
        var result = Compile(query);

        Assert.IsFalse(result.Succeeded);
        Assert.HasCount(1, result.Errors, string.Join(" | ", result.Errors));
        var error = result.Errors.Single();
        Assert.AreEqual(DiagnosticCode.MQ3002_AmbiguousColumn, error.Code, error.ToDetailedString());
        Assert.AreEqual(DiagnosticSeverity.Error, error.Severity);
        Assert.AreEqual(DiagnosticPhase.Bind, error.Phase);
        Assert.AreEqual(DiagnosticSourceKind.Query, error.SourceKind);
        Assert.Contains("'item'", error.Message);
        Assert.Contains("already exposes an Ordinal column", error.Message);
        Assert.AreEqual(new TextSpan(query.IndexOf(Modifier, StringComparison.Ordinal), Modifier.Length), error.Span);
    }

    [TestMethod]
    [DataRow("values { (Ordinal: 7) } item")]
    [DataRow("(select ExistingOrdinal from values { (ExistingOrdinal: 7) } t) item with ordinality")]
    public void ApplyWithoutAnOrdinalityCollision_Compiles(string source)
    {
        var result = Compile(QueryPrefix + source);

        Assert.IsTrue(result.Succeeded, string.Join(" | ", result.Diagnostics));
        using var compiled = result.CompiledQuery;
        Assert.IsEmpty(result.Diagnostics);
    }

    [TestMethod]
    [DataRow("1")]
    [DataRow("item.Ordinal")]
    public void InlineValuesWithOrdinality_Compiles(string projection)
    {
        var result = Compile(
            $"select {projection} from values {{ (Seed: 1) }} s cross apply values {{ (ExistingOrdinal: 7) }} item with ordinality"
        );

        Assert.IsTrue(result.Succeeded, string.Join(" | ", result.Diagnostics));
        using var compiled = result.CompiledQuery;
        Assert.IsEmpty(result.Diagnostics);
    }

    private static BuildResult Compile(string query) =>
        InstanceCreator.CompileWithDiagnostics(
            query,
            nameof(ApplyCompilationDiagnosticTests),
            new SystemSchemaProvider(),
            new TestsLoggerResolver()
        );
}
