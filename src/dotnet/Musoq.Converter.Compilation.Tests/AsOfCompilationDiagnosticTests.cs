using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter.Tests.Components;
using Musoq.Parser;
using Musoq.Parser.Diagnostics;
using Musoq.Schema.DataSources;
using Musoq.Tests.Common.Schema;

namespace Musoq.Converter.Tests;

[TestClass]
public sealed class AsOfCompilationDiagnosticTests
{
    private const string Join = "select a.N from #positional.all() a asof join #positional.all() b";
    private const string Inequality = " on a.N >= b.N";
    private const string TieBreak = Join + Inequality + " tie break by ";

    [TestMethod]
    [DataRow("a.N", DiagnosticCode.MQ3119_AsOfJoinTieBreakRequiresRightSide, "right-side", "right-side")]
    [DataRow("b.Items", DiagnosticCode.MQ3120_AsOfJoinTieBreakNotOrderable, "Int32[]", "orderable")]
    public void InvalidTieBreak_ExplainsItsOwnConstraint(
        string expression,
        DiagnosticCode code,
        string problem,
        string guidance
    )
    {
        var query = TieBreak + expression;
        var error = AssertCompileError(query, code);

        Assert.Contains("TIE BREAK BY", error.Message);
        Assert.Contains(problem, error.Message);
        Assert.AreEqual(new TextSpan(TieBreak.Length, expression.Length), error.Span);
        var envelope = MusoqErrorEnvelope.FromDiagnostic(error, query);
        Assert.Contains("TIE BREAK BY", envelope.Explanation ?? string.Empty);
        Assert.IsTrue(envelope.SuggestedFixes.Any(fix => fix.Contains(guidance, StringComparison.Ordinal)));
    }

    [TestMethod]
    [DataRow("Count(b.N)", DiagnosticCode.MQ3011_AggregateNotAllowed, "Count")]
    [DataRow(
        "RowNumber() over (order by b.N)",
        DiagnosticCode.MQ3101_WindowFunctionInFilter,
        "RowNumber() over (order by b.N)"
    )]
    public void SameLevelAggregateOrWindowInTieBreak_ReportsItsPlacement(
        string expression,
        DiagnosticCode code,
        string diagnosticText
    )
    {
        var error = AssertCompileError(TieBreak + expression, code);

        Assert.Contains("TIE BREAK BY", error.Message);
        Assert.Contains("before joining", error.Message);
        Assert.AreEqual(new TextSpan(TieBreak.Length, diagnosticText.Length), error.Span);
    }

    [TestMethod]
    [DataRow("a.N <> b.N", "N <> b.N")]
    [DataRow("b.N is not null", "N is not null")]
    public void UnsupportedOnConjunct_ReportsItsSourceExpression(string expression, string diagnosticText)
    {
        const string prefix = Join + Inequality + " and ";
        var query = prefix + expression;
        var error = AssertCompileError(query, DiagnosticCode.MQ3121_AsOfJoinUnsupportedOnCondition);

        Assert.Contains("ASOF JOIN ON", error.Message);
        Assert.Contains("equality", error.Message);
        Assert.AreEqual(
            new TextSpan(query.LastIndexOf(diagnosticText, StringComparison.Ordinal), diagnosticText.Length),
            error.Span
        );
    }

    [TestMethod]
    [DataRow(" on a.N >= b.N and a.G = a.N", "G = a.N")]
    [DataRow(" on a.N + b.N >= b.N", "N + b.N >= b.N")]
    public void OnComparisonRequiresOperandsFromOppositeSides(string onClause, string diagnosticText)
    {
        var query = Join + onClause;
        var error = AssertCompileError(query, DiagnosticCode.MQ3122_AsOfJoinComparisonRequiresOppositeSides);

        Assert.Contains("ASOF JOIN ON", error.Message);
        Assert.Contains("one operand from each side", error.Message);
        Assert.AreEqual(
            new TextSpan(query.LastIndexOf(diagnosticText, StringComparison.Ordinal), diagnosticText.Length),
            error.Span
        );
    }

    [TestMethod]
    [DataRow(TieBreak + "b.N")]
    [DataRow(TieBreak + "b.N + 1")]
    [DataRow(Join + Inequality + " and a.G = b.G")]
    [DataRow(Join + " on b.N <= a.N and b.G = a.G")]
    public void SupportedTieBreakAndPartitionKey_Compile(string query)
    {
        var result = Compile(query);

        Assert.IsTrue(result.Succeeded, string.Join(" | ", result.Diagnostics));
        using var compiled = result.CompiledQuery;
        Assert.IsEmpty(result.Diagnostics);
    }

    [TestMethod]
    [DataRow("select N, Count(*) as KeyValue from #positional.all() group by N")]
    [DataRow("select N, RowNumber() over (order by N) as KeyValue from #positional.all()")]
    public void TieBreakCanUseAnAggregateOrWindowValueFromAnEarlierQuery(string rightQuery)
    {
        var result = Compile(
            $"with rhs as ({rightQuery}) select a.N from #positional.all() a asof join rhs b on a.N >= b.N tie break by b.KeyValue"
        );

        Assert.IsTrue(result.Succeeded, string.Join(" | ", result.Diagnostics));
        using var compiled = result.CompiledQuery;
        Assert.IsEmpty(result.Diagnostics);
    }

    private static Diagnostic AssertCompileError(string query, DiagnosticCode code)
    {
        var result = Compile(query);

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
            nameof(AsOfCompilationDiagnosticTests),
            new PositionalRowsSchemaProvider(
                [
                    new SchemaColumn("N", 0, typeof(int)),
                    new SchemaColumn("G", 1, typeof(int)),
                    new SchemaColumn("Items", 2, typeof(int[])),
                ],
                []
            ),
            new TestsLoggerResolver()
        );
}
