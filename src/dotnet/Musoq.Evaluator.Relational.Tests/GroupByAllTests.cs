using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter.Exceptions;
using Musoq.Evaluator.Tests.Schema.Basic;
using Musoq.Parser.Diagnostics;
using static Musoq.Evaluator.Tests.MusoqExceptionAssertions;

namespace Musoq.Evaluator.Tests;

[global::Musoq.Tests.Common.CultureTestClass]
public class GroupByAllTests : BasicEntityTestBase
{
    [TestMethod]
    [DataRow("v.[X IS NULL]", "v.X is null", false, true, false)]
    [DataRow("not v.[X IS NULL]", "not (v.X is null)", true, false, true)]
    public void InferredKeysShouldDistinguishAQuotedColumnFromANullTest(
        string column,
        string predicate,
        bool columnValue,
        bool nullValue,
        bool presentValue
    )
    {
        var sql =
            $"select {column} as A,{predicate} as B,Count(*) as N "
            + "from values {(X:null,[X IS NULL]:false),(X:7,[X IS NULL]:false),(X:7,[X IS NULL]:false)} v group by all";
        using var compiled = CreateAndRunVirtualMachine(sql, CreateSingleSource());
        using var table = compiled.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertRowsUnordered(
            table,
            [columnValue, nullValue, 1L],
            [columnValue, presentValue, 2L]
        );
    }

    [TestMethod]
    [DataRow("Count(1) is null", false)]
    [DataRow("Count(1) between 2 and 3", true)]
    [DataRow("1 in (Count(1),5)", false)]
    [DataRow("Count(1) in (select 2 from values {(K:1)} i)", true)]
    [DataRow("Count(1) > any (select 1 from values {(K:1)} i)", true)]
    public void AggregateInsidePredicateShouldBeExcludedFromInferredKeys(string expression, bool expected)
    {
        var sql = $"select {expression} from values {{(N:1),(N:1)}} v group by all";
        using var query = CreateAndRunVirtualMachine(sql, CreateSingleSource());
        using var table = query.RunTable(TestContext.CancellationToken);
        TableMaterializationTestHelper.AssertRowsUnordered(table, [expected]);
    }

    [TestMethod]
    public void AggregateInsideScalarSubqueryShouldLeaveTheOuterGroupingKeyIntact()
    {
        const string sql = """
            select (select Max(i.X) from values {(X:2)} i where i.X=o.N) as X,Count(1) as C
            from values {(N:1),(N:2),(N:2)} o group by all
            """;
        using var query = CreateAndRunVirtualMachine(sql, CreateSingleSource());
        using var table = query.RunTable(TestContext.CancellationToken);
        TableMaterializationTestHelper.AssertRowsUnordered(table, [null, 1L], [2, 2L]);
    }

    [TestMethod]
    public void GroupByNullOnlyColumn_ShouldCountEveryInputRow()
    {
        const string sql =
            "select v.N as N,Count(1) as C from values {(I:1,N:null),(I:1,N:null),(I:2,N:null)} v group by v.N";
        using var query = CreateAndRunVirtualMachine(sql, CreateSingleSource());
        using var table = query.RunTable(TestContext.CancellationToken);
        TableMaterializationTestHelper.AssertRowsUnordered(table, [null, 3L]);
    }

    [TestMethod]
    public void CompositeGroupKey_ShouldAcceptALiteralNullComponent()
    {
        const string sql = "select null as N,v.I,Count(1) as C from values {(I:1),(I:1),(I:2)} v group by null,v.I";
        using var query = CreateAndRunVirtualMachine(sql, CreateSingleSource());
        using var table = query.RunTable(TestContext.CancellationToken);
        TableMaterializationTestHelper.AssertRowsUnordered(table, [null, 1, 2L], [null, 2, 1L]);
    }

    [TestMethod]
    [DataRow("all")]
    [DataRow("1")]
    [DataRow("explicit")]
    public void GroupedSubqueryExpression_ShouldReturnTheCompletedKey(string grouping)
    {
        const string key =
            "case when o.K=1 then (select b.X from values {(K:1,X:7),(K:2,X:7)} b where b.K=o.K) else 7 end";
        var sql =
            $"select {key} as M,Count(1) as C from values {{(K:1),(K:1),(K:2)}} o group by {(grouping == "explicit" ? key : grouping)}";
        using var query = CreateAndRunVirtualMachine(sql, CreateSingleSource());
        using var table = query.RunTable(TestContext.CancellationToken);
        TableMaterializationTestHelper.AssertRowsUnordered(table, [7, 3L]);
    }

    [TestMethod]
    public void SubqueryInGroupKey_ShouldRunWhenOnlyTheCountIsSelected()
    {
        const string sql = """
            select 7 as M,Count(1) as C from values {(K:1),(K:1),(K:2)} o
            group by case when o.K=1 then (select b.X from values {(K:1,X:7),(K:2,X:7)} b where b.K=o.K) else 7 end
            """;
        using var query = CreateAndRunVirtualMachine(sql, CreateSingleSource());
        using var table = query.RunTable(TestContext.CancellationToken);
        TableMaterializationTestHelper.AssertRowsUnordered(table, [7, 3L]);
    }

    [TestMethod]
    [DataRow("A", false)]
    [DataRow("a", true)]
    public void GroupByAll_PreservesTheCaseOfTextLiterals(string secondLiteral, bool expectedUpper)
    {
        var sql = $$"""
            select x.S='a' as L,x.S='{{secondLiteral}}' as U from values { (S:'a') } x group by all
            """;
        using var query = CreateAndRunVirtualMachine(sql, new Dictionary<string, IEnumerable<BasicEntity>>());
        using var table = query.RunTable(TestContext.CancellationToken);
        TableMaterializationTestHelper.AssertRowsUnordered(table, [true, expectedUpper]);
    }

    [TestMethod]
    public void GroupByAll_WhenSelectHasSingleKey_ShouldGroupByThatKey()
    {
        const string query = "select City, Count(Name) as C from #A.Entities() group by all order by City";

        var table = CreateAndRunVirtualMachine(query, CreateSources()).RunTable(TokenSource.Token);

        TableMaterializationTestHelper.AssertColumns(table, ("City", typeof(string)), ("C", typeof(long)));
        TableMaterializationTestHelper.AssertRowsInOrder(table, ["Berlin", 2L], ["Paris", 2L], ["Warsaw", 2L]);
    }

    [TestMethod]
    public void GroupByAll_WhenSelectHasMultipleKeys_ShouldGroupByAllNonAggregates()
    {
        const string query =
            "select Country, City, Sum(Population) as Total from #A.Entities() group by all order by Country, City";

        var table = CreateAndRunVirtualMachine(query, CreateSources()).RunTable(TokenSource.Token);

        TableMaterializationTestHelper.AssertColumns(
            table,
            ("Country", typeof(string)),
            ("City", typeof(string)),
            ("Total", typeof(decimal?))
        );
        TableMaterializationTestHelper.AssertRowsInOrder(
            table,
            ["DE", "Berlin", 250m],
            ["FR", "Paris", 100m],
            ["PL", "Warsaw", 250m]
        );
    }

    [TestMethod]
    public void GroupByAll_WhenSelectHasComputedScalar_ShouldGroupByExpression()
    {
        const string query =
            "select ToLower(City) as CityKey, Count(Name) as C from #A.Entities() group by all order by CityKey";

        var table = CreateAndRunVirtualMachine(query, CreateSources()).RunTable(TokenSource.Token);

        TableMaterializationTestHelper.AssertColumns(table, ("CityKey", typeof(string)), ("C", typeof(long)));
        TableMaterializationTestHelper.AssertRowsInOrder(table, ["berlin", 2L], ["paris", 2L], ["warsaw", 2L]);
    }

    [TestMethod]
    public void GroupByAll_WhenSelectHasConstant_ShouldKeepConstantAsGroupingKey()
    {
        const string query =
            "select Country, 'x' as Marker, Count(Name) as C from #A.Entities() group by all order by Country";

        var table = CreateAndRunVirtualMachine(query, CreateSources()).RunTable(TokenSource.Token);

        TableMaterializationTestHelper.AssertColumns(
            table,
            ("Country", typeof(string)),
            ("Marker", typeof(string)),
            ("C", typeof(long))
        );
        TableMaterializationTestHelper.AssertRowsInOrder(table, ["DE", "x", 2L], ["FR", "x", 2L], ["PL", "x", 2L]);
    }

    [TestMethod]
    public void GroupByAll_WhenSelectRepeatsExpression_ShouldDeduplicateGroupingKeys()
    {
        const string query = "select City as A, City as B, Count(Name) as C from #A.Entities() group by all order by A";

        var table = CreateAndRunVirtualMachine(query, CreateSources()).RunTable(TokenSource.Token);

        TableMaterializationTestHelper.AssertColumns(
            table,
            ("A", typeof(string)),
            ("B", typeof(string)),
            ("C", typeof(long))
        );
        TableMaterializationTestHelper.AssertRowsInOrder(
            table,
            ["Berlin", "Berlin", 2L],
            ["Paris", "Paris", 2L],
            ["Warsaw", "Warsaw", 2L]
        );
    }

    [TestMethod]
    public void GroupByAll_WhenSelectHasOnlyAggregates_ShouldUseSingleGlobalGroup()
    {
        const string query = "select Count(Name), Sum(Population) from #A.Entities() group by all";

        var table = CreateAndRunVirtualMachine(query, CreateSources()).RunTable(TokenSource.Token);

        TableMaterializationTestHelper.AssertColumns(
            table,
            ("Count(Name)", typeof(long)),
            ("Sum(Population)", typeof(decimal?))
        );
        TableMaterializationTestHelper.AssertRowsInOrder(table, [6L, 600m]);
    }

    [TestMethod]
    public void GroupByAll_WhenHavingReferencesAggregate_ShouldFilterExpandedGroups()
    {
        const string query =
            "select City, Sum(Population) as Total from #A.Entities() group by all having Sum(Population) > 100 order by City";

        var table = CreateAndRunVirtualMachine(query, CreateSources()).RunTable(TokenSource.Token);

        TableMaterializationTestHelper.AssertColumns(table, ("City", typeof(string)), ("Total", typeof(decimal?)));
        TableMaterializationTestHelper.AssertRowsInOrder(table, ["Berlin", 250m], ["Warsaw", 250m]);
    }

    [TestMethod]
    public void GroupByAll_WhenSelectUsesLegacyPrefixDoubleColonNumber_ShouldReportParseError()
    {
        const string query = "select ::1, Count(Name) from #A.Entities() group by all";

        var ex = Assert.Throws<MusoqQueryException>(() => CreateAndRunVirtualMachine(query, CreateSources()));

        AssertAnyEnvelopeHasCode(ex, DiagnosticCode.MQ2001_UnexpectedToken, DiagnosticPhase.Parse);
        AssertMessageContains(ex, "DoubleColon");
    }

    [TestMethod]
    public void GroupByAll_WhenNoAggregates_ShouldReturnDistinctExpandedGroups()
    {
        const string query = "select Country, City from #A.Entities() group by all order by Country, City";

        var table = CreateAndRunVirtualMachine(query, CreateSources()).RunTable(TokenSource.Token);

        TableMaterializationTestHelper.AssertColumns(table, ("Country", typeof(string)), ("City", typeof(string)));
        TableMaterializationTestHelper.AssertRowsInOrder(table, ["DE", "Berlin"], ["FR", "Paris"], ["PL", "Warsaw"]);
    }

    [TestMethod]
    public void GroupByAll_WhenStarLikeExpandsColumns_ShouldUseExpandedColumnsAsKeys()
    {
        const string query =
            "select * like 'C%', Count(Name) as C from #A.Entities() group by all order by Country, City";

        var table = CreateAndRunVirtualMachine(query, CreateSources()).RunTable(TokenSource.Token);

        TableMaterializationTestHelper.AssertColumns(
            table,
            ("City", typeof(string)),
            ("Country", typeof(string)),
            ("C", typeof(long))
        );
        TableMaterializationTestHelper.AssertRowsInOrder(
            table,
            ["Berlin", "DE", 2L],
            ["Paris", "FR", 2L],
            ["Warsaw", "PL", 2L]
        );
    }

    [TestMethod]
    public void GroupByAll_WhenAliasedStarExpandsAfterJoin_ShouldUseExpandedColumnsAsKeys()
    {
        const string query = (
            "\n"
            + "            select a.* exclude (Name, Population, Money, Month, Time, Id, NullableValue), Count(b.Name) as Matches\n"
            + "            from #A.Entities() a\n"
            + "            inner join #B.Entities() b on a.Country = b.Country\n"
            + "            group by all\n"
            + "            order by a.Country, a.City"
        );

        var table = CreateAndRunVirtualMachine(query, CreateJoinSources()).RunTable(TokenSource.Token);

        TableMaterializationTestHelper.AssertColumns(
            table,
            ("City", typeof(string)),
            ("Country", typeof(string)),
            ("Matches", typeof(long))
        );
        TableMaterializationTestHelper.AssertRowsInOrder(table, ["Berlin", "DE", 4L], ["Paris", "FR", 1L]);
    }

    [TestMethod]
    public void GroupByAll_WhenStarReplaceCreatesExpression_ShouldUseReplacementExpressionAsKey()
    {
        const string query =
            "select * like 'P%' replace (Population + 1 as Population), Count(Name) as C from #A.Entities() group by all order by Population";

        var table = CreateAndRunVirtualMachine(query, CreatePopulationSources()).RunTable(TokenSource.Token);

        TableMaterializationTestHelper.AssertColumns(table, ("Population", typeof(decimal)), ("C", typeof(long)));
        TableMaterializationTestHelper.AssertRowsInOrder(table, [11m, 2L], [21m, 1L]);
    }

    [TestMethod]
    public void GroupByAll_WhenUsedInsideCte_ShouldExposeOrdinaryGroupedResult()
    {
        const string query = (
            "\n"
            + "            with grouped as (\n"
            + "                select Country, City, Count(Name) as C\n"
            + "                from #A.Entities()\n"
            + "                group by all\n"
            + "            )\n"
            + "            select Country, Sum(C) as Total\n"
            + "            from grouped\n"
            + "            group by Country\n"
            + "            order by Country"
        );

        var table = CreateAndRunVirtualMachine(query, CreateSources()).RunTable(TokenSource.Token);

        TableMaterializationTestHelper.AssertColumns(table, ("Country", typeof(string)), ("Total", typeof(long?)));
        TableMaterializationTestHelper.AssertRowsInOrder(table, ["DE", 2L], ["FR", 2L], ["PL", 2L]);
    }

    private static IDictionary<string, IEnumerable<BasicEntity>> CreateSources()
    {
        return new Dictionary<string, IEnumerable<BasicEntity>>
        {
            {
                "#A",
                [
                    new BasicEntity("Alice")
                    {
                        City = "Warsaw",
                        Country = "PL",
                        Population = 100m,
                    },
                    new BasicEntity("Bob")
                    {
                        City = "Warsaw",
                        Country = "PL",
                        Population = 150m,
                    },
                    new BasicEntity("Carla")
                    {
                        City = "Berlin",
                        Country = "DE",
                        Population = 200m,
                    },
                    new BasicEntity("Dora")
                    {
                        City = "Paris",
                        Country = "FR",
                        Population = 75m,
                    },
                    new BasicEntity("Eve")
                    {
                        City = "Paris",
                        Country = "FR",
                        Population = 25m,
                    },
                    new BasicEntity("Frank")
                    {
                        City = "Berlin",
                        Country = "DE",
                        Population = 50m,
                    },
                ]
            },
        };
    }

    private static IDictionary<string, IEnumerable<BasicEntity>> CreateJoinSources()
    {
        return new Dictionary<string, IEnumerable<BasicEntity>>
        {
            {
                "#A",
                [
                    new BasicEntity("A1") { City = "Berlin", Country = "DE" },
                    new BasicEntity("A2") { City = "Berlin", Country = "DE" },
                    new BasicEntity("A3") { City = "Paris", Country = "FR" },
                ]
            },
            {
                "#B",
                [
                    new BasicEntity("B1") { Country = "DE" },
                    new BasicEntity("B2") { Country = "DE" },
                    new BasicEntity("B3") { Country = "FR" },
                ]
            },
        };
    }

    private static IDictionary<string, IEnumerable<BasicEntity>> CreatePopulationSources()
    {
        return new Dictionary<string, IEnumerable<BasicEntity>>
        {
            {
                "#A",
                [
                    new BasicEntity("A") { Population = 10m },
                    new BasicEntity("B") { Population = 10m },
                    new BasicEntity("C") { Population = 20m },
                ]
            },
        };
    }
}
