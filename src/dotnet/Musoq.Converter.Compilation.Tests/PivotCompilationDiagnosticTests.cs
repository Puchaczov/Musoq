using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter.Tests.Components;
using Musoq.Converter.Tests.Schema;
using Musoq.Parser;
using Musoq.Parser.Diagnostics;

namespace Musoq.Converter.Tests;

[TestClass]
public sealed class PivotCompilationDiagnosticTests
{
    private const string Prefix = "pivot values { (K: 'a', V: 1) } r on K in ";

    [TestMethod]
    [DataRow("('a' as Sales, 'b' as sales) using Sum(V)", "sales", "sales")]
    [DataRow("('a', 'a') using Sum(V)", "'a'", "a")]
    [DataRow("('a' as K) using Sum(V) group by K", "K)", "K")]
    public void SingleMeasureDuplicateOutput_PointsAtTheCollidingPivotValue(string clauses, string marker, string name)
    {
        var result = Compile(Prefix + clauses);

        Assert.IsFalse(result.Succeeded);
        var error = result.Errors.Single();
        Assert.AreEqual(DiagnosticCode.MQ2008_DuplicateAlias, error.Code, error.ToDetailedString());
        Assert.AreEqual(DiagnosticSeverity.Error, error.Severity);
        Assert.AreEqual(DiagnosticPhase.Parse, error.Phase);
        Assert.AreEqual(DiagnosticSourceKind.Query, error.SourceKind);
        Assert.Contains($"duplicate output column name '{name}'", error.Message);
        var span = new TextSpan(
            Prefix.Length + clauses.LastIndexOf(marker, StringComparison.Ordinal),
            marker.TrimEnd(')').Length
        );
        Assert.AreEqual(span, error.Span);
    }

    [TestMethod]
    [DataRow("('a' as Sales, 'b' as Revenue) using Sum(V)")]
    [DataRow("('a', 'b') using Sum(V)")]
    [DataRow("('a' as Sales) using Sum(V) group by K")]
    public void SingleMeasureWithDistinctOutputNames_Compiles(string clauses)
    {
        var result = Compile(Prefix + clauses);

        Assert.IsTrue(result.Succeeded, string.Join(" | ", result.Diagnostics));
        using var compiled = result.CompiledQuery;
        Assert.IsEmpty(result.Diagnostics);
    }

    private static BuildResult Compile(string query) =>
        InstanceCreator.CompileWithDiagnostics(
            query,
            nameof(PivotCompilationDiagnosticTests),
            new SystemSchemaProvider(),
            new TestsLoggerResolver()
        );
}
