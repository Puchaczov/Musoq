using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter.Tests.Components;
using Musoq.Converter.Tests.Schema;
using Musoq.Parser;
using Musoq.Parser.Diagnostics;

namespace Musoq.Converter.Tests;

[TestClass]
public sealed class QualifyCompilationDiagnosticTests
{
    private const string RankedQuery = "select RowNumber() over (order by Dummy) as rn from #system.dual() qualify ";

    [TestMethod]
    public void MissingQualifyAlias_ReportsOnlyTheUnknownReference()
    {
        const string query = RankedQuery + "rnn = 1";
        var result = Compile(query);

        Assert.IsFalse(result.Succeeded);
        Assert.HasCount(1, result.Errors, string.Join(" | ", result.Errors));
        var error = result.Errors.Single();
        Assert.AreEqual(DiagnosticCode.MQ3001_UnknownColumn, error.Code, error.ToDetailedString());
        Assert.AreEqual(DiagnosticSeverity.Error, error.Severity);
        Assert.AreEqual(DiagnosticPhase.Bind, error.Phase);
        Assert.AreEqual(DiagnosticSourceKind.Query, error.SourceKind);
        Assert.Contains("'rnn'", error.Message);
        Assert.AreEqual(new TextSpan(query.IndexOf("rnn", StringComparison.Ordinal), 3), error.Span);
    }

    [TestMethod]
    public void ExistingWindowAlias_Compiles()
    {
        var result = Compile(RankedQuery + "rn = 1");
        Assert.IsTrue(result.Succeeded, string.Join(" | ", result.Diagnostics));
        using var compiled = result.CompiledQuery;
        Assert.IsEmpty(result.Diagnostics);
    }

    [TestMethod]
    [DataRow("", 1)]
    [DataRow("where Missing = 'x' ", 2)]
    public void WindowFreeQualify_RetainsTheIndependentStructuralError(string precedingWhere, int errorCount)
    {
        const string predicate = "Dummy = 'x'";
        var query = $"select Dummy from #system.dual() {precedingWhere}qualify {predicate}";
        var result = Compile(query);

        Assert.IsFalse(result.Succeeded);
        Assert.HasCount(errorCount, result.Errors, string.Join(" | ", result.Errors));
        var error = result.Errors.Single(static item =>
            item.Code == DiagnosticCode.MQ3050_QualifyRequiresWindowFunction
        );
        Assert.AreEqual(
            new TextSpan(query.LastIndexOf(predicate, StringComparison.Ordinal), predicate.Length),
            error.Span
        );
    }

    private static BuildResult Compile(string query) =>
        InstanceCreator.CompileWithDiagnostics(
            query,
            nameof(QualifyCompilationDiagnosticTests),
            new SystemSchemaProvider(),
            new TestsLoggerResolver()
        );
}
