using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Evaluator.Tests.Schema.Basic;

namespace Musoq.Evaluator.Tests;

/// <summary>
///     Tests to verify that hash join optimization is applied when joining CTEs.
///     Issue: JoinInMemoryWithSourceTableFromNode (used for CTE joins) was not using
///     hash join or merge sort join, falling back to O(n²) nested loop joins.
/// </summary>
[global::Musoq.Tests.Common.CultureTestClass]
public class CteHashJoinTests : BasicEntityTestBase
{
    [TestMethod]
    [DataRow("inner")]
    [DataRow("left")]
    public void IndexedCteJoinShouldReadClrMemberFromMatchedPayload(string join)
    {
        var sql = $$"""
            with rs as (select v.K,v.T from values {(K:1,T:'ab'),(K:1,T:'ab'),(K:null,T:'z')} v)
            select l.K as L,r.T.Length as M from values {(K:1),(K:1),(K:2),(K:null)} l
            {{join}} join rs r on l.K=r.K
            """;
        using var compiled = CreateAndRunVirtualMachine(sql, new Dictionary<string, IEnumerable<BasicEntity>>());
        using var table = compiled.RunTable(TestContext.CancellationToken);

        if (join == "left")
            TableMaterializationTestHelper.AssertRowsUnordered(
                table,
                [1, 2],
                [1, 2],
                [1, 2],
                [1, 2],
                [2, null],
                [null, null]
            );
        else
            TableMaterializationTestHelper.AssertRowsUnordered(table, [1, 2], [1, 2], [1, 2], [1, 2]);
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void FusedMarkJoinShouldRetainFieldsReadByItsBuildKey(bool commonSubexpressions)
    {
        const string sql = """
            select o.K,exists(select i.K from values {(K:1),(K:3),(K:3),(K:null)} i
                              where case when i.K>1 then 1 else i.K end=o.K) as M
            from values {(K:1),(K:1),(K:2),(K:null)} o
            """;
        using var compiled = CreateAndRunVirtualMachine(
            sql,
            new Dictionary<string, IEnumerable<BasicEntity>>(),
            new CompilationOptions(useCommonSubexpressionElimination: commonSubexpressions)
        );
        using var table = compiled.RunTable(TestContext.CancellationToken);
        TableMaterializationTestHelper.AssertRowsUnordered(table, [1, true], [1, true], [2, false], [null, false]);
    }

    [TestMethod]
    [DataRow("semi")]
    [DataRow("anti")]
    [DataRow("left")]
    public void IndexedCteShouldKeepRowsReadByBoundExists(string join)
    {
        var sql = $$"""
            with rb as (select v.K from values {(K:1),(K:1),(K:null)} v)
            select o.K,case when o.K is not null then exists(select z.K from rb z where z.K=o.K) else false end as E
            from values {(K:1),(K:1),(K:2),(K:null)} o {{join}} join rb r on o.K=r.K
            """;
        using var compiled = CreateAndRunVirtualMachine(sql, new Dictionary<string, IEnumerable<BasicEntity>>());
        using var table = compiled.RunTable(TestContext.CancellationToken);
        switch (join)
        {
            case "semi":
                TableMaterializationTestHelper.AssertRowsUnordered(table, [1, true], [1, true]);
                break;
            case "anti":
                TableMaterializationTestHelper.AssertRowsUnordered(table, [2, false], [null, false]);
                break;
            default:
                TableMaterializationTestHelper.AssertRowsUnordered(
                    table,
                    [1, true],
                    [1, true],
                    [1, true],
                    [1, true],
                    [2, false],
                    [null, false]
                );
                break;
        }
    }

    [TestMethod]
    [DataRow("(select z.V from rb z where z.K=o.K order by z.V take 1)", "null", 7)]
    [DataRow("o.K in (select z.K from rb z where z.V>0)", "false", true)]
    public void IndexedCteShouldRetainColumnUsedOnlyInsideBoundSubquery(
        string expression,
        string fallback,
        object expected
    )
    {
        var sql = $$"""
            with rb as (select v.K,v.V from values {(K:1,V:7),(K:1,V:7),(K:3,V:9)} v)
            select o.K,case when o.K is not null then {{expression}} else {{fallback}} end as E
            from values {(K:1),(K:1),(K:2),(K:null)} o semi join rb r on o.K=r.K
            """;
        using var compiled = CreateAndRunVirtualMachine(sql, new Dictionary<string, IEnumerable<BasicEntity>>());
        using var table = compiled.RunTable(TestContext.CancellationToken);
        TableMaterializationTestHelper.AssertRowsUnordered(table, [1, expected], [1, expected]);
    }

    [TestMethod]
    [DataRow("(select z.V from rb z where z.K=o.K order by z.V take 1)", "null", 7)]
    [DataRow("o.K in (select z.K from rb z where z.V>0)", "false", true)]
    public void IndexedCteShouldKeepCapturedSchemaInsideLaterDefinition(
        string expression,
        string fallback,
        object expected
    )
    {
        var sql = $$"""
            with rb as (select v.K,v.V from values {(K:1,V:7),(K:1,V:7),(K:3,V:9)} v),
                 m as (select o.K,case when o.K is not null then {{expression}} else {{fallback}} end as E
                       from values {(K:1),(K:1),(K:2),(K:null)} o semi join rb r on o.K=r.K)
            select m.* from m
            """;
        using var compiled = CreateAndRunVirtualMachine(sql, new Dictionary<string, IEnumerable<BasicEntity>>());
        using var table = compiled.RunTable(TestContext.CancellationToken);
        TableMaterializationTestHelper.AssertRowsUnordered(table, [1, expected], [1, expected]);
    }

    [TestMethod]
    public void InnerCteJoinShouldEvaluateGuardedSubqueryProjection()
    {
        const string sql = """
            with rb as (select v.K from values {(K:1),(K:1),(K:null)} v)
            select o.K,case when o.K is not null then exists(select z.K from values {(K:1),(K:1),(K:null)} z where z.K=o.K) else false end as E
            from values {(K:1),(K:1),(K:2),(K:null)} o inner join rb r on o.K=r.K
            """;
        using var compiled = CreateAndRunVirtualMachine(sql, new Dictionary<string, IEnumerable<BasicEntity>>());
        using var table = compiled.RunTable(TestContext.CancellationToken);
        TableMaterializationTestHelper.AssertRowsUnordered(table, [1, true], [1, true], [1, true], [1, true]);
    }

    /// <summary>
    ///     Minimal reproducible test case for CTE hash join.
    ///     This tests joining two CTEs with an equality condition which should use hash join.
    /// </summary>
    [TestMethod]
    public void JoinTwoCtes_WithHashJoinEnabled_ShouldProduceCorrectResults()
    {
        const string query = (
            "\n"
            + "            WITH \n"
            + "                cteA AS (SELECT Name, Population FROM A.Entities()),\n"
            + "                cteB AS (SELECT Name, Population FROM B.Entities())\n"
            + "            SELECT a.Name, b.Name \n"
            + "            FROM cteA a \n"
            + "            INNER JOIN cteB b ON a.Population = b.Population"
        );

        var sources = new Dictionary<string, IEnumerable<BasicEntity>>
        {
            {
                "#A",
                [
                    new BasicEntity
                    {
                        Name = "A1",
                        Country = "CountryA",
                        Population = 100,
                    },
                    new BasicEntity
                    {
                        Name = "A2",
                        Country = "CountryA",
                        Population = 200,
                    },
                    new BasicEntity
                    {
                        Name = "A3",
                        Country = "CountryA",
                        Population = 300,
                    },
                ]
            },
            {
                "#B",
                [
                    new BasicEntity
                    {
                        Name = "B1",
                        Country = "CountryB",
                        Population = 100,
                    },
                    new BasicEntity
                    {
                        Name = "B2",
                        Country = "CountryB",
                        Population = 400,
                    },
                ]
            },
        };

        var vm = CreateAndRunVirtualMachine(
            query,
            sources,
            new CompilationOptions(useHashJoin: true, useSortMergeJoin: false)
        );

        var table = vm.RunTable(TestContext.CancellationToken);

        Assert.AreEqual(1, table.Count, "Should have 1 matching row (Population = 100)");
        Assert.AreEqual("A1", table[0].ReadValue(0));
        Assert.AreEqual("B1", table[0].ReadValue(1));
    }

    /// <summary>
    ///     Tests left outer join between two CTEs with hash join enabled.
    /// </summary>
    [TestMethod]
    public void LeftOuterJoinTwoCtes_WithHashJoinEnabled_ShouldProduceCorrectResults()
    {
        const string query = (
            "\n"
            + "            WITH \n"
            + "                cteA AS (SELECT Name, Population FROM A.Entities()),\n"
            + "                cteB AS (SELECT Name, Population FROM B.Entities())\n"
            + "            SELECT a.Name, b.Name \n"
            + "            FROM cteA a \n"
            + "            LEFT OUTER JOIN cteB b ON a.Population = b.Population\n"
            + "            ORDER BY a.Name"
        );

        var sources = new Dictionary<string, IEnumerable<BasicEntity>>
        {
            {
                "#A",
                [
                    new BasicEntity
                    {
                        Name = "A1",
                        Country = "CountryA",
                        Population = 100,
                    },
                    new BasicEntity
                    {
                        Name = "A2",
                        Country = "CountryA",
                        Population = 200,
                    },
                ]
            },
            {
                "#B",
                [
                    new BasicEntity
                    {
                        Name = "B1",
                        Country = "CountryB",
                        Population = 100,
                    },
                ]
            },
        };

        var vm = CreateAndRunVirtualMachine(
            query,
            sources,
            new CompilationOptions(useHashJoin: true, useSortMergeJoin: false)
        );

        var table = vm.RunTable(TestContext.CancellationToken);

        Assert.AreEqual(2, table.Count, "Should have 2 rows (all from left side)");
        Assert.AreEqual("A1", table[0].ReadValue(0));
        Assert.AreEqual("B1", table[0].ReadValue(1));
        Assert.AreEqual("A2", table[1].ReadValue(0));
        Assert.IsNull(table[1].ReadValue(1));
    }

    /// <summary>
    ///     Tests right outer join between two CTEs with hash join enabled.
    /// </summary>
    [TestMethod]
    public void RightOuterJoinTwoCtes_WithHashJoinEnabled_ShouldProduceCorrectResults()
    {
        const string query = (
            "\n"
            + "            WITH \n"
            + "                cteA AS (SELECT Name, Population FROM A.Entities()),\n"
            + "                cteB AS (SELECT Name, Population FROM B.Entities())\n"
            + "            SELECT a.Name, b.Name \n"
            + "            FROM cteA a \n"
            + "            RIGHT OUTER JOIN cteB b ON a.Population = b.Population\n"
            + "            ORDER BY b.Name"
        );

        var sources = new Dictionary<string, IEnumerable<BasicEntity>>
        {
            {
                "#A",
                [
                    new BasicEntity
                    {
                        Name = "A1",
                        Country = "CountryA",
                        Population = 100,
                    },
                ]
            },
            {
                "#B",
                [
                    new BasicEntity
                    {
                        Name = "B1",
                        Country = "CountryB",
                        Population = 100,
                    },
                    new BasicEntity
                    {
                        Name = "B2",
                        Country = "CountryB",
                        Population = 200,
                    },
                ]
            },
        };

        var vm = CreateAndRunVirtualMachine(
            query,
            sources,
            new CompilationOptions(useHashJoin: true, useSortMergeJoin: false)
        );

        var table = vm.RunTable(TestContext.CancellationToken);

        Assert.AreEqual(2, table.Count, "Should have 2 rows (all from right side)");
        Assert.AreEqual("A1", table[0].ReadValue(0));
        Assert.AreEqual("B1", table[0].ReadValue(1));
        Assert.IsNull(table[1].ReadValue(0));
        Assert.AreEqual("B2", table[1].ReadValue(1));
    }

    /// <summary>
    ///     Tests joining CTE with a regular source table with hash join enabled.
    /// </summary>
    [TestMethod]
    public void JoinCteWithSourceTable_WithHashJoinEnabled_ShouldProduceCorrectResults()
    {
        const string query = (
            "\n"
            + "            WITH \n"
            + "                cteA AS (SELECT Name, Population FROM A.Entities())\n"
            + "            SELECT a.Name, b.Name \n"
            + "            FROM cteA a \n"
            + "            INNER JOIN B.Entities() b ON a.Population = b.Population"
        );

        var sources = new Dictionary<string, IEnumerable<BasicEntity>>
        {
            {
                "#A",
                [
                    new BasicEntity
                    {
                        Name = "A1",
                        Country = "CountryA",
                        Population = 100,
                    },
                    new BasicEntity
                    {
                        Name = "A2",
                        Country = "CountryA",
                        Population = 200,
                    },
                ]
            },
            {
                "#B",
                [
                    new BasicEntity
                    {
                        Name = "B1",
                        Country = "CountryB",
                        Population = 100,
                    },
                    new BasicEntity
                    {
                        Name = "B2",
                        Country = "CountryB",
                        Population = 300,
                    },
                ]
            },
        };

        var vm = CreateAndRunVirtualMachine(
            query,
            sources,
            new CompilationOptions(useHashJoin: true, useSortMergeJoin: false)
        );

        var table = vm.RunTable(TestContext.CancellationToken);

        Assert.AreEqual(1, table.Count, "Should have 1 matching row (Population = 100)");
        Assert.AreEqual("A1", table[0].ReadValue(0));
        Assert.AreEqual("B1", table[0].ReadValue(1));
    }

    /// <summary>
    ///     Tests multiple CTE joins with hash join enabled.
    /// </summary>
    [TestMethod]
    public void JoinMultipleCtes_WithHashJoinEnabled_ShouldProduceCorrectResults()
    {
        const string query = (
            "\n"
            + "            WITH \n"
            + "                cteA AS (SELECT Name, Population FROM A.Entities()),\n"
            + "                cteB AS (SELECT Name, Population FROM B.Entities()),\n"
            + "                cteC AS (SELECT Name, Population FROM C.Entities())\n"
            + "            SELECT a.Name, b.Name, c.Name \n"
            + "            FROM cteA a \n"
            + "            INNER JOIN cteB b ON a.Population = b.Population\n"
            + "            INNER JOIN cteC c ON b.Population = c.Population"
        );

        var sources = new Dictionary<string, IEnumerable<BasicEntity>>
        {
            {
                "#A",
                [
                    new BasicEntity
                    {
                        Name = "A1",
                        Country = "CountryA",
                        Population = 100,
                    },
                ]
            },
            {
                "#B",
                [
                    new BasicEntity
                    {
                        Name = "B1",
                        Country = "CountryB",
                        Population = 100,
                    },
                ]
            },
            {
                "#C",
                [
                    new BasicEntity
                    {
                        Name = "C1",
                        Country = "CountryC",
                        Population = 100,
                    },
                ]
            },
        };

        var vm = CreateAndRunVirtualMachine(
            query,
            sources,
            new CompilationOptions(useHashJoin: true, useSortMergeJoin: false)
        );

        var table = vm.RunTable(TestContext.CancellationToken);

        Assert.AreEqual(1, table.Count, "Should have 1 matching row");
        Assert.AreEqual("A1", table[0].ReadValue(0));
        Assert.AreEqual("B1", table[0].ReadValue(1));
        Assert.AreEqual("C1", table[0].ReadValue(2));
    }

    /// <summary>
    ///     Tests CTE join with sort-merge join enabled instead of hash join.
    /// </summary>
    [TestMethod]
    public void JoinTwoCtes_WithSortMergeJoinEnabled_ShouldProduceCorrectResults()
    {
        const string query = (
            "\n"
            + "            WITH \n"
            + "                cteA AS (SELECT Name, Population FROM A.Entities()),\n"
            + "                cteB AS (SELECT Name, Population FROM B.Entities())\n"
            + "            SELECT a.Name, b.Name \n"
            + "            FROM cteA a \n"
            + "            INNER JOIN cteB b ON a.Population = b.Population"
        );

        var sources = new Dictionary<string, IEnumerable<BasicEntity>>
        {
            {
                "#A",
                [
                    new BasicEntity
                    {
                        Name = "A1",
                        Country = "CountryA",
                        Population = 100,
                    },
                    new BasicEntity
                    {
                        Name = "A2",
                        Country = "CountryA",
                        Population = 200,
                    },
                ]
            },
            {
                "#B",
                [
                    new BasicEntity
                    {
                        Name = "B1",
                        Country = "CountryB",
                        Population = 100,
                    },
                    new BasicEntity
                    {
                        Name = "B2",
                        Country = "CountryB",
                        Population = 300,
                    },
                ]
            },
        };

        var vm = CreateAndRunVirtualMachine(
            query,
            sources,
            new CompilationOptions(useHashJoin: false, useSortMergeJoin: true)
        );

        var table = vm.RunTable(TestContext.CancellationToken);

        Assert.AreEqual(1, table.Count, "Should have 1 matching row (Population = 100)");
        Assert.AreEqual("A1", table[0].ReadValue(0));
        Assert.AreEqual("B1", table[0].ReadValue(1));
    }
}
