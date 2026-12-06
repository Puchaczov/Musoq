using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter.Tests.Components;
using Musoq.Converter.Tests.Schema;
using Musoq.Parser.Diagnostics;

namespace Musoq.Converter.Tests;

[TestClass]
public sealed class ActionableSqlWarningsTests
{
    private const string Rows = " from values { (N: 1), (N: 2) } a";
    private const string NullableRows = " from values { (N: 1), (N: null) } a";
    private const string Join = Rows + " inner join values { (N: 1), (N: 2) } b on ";
    private const string AsOf = Rows + " asof join values { (N: 1, Label: 'first'), (N: 1, Label: 'second') } b on ";
    private const string PartitionedAsOf =
        "select a.N, b.Label from values { (P: 'p', N: 5) } a asof left join values ";
    private const string Set = "select 1 as N from #system.dual() union all select 2 as N from #system.dual()";

    [TestMethod]
    [DataRow("select a.N" + Rows + " where a.N is not null", 5010, "is not null", "non-nullable")]
    [DataRow("select a.N" + NullableRows + " where a.N is null or a.N is not null", 5010, "or", "NULL")]
    [DataRow("select a.N" + NullableRows + " where a.N is not null and a.N is null", 5011, "and", "NULL")]
    [DataRow("select a.N" + Rows + " where a.N > 0 and a.N < 1", 5011, "and", "integral")]
    [DataRow("select a.N" + Rows + " where a.N < 1 and a.N > 0", 5011, "and", "integral")]
    [DataRow("select a.N" + Rows + " where a.N > 2147483647L", 5011, "2147483647L", "range")]
    [DataRow("select a.N" + Rows + " where a.N between 9 and 2", 5011, "between", "bounds")]
    [DataRow("select a.N" + Rows + " where a.N in (1, 2) and a.N = 3", 5011, "and", "membership")]
    [DataRow("select a.N" + Rows + " where false and a.N = 1", 5011, "false", "WHERE")]
    [DataRow("select a.N" + Rows + " where a.N = 1 or true", 5010, "true", "WHERE")]
    [DataRow("select a.N" + Rows + " where a.N = 1 and false", 5011, "false", "WHERE")]
    [DataRow("select a.N" + NullableRows + " where true or a.N = 1", 5010, "true", "WHERE")]
    [DataRow("select Count(*) filter (where false and a.N = 1)" + Rows, 5011, "false", "aggregate")]
    [DataRow("select a.N" + Rows + " group by a.N having true or a.N = 1", 5010, "true", "HAVING")]
    [DataRow(
        "select a.N, RowNumber() over (order by a.N) as rn" + Rows + " qualify rn = 1 and false",
        5011,
        "false",
        "QUALIFY"
    )]
    [DataRow("select a.N" + Join + "a.N = b.N and false", 5011, "false", "no row pairs")]
    [DataRow("select a.N, b.N" + Join + "a.N > 0", 5028, "> 0", "b")]
    [DataRow("select a.N, b.N" + Join + "a.N = b.N or a.N > 0", 5028, "> 0", "b")]
    [DataRow("select a.N, b.N" + Join + "b.N > 0 or a.N = b.N", 5028, "> 0", "a")]
    [DataRow("select a.N, b.N" + Join + "true", 5010, "true", "every row pair")]
    [DataRow("select a.N, b.N" + Join + "a.N > 0 or true", 5010, "true", "every row pair")]
    [DataRow("select a.N, b.N" + Rows + " left join values { (N: 1) } b on true", 5010, "true", "every row pair")]
    [DataRow("select a.N" + Rows + " order by 'constant' take 1", 5029, "'constant'", "encounter order")]
    [DataRow("select a.N" + Rows + " order by a.N * 0 skip 1", 5029, "* 0", "encounter order")]
    [DataRow(
        "select a.N, RowNumber() over (order by 'constant') as rn" + Rows + " qualify rn = 1",
        5029,
        "'constant'",
        "encounter order"
    )]
    [DataRow(
        "select a.N, RowNumber() over w as rn" + Rows + " window w as (order by 'constant')",
        5029,
        "over w",
        "encounter order"
    )]
    [DataRow(
        "let sortKey: string = 'same'; select a.N" + Rows + " order by $sortKey take 1",
        5029,
        "$sortKey",
        "encounter order"
    )]
    [DataRow(Set + " order by 'constant' take 1", 5029, "'constant'", "encounter order")]
    [DataRow("select a.N, b.Label" + AsOf + "a.N >= b.N", 5029, ">=", "nearest")]
    [DataRow("select a.N, b.Label" + AsOf + "b.N < a.N", 5029, "<", "nearest")]
    [DataRow(
        PartitionedAsOf
            + "{ (P: 'p', N: 3, Label: 'a'), (P: 'p', N: 3, Label: 'b'), (P: 'q', N: 5, Label: 'c') } b on a.P = b.P and a.N >= b.N",
        5029,
        ">=",
        "nearest"
    )]
    [DataRow("select case when a.N > 0 then 1 when a.N > 1 then 2 else 3 end" + Rows, 5008, "> 1", "earlier")]
    public void ReportsProvenWarning(string sql, int code, string spanPart, string messagePart)
    {
        var result = Compile(sql);
        using var compiled = result.CompiledQuery;

        Assert.IsTrue(result.Succeeded, Explain(result));
        Assert.HasCount(1, result.Diagnostics, Explain(result));
        var diagnostic = result.Warnings.Single();
        Assert.AreEqual(code, (int)diagnostic.Code, Explain(result));
        Assert.AreEqual(DiagnosticSeverity.Warning, diagnostic.Severity);
        Assert.AreEqual(DiagnosticPhase.Bind, diagnostic.Phase);
        Assert.AreEqual(DiagnosticSourceKind.Query, diagnostic.SourceKind);
        StringAssert.Contains(diagnostic.Message, messagePart);
        Assert.IsTrue(diagnostic.Location.IsValid, Explain(result));
        StringAssert.Contains(sql.Substring(diagnostic.Span.Start, diagnostic.Span.Length), spanPart);
    }

    [TestMethod]
    [DataRow("select a.N" + NullableRows + " where a.N is not null")]
    [DataRow("select a.N" + NullableRows + " where a.N = 1 or a.N <> 1")]
    [DataRow("select a.N" + Rows + " where a.N between 1 and 2")]
    [DataRow("select a.N" + Rows + " where a.N > 0 and a.N < 2")]
    [DataRow("select a.N" + Rows + " where a.N <> 1 and a.N = 2")]
    [DataRow("select a.N" + Rows + " where a.N in (1, 2) and a.N = 2")]
    [DataRow("select a.N" + Join + "a.N > 0 and (a.N = b.N or a.N < b.N)")]
    [DataRow("select a.N" + Join + "a.N = b.N and (a.N > 0 or b.N > 0)")]
    [DataRow("select a.N" + Join + "a.N = b.N or (a.N > 0 and false)")]
    [DataRow("select a.N" + Rows + " order by 'constant', a.N take 1")]
    [DataRow("select a.N" + Rows + " order by 'constant' take 0")]
    [DataRow("select a.N" + Rows + " order by 'constant' take 2")]
    [DataRow(
        "select a.N from values { (N: 1) } a union all select b.N from values { (N: 2) } b order by 'constant' take 2"
    )]
    [DataRow("select a.N" + Rows + " order by 'constant' skip 2")]
    [DataRow("select a.N" + Rows + " order by 'constant'")]
    [DataRow("select a.N" + NullableRows + " order by a.N * 0 take 1")]
    [DataRow("select a.N from values { (N: 1) } a order by 'constant' take 1")]
    [DataRow("select RowNumber() over (order by 'constant') from values { (N: 1) } a")]
    [DataRow("select RowNumber() over (partition by a.N order by 'constant')" + Rows)]
    [DataRow("select a.N, b.Label" + AsOf + "a.N >= b.N tie break by b.Label")]
    [DataRow("select a.N, b.Label" + AsOf + "a.N < b.N")]
    [DataRow(
        PartitionedAsOf
            + "{ (P: 'p', N: 3, Label: 'a'), (P: 'p', N: 3, Label: 'b'), (P: 'p', N: 4, Label: 'c') } b on a.P = b.P and a.N >= b.N"
    )]
    [DataRow(
        PartitionedAsOf + "{ (P: 'p', N: 3, Label: 'a'), (P: 'q', N: 3, Label: 'b') } b on a.P = b.P and a.N >= b.N"
    )]
    [DataRow(
        PartitionedAsOf
            + "{ (P: 'p', N: null, Label: 'a'), (P: 'p', N: null, Label: 'b'), (P: 'p', N: 3, Label: 'c') } b on a.P = b.P and a.N >= b.N"
    )]
    [DataRow("select case when a.N > 1 then 1 when a.N > 0 then 2 else 3 end" + Rows)]
    public void LeavesPassingControlQuiet(string sql)
    {
        var result = Compile(sql);
        using var compiled = result.CompiledQuery;

        Assert.IsTrue(result.Succeeded, Explain(result));
        Assert.IsEmpty(result.Diagnostics, Explain(result));
    }

    private static BuildResult Compile(string sql) =>
        InstanceCreator.CompileWithDiagnostics(
            sql,
            nameof(ActionableSqlWarningsTests),
            new SystemSchemaProvider(),
            new TestsLoggerResolver()
        );

    private static string Explain(BuildResult result) =>
        string.Join(Environment.NewLine, result.Diagnostics.Select(d => d.ToDetailedString()));
}
