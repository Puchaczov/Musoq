using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter.Tests.Components;
using Musoq.Converter.Tests.Schema;
using Musoq.Parser;
using Musoq.Parser.Diagnostics;

namespace Musoq.Converter.Tests;

[TestClass]
public sealed class CteDeclarationCompilationDiagnosticTests
{
    private const string OrdinaryBody = " as (select 1 as N from #system.dual())";
    private const string RecursiveBody = " as (select 1 as N from #system.dual() union all select N + 1 as N from ";
    private const string RecursiveSuffix = " where N < 2)";

    [TestMethod]
    [DataRow("with a as (select N from b), b as (select N from a) select N from a")]
    [DataRow(
        "with feed as (select 1 as N from #system.dual()), consumer as (select N from a), "
            + "a as (select x.N from b x inner join feed f on x.N = f.N), b as (select N from a) select N from consumer"
    )]
    public void ReachableCteCycle_ReportsItsDependencyChain(string query)
    {
        var result = Compile(query);

        Assert.IsFalse(result.Succeeded);
        var error = result.Errors.Single();
        Assert.AreEqual(DiagnosticCode.MQ3016_CircularReference, error.Code, error.ToDetailedString());
        Assert.AreEqual(DiagnosticSeverity.Error, error.Severity);
        Assert.AreEqual(DiagnosticPhase.Bind, error.Phase);
        Assert.AreEqual(DiagnosticSourceKind.Query, error.SourceKind);
        Assert.Contains("a -> b -> a", error.Message);
        Assert.DoesNotContain("consumer", error.Message);
        Assert.DoesNotContain("feed", error.Message);
        Assert.AreEqual(new TextSpan(query.IndexOf("a as (", StringComparison.Ordinal), 1), error.Span);
    }

    [TestMethod]
    public void AcyclicCteDefinitions_Compile()
    {
        const string query = "with a as (select 1 as N from #system.dual()), b as (select N from a) select N from b";
        var result = Compile(query);

        Assert.IsTrue(result.Succeeded, string.Join(" | ", result.Diagnostics));
        using var compiled = result.CompiledQuery;
        Assert.IsEmpty(result.Diagnostics);
    }

    [TestMethod]
    [DataRow("[__OUTER__]")]
    [DataRow("expanded")]
    public void AuthoredCteName_CanMatchTheGraphsDisplayMarker(string name)
    {
        var result = Compile($"with a{OrdinaryBody}, {name} as (select N from a) select N from {name}");

        Assert.IsTrue(result.Succeeded, string.Join(" | ", result.Diagnostics.Select(item => item.ToDetailedString())));
        using var compiled = result.CompiledQuery;
        Assert.IsEmpty(result.Diagnostics);
    }

    [TestMethod]
    public void UnreachableCteCycle_UsesNormalDefinitionValidation()
    {
        const string query = "with a as (select N from b), b as (select N from a) select 1 as N from #system.dual()";
        var result = Compile(query);

        Assert.IsFalse(result.Succeeded);
        Assert.AreEqual(DiagnosticCode.MQ3023_TableNotDefined, result.Errors.Single().Code);
    }

    [TestMethod]
    [DataRow(false, "[items]")]
    [DataRow(true, "c")]
    public void RepeatedCteName_PointsAtItsSecondDeclaration(bool recursive, string name)
    {
        var (query, duplicateStart) = CreateQuery(recursive, name, name);
        var result = Compile(query);

        Assert.IsFalse(result.Succeeded);
        var error = result.Errors.Single();
        Assert.AreEqual(DiagnosticCode.MQ3021_DuplicateAlias, error.Code, error.ToDetailedString());
        Assert.AreEqual(DiagnosticSeverity.Error, error.Severity);
        Assert.AreEqual(DiagnosticPhase.Bind, error.Phase);
        Assert.AreEqual(DiagnosticSourceKind.Query, error.SourceKind);
        Assert.Contains($"'{name.Trim('[', ']')}' is already used", error.Message);
        Assert.AreEqual(new TextSpan(duplicateStart, name.Length), error.Span);
    }

    [TestMethod]
    [DataRow(false, "[items]")]
    [DataRow(true, "c")]
    public void DistinctCteNames_Compile(bool recursive, string name)
    {
        var (query, _) = CreateQuery(recursive, name, "other");
        var result = Compile(query);

        Assert.IsTrue(result.Succeeded, string.Join(" | ", result.Diagnostics));
        using var compiled = result.CompiledQuery;
        Assert.IsEmpty(result.Errors);
        Assert.AreEqual(DiagnosticCode.MQ5022_UnusedCte, result.Warnings.Single().Code);
    }

    [TestMethod]
    public void UnusedQuotedCte_PointsAtItsCompleteIdentifier()
    {
        const string name = "[spare rows]";
        var (query, _) = CreateQuery(false, name, "live");
        var result = Compile(query);

        Assert.IsTrue(result.Succeeded, string.Join(" | ", result.Diagnostics));
        using var compiled = result.CompiledQuery;
        var warning = result.Warnings.Single();
        Assert.AreEqual(DiagnosticCode.MQ5022_UnusedCte, warning.Code);
        Assert.AreEqual(DiagnosticSeverity.Warning, warning.Severity);
        Assert.AreEqual(DiagnosticPhase.Bind, warning.Phase);
        Assert.AreEqual(DiagnosticSourceKind.Query, warning.SourceKind);
        Assert.Contains("'spare rows' is not reachable", warning.Message);
        Assert.AreEqual(new TextSpan("with ".Length, name.Length), warning.Span);
    }

    [TestMethod]
    public void ReferencedQuotedCte_CompilesWithoutAnUnusedWarning()
    {
        var result = Compile($"with [spare rows]{OrdinaryBody} select N from [spare rows]");

        Assert.IsTrue(result.Succeeded, string.Join(" | ", result.Diagnostics));
        using var compiled = result.CompiledQuery;
        Assert.IsEmpty(result.Diagnostics);
    }

    private static (string Query, int SecondNameStart) CreateQuery(bool recursive, string first, string second)
    {
        var prefix = recursive
            ? $"with recursive {first}{RecursiveBody}{first}{RecursiveSuffix}, "
            : $"with {first}{OrdinaryBody}, ";
        var secondDefinition = recursive
            ? $"{second}{RecursiveBody}{second}{RecursiveSuffix}"
            : $"{second}{OrdinaryBody}";
        return ($"{prefix}{secondDefinition} select N from {second}", prefix.Length);
    }

    private static BuildResult Compile(string query) =>
        InstanceCreator.CompileWithDiagnostics(
            query,
            nameof(CteDeclarationCompilationDiagnosticTests),
            new SystemSchemaProvider(),
            new TestsLoggerResolver()
        );
}
