using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter.Tests.Components;
using Musoq.Converter.Tests.Schema;
using Musoq.Parser;
using Musoq.Parser.Diagnostics;

namespace Musoq.Converter.Tests;

[TestClass]
public sealed class GroupedCompilationDiagnosticTests
{
    [TestMethod]
    [DataRow("Count(*) + V", "K")]
    [DataRow("V::string", "K")]
    public void UngroupedColumn_ReportsTheOffendingReference(string projection, string groupBy)
    {
        var query = $"select {projection} from values {{ (K: 1, V: 2) }} a group by {groupBy}";
        var result = InstanceCreator.CompileWithDiagnostics(
            query,
            nameof(UngroupedColumn_ReportsTheOffendingReference),
            new SystemSchemaProvider(),
            new TestsLoggerResolver()
        );

        Assert.IsFalse(result.Succeeded, string.Join(" | ", result.Diagnostics));
        var error = result.Errors.Single();
        Assert.AreEqual(DiagnosticCode.MQ3012_NonAggregateInSelect, error.Code, error.ToDetailedString());
        Assert.AreEqual(DiagnosticSeverity.Error, error.Severity);
        Assert.AreEqual(DiagnosticPhase.Bind, error.Phase);
        Assert.AreEqual(DiagnosticSourceKind.Query, error.SourceKind);
        Assert.Contains("Column 'V'", error.Message);
        Assert.Contains("GROUP BY", error.Message);
        Assert.AreEqual(new TextSpan(query.IndexOf('V', StringComparison.Ordinal), 1), error.Span);
    }

    [TestMethod]
    [DataRow("Count(*) + K", "K")]
    [DataRow("K::string", "K")]
    [DataRow("Sum(V) + K", "K")]
    [DataRow("K + V", "K + V")]
    [DataRow("V", "K + V")]
    public void GroupedOrAggregatedColumns_Compile(string projection, string groupBy)
    {
        var result = InstanceCreator.CompileWithDiagnostics(
            $"select {projection} from values {{ (K: 1, V: 2) }} a group by {groupBy}",
            nameof(GroupedOrAggregatedColumns_Compile),
            new SystemSchemaProvider(),
            new TestsLoggerResolver()
        );

        Assert.IsTrue(result.Succeeded, string.Join(" | ", result.Diagnostics));
        using var compiled = result.CompiledQuery;
        Assert.IsEmpty(result.Diagnostics);
    }
}
