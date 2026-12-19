using System;
using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Evaluator.Tests.Schema.Basic;

namespace Musoq.Evaluator.Tests;

public partial class SubqueryTests
{
    [TestMethod]
    [DataRow("K", "P")]
    [DataRow("Id", "V")]
    [DataRow("K", "V")]
    public void RepeatedPartitionAndRangeColumnsShouldStayInTheirRowScopes(string probeColumn, string candidateColumn)
    {
        var query =
            "select s.Id from values {(Id:1,K:1),(Id:2,K:2),(Id:2,K:2),(Id:3,K:4),(Id:4,K:null)} s "
            + "where exists(select i."
            + candidateColumn
            + " from values {(P:1,V:1),(P:2,V:3),(P:2,V:3),(P:4,V:2),(P:null,V:2)} i where i.P=s.Id and s."
            + probeColumn
            + "<=i."
            + candidateColumn
            + ")";
        AssertQueryRows(query, [1], [2], [2]);
    }

    [TestMethod]
    [DataRow("b.Population < a.Population", true, false)]
    [DataRow("b.Population <= a.Population", true, true)]
    [DataRow("b.Population > a.Population", false, false)]
    [DataRow("b.Population >= a.Population", false, true)]
    public void WhenPartitionedRangeMarkUsesComparator_ShouldNormalizeBoundaries(
        string predicate,
        bool expectedAbove,
        bool expectedEqual
    )
    {
        var query =
            $"\n            SELECT a.Name,\n                   CASE WHEN EXISTS (\n                       SELECT b.Name FROM #B.entities() b\n                       WHERE b.Country = a.Country AND {predicate}\n                   ) THEN 'Y' ELSE 'N' END AS HasMatch\n            FROM #A.entities() a\n            ORDER BY a.Name";
        var sources = new Dictionary<string, IEnumerable<BasicEntity>>
        {
            ["#A"] =
            [
                new BasicEntity
                {
                    Name = "ABOVE",
                    Country = "P",
                    Population = 110,
                },
                new BasicEntity
                {
                    Name = "EQUAL",
                    Country = "P",
                    Population = 100,
                },
            ],
            ["#B"] =
            [
                new BasicEntity
                {
                    Name = "BOUNDARY",
                    Country = "P",
                    Population = 100,
                },
            ],
        };

        var table = CreateAndRunVirtualMachine(query, sources).RunTable(TestContext.CancellationToken);
        TableMaterializationTestHelper.AssertColumns(table, ("Name", typeof(string)), ("HasMatch", typeof(string)));
        TableMaterializationTestHelper.AssertRowsInOrder(
            table,
            ["ABOVE", expectedAbove ? "Y" : "N"],
            ["EQUAL", expectedEqual ? "Y" : "N"]
        );
        AssertNoPerRowSubqueryExecution(CompileSubqueryForInspection(query));
    }

    [TestMethod]
    public void WhenNotExistsUsesEqualityAndRangeCorrelation_ShouldUseRangeAntiSemi()
    {
        const string query = (
            "\n"
            + "            SELECT a.Name FROM #A.entities() a\n"
            + "            WHERE NOT EXISTS (\n"
            + "                SELECT b.City FROM #B.entities() b\n"
            + "                WHERE b.Country = a.Country\n"
            + "                  AND b.Population < a.Population\n"
            + "            )\n"
            + "            ORDER BY a.Name"
        );
        var sources = CreatePartitionedRangeSources();

        var table = CreateAndRunVirtualMachine(query, sources).RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(table, ("Name", typeof(string)));
        TableMaterializationTestHelper.AssertRowsInOrder(table, ["NULL_PART"], ["PL_LOW"]);
        var inspection = CompileSubqueryForInspection(query);
        Assert.Contains("PhysicalSortMergeJoin [LeftAntiSemi]", inspection.PhysicalPlanText);
        Assert.Contains("PredicateRangeAntiSemiJoin", inspection.PlanningText);
        Assert.Contains("RangeProbeNoMatch", inspection.ExecutionPlanText);
        AssertNoPerRowSubqueryExecution(inspection);
    }

    [TestMethod]
    public void WhenNestedExistsContainsPartitionedRangeCorrelation_ShouldRetainOuterRangeStrategyAndGuardInnerQuery()
    {
        const string query = (
            "\n"
            + "            SELECT a.Name FROM #A.entities() a\n"
            + "            WHERE EXISTS (\n"
            + "                SELECT b.City FROM #B.entities() b\n"
            + "                WHERE b.Country = a.Country\n"
            + "                  AND b.Population < a.Population\n"
            + "                  AND EXISTS (\n"
            + "                      SELECT c.City FROM #C.entities() c\n"
            + "                      WHERE c.City = b.City\n"
            + "                  )\n"
            + "            )\n"
            + "            ORDER BY a.Name"
        );
        var sources = CreatePartitionedRangeSources();
        sources["#C"] = [new BasicEntity { City = "P_SMALL" }];

        var table = CreateAndRunVirtualMachine(query, sources).RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(table, ("Name", typeof(string)));
        TableMaterializationTestHelper.AssertRowsInOrder(table, ["PL_MATCH"]);
        var inspection = CompileSubqueryForInspection(query);
        Assert.Contains("PhysicalSortMergeJoin [LeftSemi]", inspection.PhysicalPlanText);
        Assert.Contains("PredicateRangeSemiJoin", inspection.PlanningText);
        Assert.Contains("-> Apply", inspection.PlanningText);
        AssertNoPerRowSubqueryExecution(inspection);
    }

    [TestMethod]
    [DataRow("b.NullableValue < a.NullableValue")]
    [DataRow("b.NullableValue <= a.NullableValue")]
    [DataRow("b.NullableValue > a.NullableValue")]
    [DataRow("b.NullableValue >= a.NullableValue")]
    public void WhenRangeSemiUsesComparator_ShouldReturnExactBoundaryRows(string predicate)
    {
        var query =
            $"\n            SELECT a.Name FROM #A.entities() a\n            WHERE EXISTS (\n                SELECT b.City FROM #B.entities() b\n                WHERE b.Country = a.Country AND {predicate}\n            )\n            ORDER BY a.Name";
        var table = CreateAndRunVirtualMachine(query, CreateRangeMatrixSources())
            .RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(table, ("Name", typeof(string)));
        TableMaterializationTestHelper.AssertRowsInOrder(table, ExpectedRangeSemiRows(predicate));

        var inspection = CompileSubqueryForInspection(query);
        Assert.Contains("PredicateRangeSemiJoin", inspection.PlanningText);
        Assert.Contains("PhysicalSortMergeJoin [LeftSemi]", inspection.PhysicalPlanText);
        AssertNoPerRowSubqueryExecution(inspection);
    }

    [TestMethod]
    [DataRow("b.NullableValue < a.NullableValue")]
    [DataRow("b.NullableValue <= a.NullableValue")]
    [DataRow("b.NullableValue > a.NullableValue")]
    [DataRow("b.NullableValue >= a.NullableValue")]
    public void WhenRangeAntiSemiUsesComparator_ShouldReturnExactNonMatchingRows(string predicate)
    {
        var query =
            $"\n            SELECT a.Name FROM #A.entities() a\n            WHERE NOT EXISTS (\n                SELECT b.City FROM #B.entities() b\n                WHERE b.Country = a.Country AND {predicate}\n            )\n            ORDER BY a.Name";
        var table = CreateAndRunVirtualMachine(query, CreateRangeMatrixSources())
            .RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(table, ("Name", typeof(string)));
        TableMaterializationTestHelper.AssertRowsInOrder(table, ExpectedRangeAntiRows(predicate));

        var inspection = CompileSubqueryForInspection(query);
        Assert.Contains("PredicateRangeAntiSemiJoin", inspection.PlanningText);
        Assert.Contains("PhysicalSortMergeJoin [LeftAntiSemi]", inspection.PhysicalPlanText);
        AssertNoPerRowSubqueryExecution(inspection);
    }

    [TestMethod]
    [DataRow("b.NullableValue < a.NullableValue")]
    [DataRow("b.NullableValue <= a.NullableValue")]
    [DataRow("b.NullableValue > a.NullableValue")]
    [DataRow("b.NullableValue >= a.NullableValue")]
    public void WhenRangeScalarUsesComparator_ShouldReturnExactValueOrNull(string predicate)
    {
        var query =
            $"\n            SELECT a.Name, (\n                SELECT b.City FROM #B.entities() b\n                WHERE b.Country = a.Country AND {predicate}\n            ) AS MatchCity\n            FROM #A.entities() a\n            ORDER BY a.Name";
        var table = CreateAndRunVirtualMachine(query, CreateRangeMatrixSources())
            .RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(table, ("Name", typeof(string)), ("MatchCity", typeof(string)));
        TableMaterializationTestHelper.AssertRowsInOrder(table, ExpectedRangeScalarRows(predicate));

        var inspection = CompileSubqueryForInspection(query);
        Assert.Contains("ScalarRangeSingle", inspection.PlanningText);
        Assert.Contains("PhysicalSortMergeJoin [LeftSingle]", inspection.PhysicalPlanText);
        AssertNoPerRowSubqueryExecution(inspection);
    }

    private static object?[][] ExpectedRangeSemiRows(string predicate)
    {
        return predicate switch
        {
            "b.NullableValue < a.NullableValue" =>
            [
                ["ABOVE"],
            ],
            "b.NullableValue <= a.NullableValue" =>
            [
                ["ABOVE"],
                ["EQUAL"],
            ],
            "b.NullableValue > a.NullableValue" =>
            [
                ["BELOW"],
            ],
            "b.NullableValue >= a.NullableValue" =>
            [
                ["BELOW"],
                ["EQUAL"],
            ],
            _ => throw new ArgumentOutOfRangeException(nameof(predicate), predicate, null),
        };
    }

    private static object?[][] ExpectedRangeAntiRows(string predicate)
    {
        return predicate switch
        {
            "b.NullableValue < a.NullableValue" =>
            [
                ["BELOW"],
                ["EMPTY"],
                ["EQUAL"],
                ["NULL_PART"],
                ["NULL_RANGE"],
            ],
            "b.NullableValue <= a.NullableValue" =>
            [
                ["BELOW"],
                ["EMPTY"],
                ["NULL_PART"],
                ["NULL_RANGE"],
            ],
            "b.NullableValue > a.NullableValue" =>
            [
                ["ABOVE"],
                ["EMPTY"],
                ["EQUAL"],
                ["NULL_PART"],
                ["NULL_RANGE"],
            ],
            "b.NullableValue >= a.NullableValue" =>
            [
                ["ABOVE"],
                ["EMPTY"],
                ["NULL_PART"],
                ["NULL_RANGE"],
            ],
            _ => throw new ArgumentOutOfRangeException(nameof(predicate), predicate, null),
        };
    }

    private static object?[][] ExpectedRangeScalarRows(string predicate)
    {
        return predicate switch
        {
            "b.NullableValue < a.NullableValue" =>
            [
                ["ABOVE", "BOUNDARY"],
                ["BELOW", null],
                ["EMPTY", null],
                ["EQUAL", null],
                ["NULL_PART", null],
                ["NULL_RANGE", null],
            ],
            "b.NullableValue <= a.NullableValue" =>
            [
                ["ABOVE", "BOUNDARY"],
                ["BELOW", null],
                ["EMPTY", null],
                ["EQUAL", "BOUNDARY"],
                ["NULL_PART", null],
                ["NULL_RANGE", null],
            ],
            "b.NullableValue > a.NullableValue" =>
            [
                ["ABOVE", null],
                ["BELOW", "BOUNDARY"],
                ["EMPTY", null],
                ["EQUAL", null],
                ["NULL_PART", null],
                ["NULL_RANGE", null],
            ],
            "b.NullableValue >= a.NullableValue" =>
            [
                ["ABOVE", null],
                ["BELOW", "BOUNDARY"],
                ["EMPTY", null],
                ["EQUAL", "BOUNDARY"],
                ["NULL_PART", null],
                ["NULL_RANGE", null],
            ],
            _ => throw new ArgumentOutOfRangeException(nameof(predicate), predicate, null),
        };
    }

    private static Dictionary<string, IEnumerable<BasicEntity>> CreateRangeMatrixSources() =>
        new()
        {
            ["#A"] =
            [
                new BasicEntity
                {
                    Name = "ABOVE",
                    Country = "P",
                    NullableValue = 110,
                },
                new BasicEntity
                {
                    Name = "BELOW",
                    Country = "P",
                    NullableValue = 90,
                },
                new BasicEntity
                {
                    Name = "EMPTY",
                    Country = "E",
                    NullableValue = 100,
                },
                new BasicEntity
                {
                    Name = "EQUAL",
                    Country = "P",
                    NullableValue = 100,
                },
                new BasicEntity
                {
                    Name = "NULL_PART",
                    Country = null,
                    NullableValue = 100,
                },
                new BasicEntity
                {
                    Name = "NULL_RANGE",
                    Country = "P",
                    NullableValue = null,
                },
            ],
            ["#B"] =
            [
                new BasicEntity
                {
                    City = "BOUNDARY",
                    Country = "P",
                    NullableValue = 100,
                },
            ],
        };

    private static Dictionary<string, IEnumerable<BasicEntity>> CreatePartitionedRangeSources() =>
        new()
        {
            ["#A"] =
            [
                new BasicEntity
                {
                    Name = "PL_LOW",
                    Country = "PL",
                    Population = 50,
                },
                new BasicEntity
                {
                    Name = "PL_MATCH",
                    Country = "PL",
                    Population = 150,
                },
                new BasicEntity
                {
                    Name = "DE_MATCH",
                    Country = "DE",
                    Population = 150,
                },
                new BasicEntity
                {
                    Name = "NULL_PART",
                    Country = null,
                    Population = 150,
                },
            ],
            ["#B"] =
            [
                new BasicEntity
                {
                    City = "P_SMALL",
                    Country = "PL",
                    Population = 100,
                },
                new BasicEntity
                {
                    City = "D_SMALL",
                    Country = "DE",
                    Population = 100,
                },
                new BasicEntity
                {
                    City = "NULL_SMALL",
                    Country = null,
                    Population = 100,
                },
            ],
        };
}
