using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter.Tests.Components;
using Musoq.Converter.Tests.Schema;
using Musoq.Parser;
using Musoq.Parser.Diagnostics;

namespace Musoq.Converter.Tests;

[TestClass]
public sealed class WindowFrameCompilationDiagnosticTests
{
    [TestMethod]
    [DataRow("between -1 preceding and 1 following", "-1")]
    [DataRow("between 1 preceding and -1 following", "-1")]
    [DataRow("-1 preceding", "-1")]
    [DataRow("between - 1 preceding and 1 following", "- 1")]
    public void NegativeFrameOffset_ReportsTheSignedOffset(string frame, string offset)
    {
        var query = $"select Count(*) over (order by K rows {frame}) from values {{ (K: 1) }} r";
        var result = Compile(query, nameof(NegativeFrameOffset_ReportsTheSignedOffset));

        Assert.IsFalse(result.Succeeded);
        var error = result.Errors.Single();
        Assert.AreEqual(DiagnosticCode.MQ2001_UnexpectedToken, error.Code, error.ToDetailedString());
        Assert.AreEqual(DiagnosticSeverity.Error, error.Severity);
        Assert.AreEqual(DiagnosticPhase.Parse, error.Phase);
        Assert.AreEqual(DiagnosticSourceKind.Query, error.SourceKind);
        Assert.Contains("Window frame offsets must be non-negative integers", error.Message);
        Assert.AreEqual(new TextSpan(query.IndexOf(offset, StringComparison.Ordinal), offset.Length), error.Span);
    }

    [TestMethod]
    [DataRow("rows", "1 preceding", "2 preceding")]
    [DataRow("rows", "2 following", "1 following")]
    [DataRow("range", "1 preceding", "2 preceding")]
    [DataRow("range", "2 following", "1 following")]
    [DataRow("rows", "current row", "1 preceding")]
    public void ReversedFrameOffsets_ReportBothBounds(string kind, string start, string end)
    {
        var specification = $"(order by K {kind} between {start} and {end})";
        var query = $"select Count(*) over {specification} from values {{ (K: 1) }} r";
        var result = Compile(query, nameof(ReversedFrameOffsets_ReportBothBounds));

        Assert.IsFalse(result.Succeeded);
        var error = result.Errors.Single();
        Assert.AreEqual(DiagnosticCode.MQ3053_InvalidWindowFrameBounds, error.Code, error.ToDetailedString());
        Assert.AreEqual(DiagnosticSeverity.Error, error.Severity);
        Assert.AreEqual(DiagnosticPhase.Bind, error.Phase);
        Assert.AreEqual(DiagnosticSourceKind.Query, error.SourceKind);
        Assert.Contains($"start bound '{start}'", error.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Contains($"end bound '{end}'", error.Message, StringComparison.OrdinalIgnoreCase);
        Assert.AreEqual(
            new TextSpan(query.IndexOf(specification, StringComparison.Ordinal), specification.Length),
            error.Span
        );
    }

    [TestMethod]
    [DataRow("rows", "2 preceding", "1 preceding")]
    [DataRow("rows", "1 following", "2 following")]
    [DataRow("rows", "current row", "0 preceding")]
    [DataRow("rows", "0 following", "current row")]
    [DataRow("range", "2 preceding", "1 preceding")]
    [DataRow("range", "0 following", "0 preceding")]
    public void OrderedOrEqualFrameOffsets_Compile(string kind, string start, string end)
    {
        var query = $"select Count(*) over (order by K {kind} between {start} and {end}) from values {{ (K: 1) }} r";
        var result = Compile(query, nameof(OrderedOrEqualFrameOffsets_Compile));

        Assert.IsTrue(result.Succeeded, string.Join(" | ", result.Diagnostics));
        using var compiled = result.CompiledQuery;
        Assert.IsEmpty(result.Diagnostics);
    }

    private static BuildResult Compile(string query, string testName) =>
        InstanceCreator.CompileWithDiagnostics(query, testName, new SystemSchemaProvider(), new TestsLoggerResolver());

    [TestMethod]
    [DataRow("RowNumber()")]
    [DataRow("Lag(1)")]
    public void NamedWindowWithoutOrder_ReportsItsDefinition(string call)
    {
        var query = $"select {call} over w from #system.dual() window w as ()";

        var compilation = InstanceCreator.CompileWithDiagnostics(
            query,
            nameof(NamedWindowWithoutOrder_ReportsItsDefinition),
            new SystemSchemaProvider(),
            new TestsLoggerResolver()
        );

        Assert.IsFalse(compilation.Succeeded, string.Join(" | ", compilation.Diagnostics));
        var diagnostic = compilation.Errors.Single();
        Assert.AreEqual(DiagnosticCode.MQ3099_WindowOrderByRequired, diagnostic.Code, diagnostic.ToDetailedString());
        Assert.AreEqual(DiagnosticSeverity.Error, diagnostic.Severity);
        Assert.AreEqual(DiagnosticPhase.Bind, diagnostic.Phase);
        Assert.AreEqual(DiagnosticSourceKind.Query, diagnostic.SourceKind);
        Assert.AreEqual(
            $"Window function '{call[..call.IndexOf('(')]}' requires ORDER BY inside its OVER specification.",
            diagnostic.Message
        );
        Assert.AreEqual(new TextSpan(query.Length - 2, 2), diagnostic.Span);
    }

    [TestMethod]
    [DataRow("select RowNumber() over w from #system.dual() window w as (order by Dummy)")]
    [DataRow("select Lag(1) over w from #system.dual() window w as (order by Dummy)")]
    [DataRow("select Count(*) over w from #system.dual() window w as ()")]
    public void ValidNamedWindow_Compiles(string query)
    {
        var compilation = InstanceCreator.CompileWithDiagnostics(
            query,
            nameof(ValidNamedWindow_Compiles),
            new SystemSchemaProvider(),
            new TestsLoggerResolver()
        );

        Assert.IsTrue(compilation.Succeeded, string.Join(" | ", compilation.Diagnostics));
        using var compiled = compilation.CompiledQuery;
        Assert.IsEmpty(compilation.Errors);
    }

    [TestMethod]
    [DataRow("select Count(*) over (rows between current row and) from #system.dual()")]
    [DataRow("select Count(*) over (rows between current row and /* OFFSET 1 */) from #system.dual()")]
    [DataRow("select Count(*) over (order by ' OFFSET 1 ' rows between current row and) from #system.dual()")]
    public void MissingEndBound_ReportsWindowFrameGuidanceAtTheClosingParenthesis(string query)
    {
        var compilation = InstanceCreator.CompileWithDiagnostics(
            query,
            nameof(MissingEndBound_ReportsWindowFrameGuidanceAtTheClosingParenthesis),
            new SystemSchemaProvider(),
            new TestsLoggerResolver()
        );

        Assert.IsFalse(compilation.Succeeded);
        var diagnostic = compilation.Errors.Single();
        Assert.AreEqual(DiagnosticCode.MQ2001_UnexpectedToken, diagnostic.Code, diagnostic.ToDetailedString());
        Assert.AreEqual(DiagnosticSeverity.Error, diagnostic.Severity);
        Assert.AreEqual(DiagnosticPhase.Parse, diagnostic.Phase);
        Assert.AreEqual(DiagnosticSourceKind.Query, diagnostic.SourceKind);
        Assert.AreEqual(new TextSpan(query.IndexOf(") from", StringComparison.Ordinal), 1), diagnostic.Span);
        Assert.AreEqual(
            "Expected window frame bound (UNBOUNDED PRECEDING/FOLLOWING, CURRENT ROW, or N PRECEDING/FOLLOWING).",
            diagnostic.Message
        );
    }

    [TestMethod]
    [DataRow("select Count(*) over (rows between current row and current row) from #system.dual()")]
    [DataRow("select Count(*) over (rows between current row and /* OFFSET 1 */ current row) from #system.dual()")]
    [DataRow(
        "select Count(*) over (order by ' OFFSET 1 ' rows between current row and current row) from #system.dual()"
    )]
    public void CompleteRowsFrame_Compiles(string query)
    {
        var compilation = InstanceCreator.CompileWithDiagnostics(
            query,
            nameof(CompleteRowsFrame_Compiles),
            new SystemSchemaProvider(),
            new TestsLoggerResolver()
        );

        Assert.IsTrue(compilation.Succeeded, string.Join(" | ", compilation.Diagnostics));
        using var compiled = compilation.CompiledQuery;
        Assert.IsEmpty(compilation.Errors);
    }

    [TestMethod]
    [DataRow(
        "order by Dummy groups between current row and current row",
        "groups",
        "GROUPS window frames are not supported. Use ROWS or RANGE."
    )]
    [DataRow(
        "order by Dummy rows current row exclude current row",
        "exclude",
        "Window frame EXCLUDE is not supported."
    )]
    public void UnsupportedWindowFrameSyntax_IsReportedAtItsKeyword(
        string specification,
        string keyword,
        string message
    )
    {
        var query = $"select Count(*) over ({specification}) from #system.dual()";
        var compilation = InstanceCreator.CompileWithDiagnostics(
            query,
            nameof(UnsupportedWindowFrameSyntax_IsReportedAtItsKeyword),
            new SystemSchemaProvider(),
            new TestsLoggerResolver()
        );

        Assert.IsFalse(compilation.Succeeded);
        var error = compilation.Errors.Single();
        Assert.AreEqual(DiagnosticCode.MQ2030_UnsupportedSyntax, error.Code, error.ToDetailedString());
        Assert.AreEqual(DiagnosticSeverity.Error, error.Severity);
        Assert.AreEqual(DiagnosticPhase.Parse, error.Phase);
        Assert.AreEqual(DiagnosticSourceKind.Query, error.SourceKind);
        Assert.AreEqual(message, error.Message);
        Assert.AreEqual(new TextSpan(query.IndexOf(keyword, StringComparison.Ordinal), keyword.Length), error.Span);
    }

    [TestMethod]
    [DataRow("groups")]
    [DataRow("exclude")]
    public void WindowFrameWordsAsColumns_CompileWithoutUnsupportedSyntax(string name)
    {
        var query = $"select Count(*) over (order by {name}) from values {{ ({name}: 1) }} v";
        var compilation = InstanceCreator.CompileWithDiagnostics(
            query,
            nameof(WindowFrameWordsAsColumns_CompileWithoutUnsupportedSyntax),
            new SystemSchemaProvider(),
            new TestsLoggerResolver()
        );

        Assert.IsTrue(compilation.Succeeded, string.Join(" | ", compilation.Diagnostics));
        using var compiled = compilation.CompiledQuery;
        Assert.IsEmpty(compilation.Errors);
    }

    [TestMethod]
    [DataRow("order by Dummy, rows current row", "Window ORDER BY")]
    [DataRow("partition by Dummy, order by Dummy", "Window PARTITION BY")]
    public void WindowSortOrPartitionList_TrailingCommaPointsAtTheComma(string specification, string clause)
    {
        var query = $"select Count(*) over ({specification}) from #system.dual()";
        var compilation = InstanceCreator.CompileWithDiagnostics(
            query,
            nameof(WindowSortOrPartitionList_TrailingCommaPointsAtTheComma),
            new SystemSchemaProvider(),
            new TestsLoggerResolver()
        );

        Assert.IsFalse(compilation.Succeeded);
        var error = compilation.Errors.Single();
        Assert.AreEqual(DiagnosticCode.MQ2014_TrailingComma, error.Code, error.ToDetailedString());
        Assert.AreEqual(DiagnosticSeverity.Error, error.Severity);
        Assert.AreEqual(DiagnosticPhase.Parse, error.Phase);
        Assert.AreEqual(DiagnosticSourceKind.Query, error.SourceKind);
        Assert.Contains(clause, error.Message);
        Assert.Contains("trailing comma", error.Message);
        Assert.AreEqual(new TextSpan(query.IndexOf(','), 1), error.Span);
    }

    [TestMethod]
    [DataRow("order by Dummy rows current row")]
    [DataRow("partition by Dummy order by Dummy")]
    public void CompleteWindowSortOrPartitionList_Compiles(string specification)
    {
        var query = $"select Count(*) over ({specification}) from #system.dual()";
        var compilation = InstanceCreator.CompileWithDiagnostics(
            query,
            nameof(CompleteWindowSortOrPartitionList_Compiles),
            new SystemSchemaProvider(),
            new TestsLoggerResolver()
        );

        Assert.IsTrue(compilation.Succeeded, string.Join(" | ", compilation.Diagnostics));
        using var compiled = compilation.CompiledQuery;
        Assert.IsEmpty(compilation.Errors);
    }

    [TestMethod]
    [DataRow("order by X, rows")]
    [DataRow("partition by X, rows")]
    [DataRow("order by X, range")]
    [DataRow("partition by X, range")]
    public void ContextualWindowFrameWord_CanBeAColumnAfterAComma(string specification)
    {
        var query = $"select Count(*) over ({specification}) from values {{ (X: 1, rows: 1, range: 1) }} v";
        var compilation = InstanceCreator.CompileWithDiagnostics(
            query,
            nameof(ContextualWindowFrameWord_CanBeAColumnAfterAComma),
            new SystemSchemaProvider(),
            new TestsLoggerResolver()
        );

        Assert.IsTrue(compilation.Succeeded, string.Join(" | ", compilation.Diagnostics));
        using var compiled = compilation.CompiledQuery;
        Assert.IsEmpty(compilation.Errors);
    }
}
