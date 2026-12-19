using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Evaluator.Tests.Schema.Basic;

namespace Musoq.Evaluator.Tests;

public partial class SubqueryTests
{
    [TestMethod]
    public void WhenScalarUsesEqualityAndRangeCorrelation_ShouldProbeOnlyItsPartition()
    {
        const string query = (
            "\n"
            + "            SELECT a.Name, (\n"
            + "                SELECT b.City FROM #B.entities() b\n"
            + "                WHERE b.Country = a.Country\n"
            + "                  AND b.Population < a.Population\n"
            + "            ) AS SmallerCity\n"
            + "            FROM #A.entities() a\n"
            + "            ORDER BY a.Name"
        );
        var table = CreateAndRunVirtualMachine(query, CreatePartitionedRangeSources())
            .RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(table, ("Name", typeof(string)), ("SmallerCity", typeof(string)));
        TableMaterializationTestHelper.AssertRowsInOrder(
            table,
            ["DE_MATCH", "D_SMALL"],
            new object?[] { "NULL_PART", null },
            new object?[] { "PL_LOW", null },
            ["PL_MATCH", "P_SMALL"]
        );

        var inspection = CompileSubqueryForInspection(query);
        Assert.Contains("PhysicalSortMergeJoin [LeftSingle]", inspection.PhysicalPlanText);
        Assert.Contains("[partitions:", inspection.PhysicalPlanText);
        Assert.Contains("ScalarRangeSingle", inspection.PlanningText);
        Assert.Contains("CreateRangeIndex", inspection.ExecutionPlanText);
        AssertNoPerRowSubqueryExecution(inspection);
    }

    [TestMethod]
    public void WhenRangeMarkUsesCompositeNullablePartition_ShouldPreserveSqlNullSemantics()
    {
        const string query = (
            "\n"
            + "            SELECT a.Name,\n"
            + "                   EXISTS (\n"
            + "                       SELECT b.Name FROM #B.entities() b\n"
            + "                       WHERE b.Country = a.Country\n"
            + "                         AND b.City = a.City\n"
            + "                         AND b.NullableValue < a.NullableValue\n"
            + "                   ) AS HasEarlier\n"
            + "            FROM #A.entities() a\n"
            + "            ORDER BY a.Name"
        );
        var sources = new Dictionary<string, IEnumerable<BasicEntity>>
        {
            ["#A"] =
            [
                new BasicEntity
                {
                    Name = "MATCH",
                    Country = "P",
                    City = "C",
                    NullableValue = 20,
                },
                new BasicEntity
                {
                    Name = "NULL_PART",
                    Country = null,
                    City = "C",
                    NullableValue = 20,
                },
                new BasicEntity
                {
                    Name = "NULL_RANGE",
                    Country = "P",
                    City = "C",
                    NullableValue = null,
                },
                new BasicEntity
                {
                    Name = "WRONG_COMPOSITE",
                    Country = "P",
                    City = "D",
                    NullableValue = 20,
                },
            ],
            ["#B"] =
            [
                new BasicEntity
                {
                    Name = "P_C",
                    Country = "P",
                    City = "C",
                    NullableValue = 10,
                },
                new BasicEntity
                {
                    Name = "NULL_C",
                    Country = null,
                    City = "C",
                    NullableValue = 10,
                },
                new BasicEntity
                {
                    Name = "P_D",
                    Country = "P",
                    City = "D",
                    NullableValue = null,
                },
            ],
        };

        var table = CreateAndRunVirtualMachine(query, sources).RunTable(TestContext.CancellationToken);
        TableMaterializationTestHelper.AssertColumns(table, ("Name", typeof(string)), ("HasEarlier", typeof(bool)));
        TableMaterializationTestHelper.AssertRowsInOrder(
            table,
            ["MATCH", true],
            ["NULL_PART", false],
            ["NULL_RANGE", false],
            ["WRONG_COMPOSITE", false]
        );

        var inspection = CompileSubqueryForInspection(query);
        Assert.Contains("ValueTuple<string, string>?", inspection.GeneratedCSharpCode);
        Assert.DoesNotContain("CreateAsOfEqualityKey", inspection.GeneratedCSharpCode);
        Assert.Contains("PredicateRangeMark", inspection.PlanningText);
        AssertNoPerRowSubqueryExecution(inspection);
    }
}
