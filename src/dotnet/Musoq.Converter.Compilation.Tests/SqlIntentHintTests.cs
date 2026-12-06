using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter.Tests.Components;
using Musoq.Converter.Tests.Schema;
using Musoq.Evaluator;
using Musoq.Parser.Diagnostics;

namespace Musoq.Converter.Tests;

[TestClass]
public sealed class SqlIntentHintTests
{
    private const string Rows = " from values { (N: 1), (N: 2) } a";
    private const string LeftJoin = Rows + " left join values { (N: 1) } b on a.N = b.N";
    private const string Fanout = Rows + " inner join values { (N: 1, V: 3), (N: 1, V: 4) } b on a.N = b.N";
    private const string Timestamps = "param (T: datetime); select $T from #system.dual() d where ";
    private const string Division = "select 5 / 2 as q" + Rows;

    [TestMethod]
    [DataRow("select Count(*)" + LeftJoin, "countRowsAfterLeftJoin", "Count(*)", "unmatched", "Count(b.N)")]
    [DataRow("select Sum(a.N)" + Fanout, "aggregationAfterJoinFanout", "Sum(a.N)", "more than once", "before joining")]
    [DataRow(
        "select Sum(a.N)" + Fanout + " group by a.N",
        "aggregationAfterJoinFanout",
        "Sum(a.N)",
        "more than once",
        "before joining"
    )]
    [DataRow(
        "select Sum(b.V) from values { (N: 1), (N: 1) } a inner join values { (N: 1, V: 3) } b on a.N = b.N",
        "aggregationAfterJoinFanout",
        "Sum(b.V)",
        "more than once",
        "before joining"
    )]
    [DataRow("select a.N as label, a.N as label" + Rows, "duplicateOutputLabels", "label", "label", "aliases")]
    [DataRow("select a.*, a.N as N" + Rows, "duplicateOutputLabels", "as N", "N", "aliases")]
    [DataRow(
        "with src as (select a.N" + Rows + ") select N, N as N from src",
        "duplicateOutputLabels",
        "N as N",
        "N",
        "aliases"
    )]
    [DataRow("select a.N" + Rows + " take 1", "unorderedTake", "take 1", "ORDER BY", "ORDER BY")]
    [DataRow(
        "select 1 as N from #system.dual() union all select 2 as N from #system.dual() take 1",
        "unorderedTake",
        "take 1",
        "ORDER BY",
        "ORDER BY"
    )]
    [DataRow(Division, "truncatingIntegerDivision", "5 / 2", "remainder", "decimal")]
    [DataRow("select -5 / 2 as q" + Rows, "truncatingIntegerDivision", "-5 / 2", "remainder", "decimal")]
    [DataRow(Timestamps + "$T <= '2026-01-02'", "dateOnlyTimestampEnd", "'2026-01-02'", "midnight", "next day")]
    [DataRow(Timestamps + "'2026-01-02' >= $T", "dateOnlyTimestampEnd", "'2026-01-02'", "midnight", "next day")]
    [DataRow(
        Timestamps + "$T between '2026-01-01' and '2026-01-02'",
        "dateOnlyTimestampEnd",
        "'2026-01-02'",
        "midnight",
        "next day"
    )]
    public void ReportsHintOnlyWhenEnabled(string sql, string rule, string spanPart, string message, string suggestion)
    {
        var defaults = new CompilationOptions();
        var disabled = Compile(sql, defaults);
        using var compiledWithoutHints = disabled.CompiledQuery;
        Assert.IsTrue(disabled.Succeeded, Explain(disabled));
        Assert.IsEmpty(Hints(disabled), Explain(disabled));

        var result = Compile(sql, defaults.WithQueryIntentHints().WithLoopInvariantCodeMotion());
        using var compiledWithHints = result.CompiledQuery;
        Assert.IsTrue(result.Succeeded, Explain(result));
        var hints = Hints(result);
        Assert.HasCount(1, hints, Explain(result));
        var hint = hints.Single();
        Assert.AreEqual(rule, hint.Arguments["rule"]);
        Assert.AreEqual(DiagnosticSeverity.Hint, hint.Severity);
        Assert.AreEqual(DiagnosticPhase.Bind, hint.Phase);
        Assert.AreEqual(DiagnosticSourceKind.Query, hint.SourceKind);
        Assert.IsTrue(hint.Location.IsValid);
        StringAssert.Contains(hint.Message, message);
        StringAssert.Contains(hint.ToDetailedString(), suggestion);
        StringAssert.Contains(sql.Substring(hint.Span.Start, hint.Span.Length), spanPart);
        if (rule == "duplicateOutputLabels")
            Assert.HasCount(1, hint.RelatedLocations);
    }

    [TestMethod]
    [DataRow("select Count(b.N)" + LeftJoin)]
    [DataRow("select Count(*) filter (where b.N is not null)" + LeftJoin)]
    [DataRow("select Count(*)" + LeftJoin + " where b.N is not null")]
    [DataRow("select Count(*)" + LeftJoin + " where b is present")]
    [DataRow("select Sum(b.V)" + Fanout)]
    [DataRow("select Sum(a.N)" + Fanout + " group by b.V")]
    [DataRow("select Sum(distinct a.N)" + Fanout)]
    [DataRow("select Sum(a.N) filter (where b.V > 3)" + Fanout)]
    [DataRow("select a.N as first, a.N as second" + Rows)]
    [DataRow("select a.N" + Rows + " order by a.N take 1")]
    [DataRow("select a.N" + Rows + " take 0")]
    [DataRow("select a.N" + Rows + " take 2")]
    [DataRow("select Count(*)" + Rows + " take 1")]
    [DataRow("select a.N" + Rows + " skip 1 take 1")]
    [DataRow("select 4 / 2 as q" + Rows)]
    [DataRow("select 5.0d / 2 as q" + Rows)]
    [DataRow(Timestamps + "$T >= '2026-01-02'")]
    [DataRow(Timestamps + "$T < '2026-01-02'")]
    [DataRow(Timestamps + "$T <= '2026-01-02T03:04:05'")]
    [DataRow(Timestamps + "$T <= ToDateTime('2026-01-02')")]
    public void LeavesIntentionalSqlWithoutHints(string sql)
    {
        var result = Compile(sql, new CompilationOptions().WithQueryIntentHints());
        using var compiled = result.CompiledQuery;
        Assert.IsTrue(result.Succeeded, Explain(result));
        Assert.IsEmpty(Hints(result), Explain(result));
    }

    [TestMethod]
    public void HintOptInIsAdvisoryAcrossCompilationSurfaces()
    {
        var defaults = new CompilationOptions();
        var enabled = defaults.WithQueryIntentHints();
        var provider = new SystemSchemaProvider();
        var logger = new TestsLoggerResolver();
        const string assembly = nameof(HintOptInIsAdvisoryAcrossCompilationSurfaces);

        var unhinted = InstanceCreator.CompileForInspection(Division, assembly, provider, logger, defaults);
        var hinted = InstanceCreator.CompileForInspection(Division, assembly, provider, logger, enabled);
        Assert.IsEmpty(unhinted.Diagnostics);
        Assert.IsEmpty(hinted.Warnings);
        Assert.AreEqual("truncatingIntegerDivision", hinted.Diagnostics.Single().Arguments["rule"]);
        Assert.AreEqual(unhinted.PhysicalPlanText, hinted.PhysicalPlanText);
        Assert.AreEqual(unhinted.ExecutionPlanText, hinted.ExecutionPlanText);
        Assert.AreEqual(unhinted.GeneratedCSharpCode, hinted.GeneratedCSharpCode);

        var artifactWithoutHints = InstanceCreator.CompileArtifactWithDiagnostics(
            Division,
            assembly,
            provider,
            logger,
            defaults
        );
        var artifactWithHints = InstanceCreator.CompileArtifactWithDiagnostics(
            Division,
            assembly,
            provider,
            logger,
            enabled
        );
        Assert.IsTrue(artifactWithoutHints.Succeeded);
        Assert.IsTrue(artifactWithHints.Succeeded);
        Assert.IsEmpty(artifactWithoutHints.Diagnostics);
        Assert.AreEqual("truncatingIntegerDivision", artifactWithHints.Diagnostics.Single().Arguments["rule"]);
        Assert.AreEqual(
            artifactWithoutHints.Artifact.CompilationOptionsSignature,
            artifactWithHints.Artifact.CompilationOptionsSignature
        );
        Assert.AreEqual(
            CompilationOptionsFingerprint.Compute(defaults),
            CompilationOptionsFingerprint.Compute(enabled)
        );

        var analyzed = new QueryAnalyzer(provider, compilationOptions: enabled).Analyze(Division);
        Assert.IsTrue(analyzed.IsSuccess);
        Assert.IsEmpty(analyzed.Warnings);
        Assert.AreEqual(hinted.Diagnostics.Single().Span, analyzed.Diagnostics.Single().Span);
        Assert.AreEqual("truncatingIntegerDivision", analyzed.Diagnostics.Single().Arguments["rule"]);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void CacheHitsUseTheCurrentHintOption(bool warmWithHints)
    {
        var provider = new GeneratedCompilationDiagnosticTests.CacheableDiagnosticSchemaProvider();
        var logger = new TestsLoggerResolver();
        var query = $"select 5 / 2 as V{Guid.NewGuid():N} from #diagnostic.dual()";
        var defaults = new CompilationOptions();
        var warm = InstanceCreator.CompileWithDiagnostics(
            query,
            "HintCacheWarm",
            provider,
            logger,
            defaults.WithQueryIntentHints(warmWithHints)
        );
        using var warmed = warm.CompiledQuery;
        Assert.IsTrue(warm.Succeeded, Explain(warm));
        Assert.IsNotNull(warm.BuildItems!.FinalizationResult);
        Assert.HasCount(warmWithHints ? 1 : 0, Hints(warm));

        foreach (var replay in new[] { query, "/* replay */ " + query })
        {
            var result = InstanceCreator.CompileWithDiagnostics(
                replay,
                "HintCacheReplay",
                provider,
                logger,
                defaults.WithQueryIntentHints().WithQueryIntentHints(!warmWithHints)
            );
            using var compiled = result.CompiledQuery;
            Assert.IsTrue(result.Succeeded, Explain(result));
            Assert.IsNull(result.BuildItems!.FinalizationResult, "The cached artifact should skip finalization.");
            Assert.IsEmpty(result.Warnings);
            Assert.HasCount(warmWithHints ? 0 : 1, Hints(result));
            if (!warmWithHints)
            {
                var envelope = result.ToAllEnvelopes().Single();
                Assert.AreEqual(DiagnosticSeverity.Hint, envelope.Severity);
                Assert.AreEqual("truncatingIntegerDivision", envelope.Arguments["rule"]);
                Assert.AreEqual(replay.IndexOf("5 / 2", StringComparison.Ordinal), envelope.Offset);
            }
        }
    }

    private static Diagnostic[] Hints(BuildResult result) =>
        result.Diagnostics.Where(diagnostic => diagnostic.Code == DiagnosticCode.MQ5101_QueryIntentHint).ToArray();

    private static BuildResult Compile(string sql, CompilationOptions options) =>
        InstanceCreator.CompileWithDiagnostics(
            sql,
            nameof(SqlIntentHintTests),
            new SystemSchemaProvider(),
            new TestsLoggerResolver(),
            options
        );

    private static string Explain(BuildResult result) =>
        string.Join(Environment.NewLine, result.Diagnostics.Select(diagnostic => diagnostic.ToDetailedString()));
}
