using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter.Tests.Components;
using Musoq.Converter.Tests.Schema;
using Musoq.Parser;
using Musoq.Parser.Diagnostics;

namespace Musoq.Converter.Tests;

[TestClass]
public sealed class QuantifiedCompilationDiagnosticTests
{
    private const string Source = "from values { (Seed: 1) } a";

    [TestMethod]
    [DataRow("all")]
    [DataRow("any")]
    public void ConstantQuantifier_NoWarningForGeneratedCandidatePredicate(string quantifier)
    {
        var result = Compile($"select 1 {Source} where 3 > {quantifier} (select 2 from values {{ (Seed: 2) }} b)");

        Assert.IsTrue(result.Succeeded, string.Join(" | ", result.Diagnostics));
        using var compiled = result.CompiledQuery;
        Assert.IsEmpty(
            result.Diagnostics,
            string.Join(" | ", result.Diagnostics.Select(item => item.ToDetailedString()))
        );
    }

    [TestMethod]
    public void AuthoredConstantPredicate_StillReportsContradiction()
    {
        var query = $"select 1 {Source} where false";
        var result = Compile(query);

        Assert.IsTrue(result.Succeeded, string.Join(" | ", result.Diagnostics));
        using var compiled = result.CompiledQuery;
        var warning = result.Warnings.Single();
        Assert.AreEqual(DiagnosticCode.MQ5011_ContradictoryCondition, warning.Code);
        Assert.AreEqual(DiagnosticSeverity.Warning, warning.Severity);
        Assert.AreEqual(DiagnosticPhase.Bind, warning.Phase);
        Assert.AreEqual(DiagnosticSourceKind.Query, warning.SourceKind);
        Assert.Contains("always evaluates to false", warning.Message);
        Assert.AreEqual(new TextSpan(query.Length - 5, 5), warning.Span);
    }

    [TestMethod]
    [DataRow("any", true)]
    [DataRow("all", true)]
    [DataRow("any", false)]
    public void QuantifiedComparisonOfIncompatibleTypes_IdentifiesTheAuthoredPredicate(string quantifier, bool filter)
    {
        var predicate = BuildComparison(quantifier, "'bad'");
        var query = BuildQuery(predicate, filter);
        var result = Compile(query);

        Assert.IsFalse(result.Succeeded);
        var error = result.Errors.Single();
        Assert.AreEqual(DiagnosticCode.MQ3005_TypeMismatch, error.Code, error.ToDetailedString());
        Assert.AreEqual(DiagnosticSeverity.Error, error.Severity);
        Assert.AreEqual(DiagnosticPhase.Bind, error.Phase);
        Assert.AreEqual(DiagnosticSourceKind.Query, error.SourceKind);
        Assert.Contains("'Int32'", error.Message);
        Assert.Contains("'String'", error.Message);
        Assert.AreEqual(new TextSpan(query.IndexOf(predicate, StringComparison.Ordinal), predicate.Length), error.Span);
    }

    [TestMethod]
    [DataRow("any", true)]
    [DataRow("all", true)]
    [DataRow("any", false)]
    public void QuantifiedComparisonOfCompatibleTypes_Compiles(string quantifier, bool filter)
    {
        var result = Compile(BuildQuery(BuildComparison(quantifier, "2"), filter));

        Assert.IsTrue(result.Succeeded, string.Join(" | ", result.Diagnostics));
        using var compiled = result.CompiledQuery;
        Assert.IsEmpty(result.Diagnostics);
    }

    private static string BuildComparison(string quantifier, string value) =>
        $"a.Seed > {quantifier} (select b.Item from values {{ (Item: {value}) }} b)";

    private static string BuildQuery(string predicate, bool filter) =>
        filter ? $"select 1 {Source} where {predicate}" : $"select {predicate} {Source}";

    private static BuildResult Compile(string query) =>
        InstanceCreator.CompileWithDiagnostics(
            query,
            nameof(QuantifiedCompilationDiagnosticTests),
            new SystemSchemaProvider(),
            new TestsLoggerResolver()
        );
}
