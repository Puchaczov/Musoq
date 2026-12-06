using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter.Tests.Components;
using Musoq.Converter.Tests.Schema;
using Musoq.Parser;
using Musoq.Parser.Diagnostics;

namespace Musoq.Converter.Tests;

[TestClass]
public sealed class TemporalCompilationDiagnosticTests
{
    [TestMethod]
    [DataRow("datetime", "'01/02/2026 invalid'", DiagnosticCode.MQ5025_ImpossibleImplicitConversion)]
    [DataRow("datetimeoffset", "'01/02/2026 invalid'", DiagnosticCode.MQ5025_ImpossibleImplicitConversion)]
    [DataRow("datetime", "'01/02/2026'", DiagnosticCode.MQ5003_ImplicitTypeConversion)]
    [DataRow("datetimeoffset", "'01/02/2026'", DiagnosticCode.MQ5003_ImplicitTypeConversion)]
    public void ImplicitTemporalConversion_ReportsTheApplicableWarning(string type, string literal, DiagnosticCode code)
    {
        var (query, result) = Compile(type, literal);

        Assert.IsTrue(result.Succeeded, string.Join(" | ", result.Diagnostics));
        using var compiled = result.CompiledQuery;
        Assert.HasCount(1, result.Warnings, string.Join(" | ", result.Diagnostics));
        var warning = result.Warnings.Single();
        Assert.AreEqual(code, warning.Code, warning.ToDetailedString());
        Assert.AreEqual(DiagnosticSeverity.Warning, warning.Severity);
        Assert.AreEqual(DiagnosticPhase.Bind, warning.Phase);
        Assert.AreEqual(DiagnosticSourceKind.Query, warning.SourceKind);
        Assert.Contains(type, warning.Message, StringComparison.OrdinalIgnoreCase);
        Assert.AreEqual(new TextSpan(query.IndexOf(literal, StringComparison.Ordinal), literal.Length), warning.Span);
    }

    [TestMethod]
    [DataRow("datetime", "'2026-01-02'")]
    [DataRow("datetimeoffset", "'2026-01-02'")]
    [DataRow("datetime", "'02/02/2026'")]
    [DataRow("datetimeoffset", "'02/02/2026'")]
    public void ImplicitTemporalConversion_WithUnambiguousDateCompilesQuietly(string type, string literal)
    {
        var (_, result) = Compile(type, literal);

        Assert.IsTrue(result.Succeeded, string.Join(" | ", result.Diagnostics));
        using var compiled = result.CompiledQuery;
        Assert.IsEmpty(result.Diagnostics, string.Join(" | ", result.Diagnostics));
    }

    private static (string Query, BuildResult Result) Compile(string type, string literal)
    {
        var query = $"param (moment: {type}); select 1 from #system.dual() where $moment = {literal}";
        var result = InstanceCreator.CompileWithDiagnostics(
            query,
            nameof(TemporalCompilationDiagnosticTests),
            new SystemSchemaProvider(),
            new TestsLoggerResolver()
        );
        return (query, result);
    }
}
