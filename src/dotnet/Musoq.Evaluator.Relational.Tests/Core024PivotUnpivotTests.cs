using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Evaluator.Tests.Schema.Basic;
using Musoq.Parser;
using Musoq.Parser.Diagnostics;

namespace Musoq.Evaluator.Tests;

[global::Musoq.Tests.Common.CultureTestClass]
public sealed class Core024PivotUnpivotTests : BasicEntityTestBase
{
    [TestMethod]
    [DataRow("on Label in (s.V) using Value", "")]
    [DataRow("on Label in (s.V) using Value", "where s.V is null or s.V = 'x'")]
    [DataRow("on Label in (0 as Zero) using Number keep s.V as Value", "")]
    [DataRow("on Label in (0 as Zero) using Number keep s.V as Value", "where s.V is null or s.V = 'x'")]
    public void UnpivotShouldKeepItsInputColumnWhenCteConsumersUseDifferentFields(
        string reshape,
        string additionalPredicate
    )
    {
        var sql = $$"""
            with base as (select s.K, s.V from values {(K:1,V:'x'),(K:2,V:null),(K:2,V:null)} s),
                 u as (unpivot base s {{reshape}})
            select u.Value from u
            union all
            select s.K::string as Value from base s {{additionalPredicate}}
            """;

        AssertQueryRows(sql, ["x"], [null], [null], ["1"], ["2"], ["2"]);
    }

    [TestMethod]
    public void UnpivotSetBranchesShouldUseTheirOwnOutputColumns()
    {
        const string sql = """
            unpivot values {(N:1)} v on L in (v.N) using X
            union all
            unpivot values {(M:2)} w on L in (w.M) using Y
            """;
        AssertQueryRows(sql, ["N", 1], ["M", 2]);
    }

    [TestMethod]
    public void UnpivotShouldAllowSourceNamedLikeTheGeneratedOutput()
    {
        AssertQueryRows("unpivot values {(N:1)} __unpivot on L in (__unpivot.N) using X", ["N", 1]);
    }

    [TestMethod]
    public void UnpivotShouldBindUnqualifiedEntryToTheSourceColumn()
    {
        AssertQueryRows("unpivot values {(N:1)} v on L in (N) using X", ["N", 1]);
    }

    [TestMethod]
    public void UnpivotShouldBindUnqualifiedKeepToTheSourceColumn()
    {
        AssertQueryRows("unpivot values {(N:1)} v on L in (v.N) using X keep N", [1, "N", 1]);
    }

    [TestMethod]
    [DataRow("null")]
    [DataRow("v.N")]
    public void UnpivotOnlyNullEntries_ShouldPreserveTheNamedValueColumn(string entry)
    {
        var sql = $"unpivot values {{(I:1,N:null)}} v on Label in ({entry} as A) using Val";
        using var query = CreateAndRunVirtualMachine(sql, CreateSingleSource());
        using var result = query.RunTable(TestContext.CancellationToken);

        Assert.AreEqual("Val", result.Columns.Last().ColumnName);
        TableMaterializationTestHelper.AssertRowsUnordered(result, ["A", null]);
    }

    [TestMethod]
    public void UnpivotOnlyNullEntries_InCte_ShouldSupplyNullToArithmetic()
    {
        const string sql = """
            with u as (unpivot values {(I:1,N:null)} v on Label in (null as A) using Val)
            select u.Val+1 as M from u
            """;
        using var query = CreateAndRunVirtualMachine(sql, CreateSingleSource());
        using var result = query.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertRowsUnordered(result, new object?[] { null });
    }

    [TestMethod]
    public void UnpivotPredicateEntryPreservesUnknown()
    {
        const string sql = "unpivot values { (V:1),(V:null) } s on Label in ((s.V=1) as E) using Answer";
        using var query = CreateAndRunVirtualMachine(sql, CreateSingleSource());
        using var result = query.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(result, ("Label", typeof(string)), ("Answer", typeof(bool?)));
        TableMaterializationTestHelper.AssertRowsUnordered(result, ["E", true], ["E", null]);
    }

    [TestMethod]
    public void UnpivotKeepPredicatePreservesUnknown()
    {
        const string sql = "unpivot values { (V:1),(V:null) } s on Label in (s.V as V) using Value keep (s.V=1) as P";
        using var query = CreateAndRunVirtualMachine(sql, CreateSingleSource());
        using var result = query.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(
            result,
            ("P", typeof(bool?)),
            ("Label", typeof(string)),
            ("Value", typeof(int?))
        );
        TableMaterializationTestHelper.AssertRowsUnordered(result, [true, "V", 1], [null, "V", null]);
    }

    [TestMethod]
    public void Pivot_MultiColumnKeyWithNullComponent_ShouldMatchTupleBucket()
    {
        const string query =
            "pivot #A.Entities() on Id, Country in ((0, null) as Missing, (1, 'PL') as Known) using Count(*) as Orders group by City";

        var table = CreateAndRunVirtualMachine(
                query,
                CreateSingleSource(
                    new BasicEntity
                    {
                        City = "GDA",
                        Id = 0,
                        Country = null,
                    },
                    new BasicEntity
                    {
                        City = "GDA",
                        Id = 1,
                        Country = "PL",
                    },
                    new BasicEntity
                    {
                        City = "GDA",
                        Id = 0,
                        Country = "US",
                    }
                )
            )
            .RunTable();

        TableMaterializationTestHelper.AssertColumns(
            table,
            ("City", typeof(string)),
            ("Missing", typeof(long)),
            ("Known", typeof(long))
        );
        TableMaterializationTestHelper.AssertRowsInOrder(table, ["GDA", 1L, 1L]);
    }

    [TestMethod]
    public void Pivot_UnmatchedStaticBucket_ShouldRemainNull()
    {
        const string query =
            "pivot #A.Entities() on Month in ('Jan' as Jan, 'Missing' as Missing) using Sum(Money) as Sales group by City";

        var table = CreateAndRunVirtualMachine(
                query,
                CreateSingleSource(
                    new BasicEntity
                    {
                        City = "GDA",
                        Month = "Jan",
                        Money = 10m,
                    }
                )
            )
            .RunTable();

        TableMaterializationTestHelper.AssertColumns(
            table,
            ("City", typeof(string)),
            ("Jan", typeof(decimal?)),
            ("Missing", typeof(decimal?))
        );
        TableMaterializationTestHelper.AssertRowsInOrder(table, new object?[] { "GDA", 10m, null });
    }

    [TestMethod]
    public void Unpivot_EntriesShouldPreserveWrittenExpansionOrder()
    {
        const string query =
            "unpivot #A.Entities() s on Metric in (s.Population as Population, s.Money as Money) using Amount";

        var table = CreateAndRunVirtualMachine(
                query,
                CreateSingleSource(new BasicEntity { Population = 10m, Money = 1.5m })
            )
            .RunTable();

        TableMaterializationTestHelper.AssertColumns(table, ("Metric", typeof(string)), ("Amount", typeof(decimal)));
        TableMaterializationTestHelper.AssertRowsInOrder(table, ["Population", 10m], ["Money", 1.5m]);
    }

    [TestMethod]
    public void Unpivot_WithoutKeep_ShouldProjectOnlyGeneratedColumns()
    {
        const string query = "unpivot #A.Entities() s on Metric in (s.Name as Name, s.City as City) using Value";

        var table = CreateAndRunVirtualMachine(
                query,
                CreateSingleSource(new BasicEntity { Name = "Alice", City = "GDA" })
            )
            .RunTable();

        TableMaterializationTestHelper.AssertColumns(table, ("Metric", typeof(string)), ("Value", typeof(string)));
        TableMaterializationTestHelper.AssertRowsInOrder(table, ["Name", "Alice"], ["City", "GDA"]);
    }

    [TestMethod]
    public void Unpivot_MixedNumericEntriesWithNull_ShouldWidenToNullableDecimal()
    {
        const string query =
            "unpivot #A.Entities() s on Metric in (s.Id as Id, s.Population as Population, null as Missing) using Value";

        var table = CreateAndRunVirtualMachine(query, CreateSingleSource(new BasicEntity { Id = 7, Population = 2.5m }))
            .RunTable();

        TableMaterializationTestHelper.AssertColumns(table, ("Metric", typeof(string)), ("Value", typeof(decimal?)));
        TableMaterializationTestHelper.AssertRowsInOrder(
            table,
            new object?[] { "Id", 7m },
            new object?[] { "Population", 2.5m },
            new object?[] { "Missing", null }
        );
    }

    [TestMethod]
    public void PivotUsing_NonAggregate_ShouldReportExactDiagnosticEnvelope()
    {
        const string query = "pivot #A.Entities() on Month in ('Jan' as Jan) using ToUpper(Name) as Name";
        var diagnostic = AssertSingleError(Analyze(query), DiagnosticCode.MQ3051_FilterOnNonAggregate);
        var functionStart = query.IndexOf("ToUpper", StringComparison.Ordinal);

        Assert.AreEqual(DiagnosticPhase.Bind, diagnostic.Phase);
        Assert.AreEqual(DiagnosticSourceKind.Query, diagnostic.SourceKind);
        Assert.AreEqual(
            "PIVOT USING accepts aggregate function calls only, but 'ToUpper' is not an aggregate function.",
            diagnostic.Message
        );
        Assert.AreEqual(new TextSpan(functionStart, "ToUpper".Length), diagnostic.Span);
        Assert.IsFalse(string.IsNullOrWhiteSpace(diagnostic.ContextSnippet));

        var envelope = MusoqErrorEnvelope.FromDiagnostic(diagnostic, query);
        Assert.AreEqual(DiagnosticCode.MQ3051_FilterOnNonAggregate, envelope.Code);
        Assert.AreEqual("The FILTER clause can only be applied to aggregate functions.", envelope.Explanation);
        Assert.AreEqual("Core Spec - FILTER", envelope.DocsReference);
        Assert.IsNotEmpty(envelope.SuggestedFixes);
    }

    [TestMethod]
    public void Unpivot_IncompatibleValueTypes_ShouldReportExactDiagnostic()
    {
        const string query = "unpivot #A.Entities() s on Metric in (s.Id as Id, s.Name as Name) using Value";
        var diagnostic = AssertSingleError(Analyze(query), DiagnosticCode.MQ3055_InvalidValuesSource);

        Assert.AreEqual(DiagnosticPhase.Bind, diagnostic.Phase);
        Assert.AreEqual(DiagnosticSourceKind.Query, diagnostic.SourceKind);
        Assert.AreEqual(
            "UNPIVOT value column 'Value' mixes incompatible types: Int32, String. Use consistent expression types or explicit conversion functions.",
            diagnostic.Message
        );
        Assert.AreEqual(new TextSpan(query.IndexOf("Name", StringComparison.Ordinal), "Name".Length), diagnostic.Span);
        Assert.IsFalse(string.IsNullOrWhiteSpace(diagnostic.ContextSnippet));
    }

    private static QueryAnalysisResult Analyze(string query)
    {
        return new QueryAnalyzer(
            new BasicSchemaProvider<BasicEntity>(new Dictionary<string, IEnumerable<BasicEntity>> { ["#A"] = [] })
        ).Analyze(query);
    }

    private static Diagnostic AssertSingleError(QueryAnalysisResult result, DiagnosticCode expectedCode)
    {
        Assert.IsFalse(result.IsSuccess, FormatDiagnostics(result));
        var errors = result.Errors.ToArray();
        Assert.HasCount(1, errors, FormatDiagnostics(result));
        Assert.AreEqual(expectedCode, errors[0].Code);
        return errors[0];
    }

    private static string FormatDiagnostics(QueryAnalysisResult result)
    {
        return string.Join(
            " | ",
            result.Diagnostics.Select(static diagnostic => $"{diagnostic.Code}: {diagnostic.Message}")
        );
    }
}
