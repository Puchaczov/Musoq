using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Evaluator.Exceptions;
using Musoq.Evaluator.Tests.Schema.Basic;
using Musoq.Parser.Diagnostics;
using Musoq.Runtime.Exceptions;
using static Musoq.Evaluator.Tests.MusoqExceptionAssertions;

namespace Musoq.Evaluator.Tests;

public partial class SubqueryTests
{
    [TestMethod]
    [DataRow("Count(*)", true)]
    [DataRow("Sum(i.K)", false)]
    public void WhenRangeCorrelatedScalarAggregates_ShouldAggregateAllMatchingRows(string aggregate, bool count)
    {
        var sql =
            "select o.K,(select "
            + aggregate
            + " from values {(K:2),(K:2)} i where i.K>o.K) "
            + "from values {(K:1),(K:1),(K:2),(K:null)} o";
        using var compiled = CreateAndRunVirtualMachine(sql, CreateSingleSource());
        using var table = compiled.RunTable(TestContext.CancellationToken);

        if (count)
            TableMaterializationTestHelper.AssertRowsUnordered(table, [1, 2L], [1, 2L], [2, 0L], [null, 0L]);
        else
            TableMaterializationTestHelper.AssertRowsUnordered(table, [1, 4], [1, 4], [2, null], [null, null]);
    }

    [TestMethod]
    public void WhenRangeCorrelatedExistsProducesValue_ShouldUseBoundedRangeMarkProbe()
    {
        const string query = (
            "\n"
            + "            SELECT a.City,\n"
            + "                   EXISTS (\n"
            + "                       SELECT b.City FROM #B.entities() b\n"
            + "                       WHERE b.Population < a.Population\n"
            + "                   ) AS HasSmaller\n"
            + "            FROM #A.entities() a\n"
            + "            ORDER BY a.City"
        );
        var sources = CreateRangeCorrelationSources();

        var table = CreateAndRunVirtualMachine(query, sources).RunTable(TestContext.CancellationToken);
        TableMaterializationTestHelper.AssertColumns(table, ("City", typeof(string)), ("HasSmaller", typeof(bool)));
        TableMaterializationTestHelper.AssertRowsInOrder(table, ["HIGH", true], ["LOW", false], ["MID", true]);
        var inspection = CompileSubqueryForInspection(query);
        Assert.Contains(
            "SubqueryStrategy [SubqueryLoweringStrategy] _sq_1 -> PredicateRangeMark",
            inspection.PlanningText
        );
        Assert.Contains("PhysicalSortMergeJoin [LeftMark]", inspection.PhysicalPlanText);
        Assert.Contains("CreateRangeIndex", inspection.ExecutionPlanText);
        Assert.Contains("RangeProbe", inspection.ExecutionPlanText);
        Assert.Contains("Break", inspection.ExecutionPlanText);
        AssertNoPerRowSubqueryExecution(inspection);
    }

    [TestMethod]
    public void WhenRangeCorrelatedScalarHasZeroOrOneMatch_ShouldUseRangeSingleAndNullExtend()
    {
        const string query = (
            "\n"
            + "            SELECT a.City, (\n"
            + "                SELECT b.City FROM #B.entities() b\n"
            + "                WHERE b.Population < a.Population\n"
            + "            ) AS SmallerCity\n"
            + "            FROM #A.entities() a\n"
            + "            ORDER BY a.City"
        );
        var sources = new Dictionary<string, IEnumerable<BasicEntity>>
        {
            ["#A"] = [new BasicEntity("LOW", "X", 50), new BasicEntity("MID", "X", 150)],
            ["#B"] = [new BasicEntity("SMALL", "X", 100)],
        };

        var table = CreateAndRunVirtualMachine(query, sources).RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertRowsUnordered(table, new object?[] { "LOW", null }, ["MID", "SMALL"]);
        var inspection = CompileSubqueryForInspection(query);
        Assert.Contains(
            "SubqueryStrategy [SubqueryLoweringStrategy] _sq_1 -> ScalarRangeSingle",
            inspection.PlanningText
        );
        Assert.Contains("PhysicalSortMergeJoin [LeftSingle]", inspection.PhysicalPlanText);
        Assert.Contains("RangeProbeNoMatch", inspection.ExecutionPlanText);
        AssertNoPerRowSubqueryExecution(inspection);
    }

    [TestMethod]
    public void WhenRangeCorrelatedScalarHasMultipleMatches_ShouldThrowAtIndexedProbe()
    {
        const string query = (
            "\n"
            + "            SELECT a.City, (\n"
            + "                SELECT b.City FROM #B.entities() b\n"
            + "                WHERE b.Population < a.Population\n"
            + "            ) AS SmallerCity\n"
            + "            FROM #A.entities() a"
        );
        var sources = CreateRangeCorrelationSources();
        var vm = CreateAndRunVirtualMachine(query, sources);

        var exception = Assert.Throws<QueryExecutionException>(() =>
            _ = vm.RunTable(TestContext.CancellationToken).Count
        );

        AssertRuntimeError(exception, DiagnosticCode.MQ7016_ScalarSubqueryCardinalityViolation);
    }

    private static Dictionary<string, IEnumerable<BasicEntity>> CreateRangeCorrelationSources() =>
        new()
        {
            ["#A"] =
            [
                new BasicEntity("LOW", "X", 50),
                new BasicEntity("MID", "X", 150),
                new BasicEntity("HIGH", "X", 300),
            ],
            ["#B"] = [new BasicEntity("SMALL", "X", 100), new BasicEntity("MEDIUM", "X", 200)],
        };
}
