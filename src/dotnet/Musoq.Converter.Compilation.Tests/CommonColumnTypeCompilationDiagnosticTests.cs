using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter.Tests.Components;
using Musoq.Converter.Tests.Schema;
using Musoq.Parser;
using Musoq.Parser.Diagnostics;

namespace Musoq.Converter.Tests;

[TestClass]
public sealed class CommonColumnTypeCompilationDiagnosticTests
{
    [TestMethod]
    [DataRow("select V from values { (V: 1), (V: 2L), (V: 'bad') } r", "'bad'", "mixes incompatible types")]
    [DataRow(
        "unpivot values { (K: 1) } s on Metric in (1 as First, 2L as Second, 'bad' as Third) using V",
        "'bad'",
        "mixes incompatible types"
    )]
    [DataRow("select V from values { (V: 1ui), (V: 2ul), (V: 3L) } r", "3L", "cannot safely mix ulong")]
    [DataRow(
        "unpivot values { (K: 1) } s on Metric in (1 as First, 2d as Second, 3::double as Third) using V",
        "3::double",
        "cannot mix decimal"
    )]
    public void CommonColumnTypeConflict_PointsAtTheFirstIncompatibleValue(string query, string marker, string message)
    {
        var result = Compile(query);

        Assert.IsFalse(result.Succeeded);
        var error = result.Errors.Single();
        Assert.AreEqual(DiagnosticCode.MQ3055_InvalidValuesSource, error.Code, error.ToDetailedString());
        Assert.AreEqual(DiagnosticSeverity.Error, error.Severity);
        Assert.AreEqual(DiagnosticPhase.Bind, error.Phase);
        Assert.AreEqual(DiagnosticSourceKind.Query, error.SourceKind);
        Assert.Contains("'V'", error.Message);
        Assert.Contains(message, error.Message);
        Assert.AreEqual(new TextSpan(query.IndexOf(marker, StringComparison.Ordinal), marker.Length), error.Span);
    }

    [TestMethod]
    [DataRow("select V from values { (V: 1), (V: 2L) } r")]
    [DataRow("unpivot values { (K: 1) } s on Metric in (1 as First, 2L as Second) using V")]
    [DataRow("select V from values { (V: 1ui), (V: 2ul) } r")]
    [DataRow("unpivot values { (K: 1) } s on Metric in (1 as First, 2d as Second) using V")]
    public void CompatibleNumericColumnValues_Compile(string query)
    {
        var result = Compile(query);

        Assert.IsTrue(result.Succeeded, string.Join(" | ", result.Diagnostics));
        using var compiled = result.CompiledQuery;
        Assert.IsEmpty(result.Diagnostics);
    }

    private static BuildResult Compile(string query) =>
        InstanceCreator.CompileWithDiagnostics(
            query,
            nameof(CommonColumnTypeCompilationDiagnosticTests),
            new SystemSchemaProvider(),
            new TestsLoggerResolver()
        );
}
