using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter.Tests.Components;
using Musoq.Converter.Tests.Schema;
using Musoq.Parser;
using Musoq.Parser.Diagnostics;

namespace Musoq.Converter.Tests;

[TestClass]
public sealed class PredicateCompilationDiagnosticTests
{
    [TestMethod]
    [DataRow("Dummy", "#system.dual()", "'x'")]
    [DataRow("d.Dummy", "#system.dual() d", "'x'")]
    [DataRow("Dummy", "#system.dual() d", "'x'")]
    [DataRow("Dummy", "#system.dual()", "'x' as V")]
    [DataRow("Dummy", "#system.dual()", "v.X")]
    public void NotInSubquery_DoesNotIntroduceAnUnknownAlias(string column, string source, string projected)
    {
        var query =
            $"select {column} from {source} where {column} not in (select {projected} from values {{ (X: 'x') }} v)";
        var result = InstanceCreator.CompileWithDiagnostics(
            query,
            nameof(NotInSubquery_DoesNotIntroduceAnUnknownAlias),
            new SystemSchemaProvider(),
            new TestsLoggerResolver()
        );

        Assert.IsTrue(result.Succeeded, string.Join(" | ", result.Diagnostics));
        using var compiled = result.CompiledQuery;
        Assert.IsEmpty(result.Errors);
        Assert.IsEmpty(result.Warnings);
    }

    [TestMethod]
    public void NotInSubquery_WithUnknownColumn_IdentifiesTheAuthoredName()
    {
        const string query =
            "select Missing from #system.dual() where Dummy not in (select 'x' from values { (X: 'x') } v)";
        var result = InstanceCreator.CompileWithDiagnostics(
            query,
            nameof(NotInSubquery_WithUnknownColumn_IdentifiesTheAuthoredName),
            new SystemSchemaProvider(),
            new TestsLoggerResolver()
        );

        Assert.IsFalse(result.Succeeded);
        var error = result.Errors.Single();
        Assert.AreEqual(DiagnosticCode.MQ3001_UnknownColumn, error.Code, error.ToDetailedString());
        Assert.AreEqual(DiagnosticSeverity.Error, error.Severity);
        Assert.AreEqual(DiagnosticPhase.Bind, error.Phase);
        Assert.AreEqual(DiagnosticSourceKind.Query, error.SourceKind);
        Assert.Contains("'Missing'", error.Message);
        Assert.AreEqual(new TextSpan(query.IndexOf("Missing", StringComparison.Ordinal), 7), error.Span);
    }

    [TestMethod]
    [DataRow("not in (select null::string from values { (X: 1) } v)", true)]
    [DataRow("in (select null::string from values { (X: 1) } v)", false)]
    [DataRow("not in (select 'x'::string from values { (X: 1) } v)", false)]
    [DataRow("not in (select null::string from values { (X: 1) } v where X = 0)", false)]
    public void NullInMembershipSubquery_WarnsOnlyWhenTheNullIsProven(string predicate, bool shouldWarn)
    {
        var query = $"select Dummy from #system.dual() where Dummy {predicate}";
        var result = InstanceCreator.CompileWithDiagnostics(
            query,
            nameof(NullInMembershipSubquery_WarnsOnlyWhenTheNullIsProven),
            new SystemSchemaProvider(),
            new TestsLoggerResolver()
        );

        Assert.IsTrue(result.Succeeded, string.Join(" | ", result.Diagnostics));
        using var compiled = result.CompiledQuery;
        var warnings = result.Warnings.Where(static warning =>
            warning.Code == DiagnosticCode.MQ5024_NullSensitiveNotIn
        );
        Assert.HasCount(shouldWarn ? 1 : 0, warnings, string.Join(" | ", result.Diagnostics));
        if (!shouldWarn)
            return;

        var warning = warnings.Single();
        Assert.AreEqual(DiagnosticSeverity.Warning, warning.Severity);
        Assert.AreEqual(DiagnosticPhase.Bind, warning.Phase);
        Assert.AreEqual(DiagnosticSourceKind.Query, warning.SourceKind);
        Assert.Contains("NOT IN", warning.Message);
        Assert.Contains("UNKNOWN", warning.Message);
        Assert.AreEqual(new TextSpan(query.IndexOf("null", StringComparison.Ordinal), 4), warning.Span);
    }

    [TestMethod]
    [DataRow("Dummy = null::string", DiagnosticCode.MQ5017_NullComparison, "NULL")]
    [DataRow("Dummy not in ('x', null::string)", DiagnosticCode.MQ5024_NullSensitiveNotIn, "NOT IN")]
    public void StrictCastOfNull_RetainsTheSpecificPredicateWarning(
        string predicate,
        DiagnosticCode expectedCode,
        string messageFragment
    )
    {
        var query = $"select Dummy from #system.dual() where {predicate}";
        var result = InstanceCreator.CompileWithDiagnostics(
            query,
            nameof(StrictCastOfNull_RetainsTheSpecificPredicateWarning),
            new SystemSchemaProvider(),
            new TestsLoggerResolver()
        );

        Assert.IsTrue(result.Succeeded, string.Join(" | ", result.Diagnostics));
        using var compiled = result.CompiledQuery;
        Assert.HasCount(1, result.Warnings, string.Join(" | ", result.Diagnostics));
        var warning = result.Warnings.Single();
        Assert.AreEqual(expectedCode, warning.Code, warning.ToDetailedString());
        Assert.AreEqual(DiagnosticSeverity.Warning, warning.Severity);
        Assert.AreEqual(DiagnosticPhase.Bind, warning.Phase);
        Assert.AreEqual(DiagnosticSourceKind.Query, warning.SourceKind);
        Assert.Contains(messageFragment, warning.Message);
        Assert.AreEqual(new TextSpan(query.IndexOf("null", StringComparison.Ordinal), 4), warning.Span);
    }

    [TestMethod]
    [DataRow("Dummy = 'x'::string")]
    [DataRow("Dummy not in ('x', 'y'::string)")]
    [DataRow("Dummy is not distinct from null::string")]
    [DataRow("Dummy is null or Dummy is null")]
    [DataRow("Dummy is null and Dummy is not distinct from null")]
    public void NonAdvisoryPredicates_RemainQuiet(string predicate)
    {
        var result = InstanceCreator.CompileWithDiagnostics(
            $"select Dummy from #system.dual() where {predicate}",
            nameof(NonAdvisoryPredicates_RemainQuiet),
            new SystemSchemaProvider(),
            new TestsLoggerResolver()
        );

        Assert.IsTrue(result.Succeeded, string.Join(" | ", result.Diagnostics));
        using var compiled = result.CompiledQuery;
        Assert.IsEmpty(result.Warnings, string.Join(" | ", result.Diagnostics));
    }
}
