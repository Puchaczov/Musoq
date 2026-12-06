using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter.Tests.Components;
using Musoq.Converter.Tests.Schema;
using Musoq.Parser;
using Musoq.Parser.Diagnostics;

namespace Musoq.Converter.Tests;

[TestClass]
public sealed class FilterCompilationDiagnosticTests
{
    private const string Source = " from values { (N: 1) } s";
    private const string Filter = " filter (where N > 0)";
    private const string OrderedWindow = " over (order by N)";
    private const string Join = "select a.N from values { (N: 1) } a ";
    private const string Right = " values { (N: 2) } b on ";

    [TestMethod]
    public void AggregateInJoinCondition_ReportsItsPlacement()
    {
        const string prefix = Join + "inner join" + Right;
        var error = AssertCompileError(Compile(prefix + "Count(*) > 0"), DiagnosticCode.MQ3011_AggregateNotAllowed);

        Assert.Contains("Count", error.Message);
        Assert.Contains("JOIN ON", error.Message);
        Assert.AreEqual(new TextSpan(prefix.Length, "Count".Length), error.Span);
    }

    [TestMethod]
    public void WindowInJoinCondition_ReportsItsPlacement()
    {
        const string prefix = Join + "left join" + Right;
        const string window = "RowNumber() over (order by a.N)";
        var error = AssertCompileError(Compile(prefix + window + " > 0"), DiagnosticCode.MQ3101_WindowFunctionInFilter);

        Assert.Contains("JOIN ON", error.Message);
        Assert.Contains("QUALIFY", error.Message);
        Assert.AreEqual(new TextSpan(prefix.Length, window.Length), error.Span);
    }

    [TestMethod]
    [DataRow("select Count(*) filter (where false)" + Source, "excludes every row from this aggregate")]
    [DataRow(Join + "left join" + Right + "false", "no row pairs can match")]
    public void ConstantFalsePredicate_DescribesItsActualEffect(string query, string effect)
    {
        var result = Compile(query);

        Assert.IsTrue(result.Succeeded, string.Join(" | ", result.Diagnostics));
        using var compiled = result.CompiledQuery;
        var warning = result.Warnings.Single();
        Assert.AreEqual(DiagnosticCode.MQ5011_ContradictoryCondition, warning.Code);
        Assert.AreEqual(DiagnosticSeverity.Warning, warning.Severity);
        Assert.AreEqual(DiagnosticPhase.Bind, warning.Phase);
        Assert.AreEqual(DiagnosticSourceKind.Query, warning.SourceKind);
        Assert.Contains("always evaluates to false", warning.Message);
        Assert.Contains(effect, warning.Message);
        Assert.AreEqual(new TextSpan(query.IndexOf("false", StringComparison.Ordinal), 5), warning.Span);
    }

    [TestMethod]
    [DataRow("RowNumber", "()")]
    [DataRow("Lag", "(N)")]
    public void FilterOnNonAggregateWindow_ReportsTheCallable(string name, string args)
    {
        var result = Compile($"select {name}{args}{Filter}{OrderedWindow}{Source}");
        var error = AssertCompileError(result, DiagnosticCode.MQ3051_FilterOnNonAggregate);

        Assert.Contains("FILTER clause can only be applied to aggregate functions", error.Message);
        Assert.Contains($"'{name}'", error.Message);
        Assert.AreEqual(new TextSpan("select ".Length, name.Length), error.Span);
    }

    [TestMethod]
    [DataRow("")]
    [DataRow(" over ()")]
    public void FilterPredicateRequiresBoolean_ReportsTheActualType(string window)
    {
        const string prefix = "select Count(*) filter (where ";
        var result = Compile($"{prefix}N){window}{Source}");
        var error = AssertCompileError(result, DiagnosticCode.MQ3005_TypeMismatch);

        Assert.Contains("FILTER clause requires a boolean expression", error.Message);
        Assert.Contains("Int32", error.Message);
        Assert.AreEqual(new TextSpan(prefix.Length, 1), error.Span);
    }

    [TestMethod]
    [DataRow("inner join")]
    [DataRow("left join")]
    public void JoinPredicateRequiresBoolean_ReportsTheActualType(string join)
    {
        var prefix = Join + join + Right;
        var result = Compile(prefix + "a.N");
        var error = AssertCompileError(result, DiagnosticCode.MQ3005_TypeMismatch);

        Assert.Contains("JOIN ON clause requires a boolean expression", error.Message);
        Assert.Contains("Int32", error.Message);
        Assert.AreEqual(new TextSpan(prefix.Length + "a.".Length, 1), error.Span);
    }

    [TestMethod]
    [DataRow("select RowNumber()" + OrderedWindow + Source)]
    [DataRow("select Lag(N)" + OrderedWindow + Source)]
    [DataRow("select Count(*)" + Filter + Source)]
    [DataRow("select Count(*)" + Filter + " over ()" + Source)]
    [DataRow(Join + "inner join" + Right + "a.N = b.N")]
    [DataRow(Join + "left join" + Right + "a.N = b.N")]
    [DataRow(Join + "inner join" + Right + "a.N = (select Count(*)" + Source + ")")]
    [DataRow("select RowNumber() over (order by a.N) from values { (N: 1) } a left join" + Right + "a.N = b.N")]
    public void ValidPredicates_Compile(string query)
    {
        var result = Compile(query);

        Assert.IsTrue(result.Succeeded, string.Join(" | ", result.Diagnostics));
        using var compiled = result.CompiledQuery;
        Assert.IsEmpty(result.Diagnostics);
    }

    private static Diagnostic AssertCompileError(BuildResult result, DiagnosticCode code)
    {
        Assert.IsFalse(result.Succeeded);
        var error = result.Errors.Single();
        Assert.AreEqual(code, error.Code, error.ToDetailedString());
        Assert.AreEqual(DiagnosticSeverity.Error, error.Severity);
        Assert.AreEqual(DiagnosticPhase.Bind, error.Phase);
        Assert.AreEqual(DiagnosticSourceKind.Query, error.SourceKind);
        return error;
    }

    private static BuildResult Compile(string query) =>
        InstanceCreator.CompileWithDiagnostics(
            query,
            nameof(FilterCompilationDiagnosticTests),
            new SystemSchemaProvider(),
            new TestsLoggerResolver()
        );
}
