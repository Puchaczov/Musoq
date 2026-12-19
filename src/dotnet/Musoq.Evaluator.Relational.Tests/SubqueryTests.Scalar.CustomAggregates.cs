using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Musoq.Evaluator.Tests;

public partial class SubqueryTests
{
    [TestMethod]
    public void SumsOfTheSameInnerQueryBoundToDifferentColumnsShouldRemainDistinct()
    {
        const string query = """
            select Sum(case when o.H is null then null else
                       (select i.I from values {(I:1),(I:2)} i where i.I=o.K) end) as A,
                   Sum(case when o.H is null then null else
                       (select i.I from values {(I:1),(I:2)} i where i.I=o.H) end) as B
            from values {(K:1,H:2),(K:1,H:2),(K:2,H:2),(K:null,H:null)} o
            """;
        AssertQueryRows(query, [4, 6]);
    }

    [TestMethod]
    public void AggregateInputShouldEvaluateGuardedScalarCountForEachOuterRow()
    {
        const string query = """
            select Sum(case when o.K is not null then
                (select Count(*) from values {(K:1),(K:1),(K:2),(K:null)} i where i.K=o.K)
                else 1 end) as M from values {(K:1),(K:1),(K:2),(K:null)} o
            """;
        AssertQueryRows(query, [6L]);
    }

    [TestMethod]
    [DataRow("Count(*) + 1", 1L)]
    [DataRow("Count(*) + Count(b.K)", 0L)]
    [DataRow("Coalesce(Sum(b.K), 7)", 7)]
    public void CorrelatedScalarAggregate_ShouldEvaluateProjectionOnEmptyInput(string projection, object expected)
    {
        var sql = $$"""
            select (select {{projection}} from values { (K: 2) } b where b.K = a.K) as S
            from values { (K: 1) } a
            """;
        using var compiled = CreateAndRunVirtualMachine(sql, CreateSingleSource());
        using var result = compiled.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertRowsUnordered(result, [expected]);
    }

    [TestMethod]
    public void WhenScalarSubquery_HasCorrelatedCustomAggregate_ShouldGroupByCorrelationKey()
    {
        const string query = (
            "\n"
            + "            SELECT a.City, (\n"
            + "                SELECT CustomRowCount() FROM #B.entities() b\n"
            + "                WHERE b.Country = a.Country\n"
            + "            ) AS CountryRows\n"
            + "            FROM #A.entities() a"
        );

        var table = CreateAndRunVirtualMachine(query, CreateScalarSources()).RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(table, ("City", typeof(string)), ("CountryRows", typeof(long?)));
        TableMaterializationTestHelper.AssertRowsUnordered(table, ["WARSAW", 2L], ["BERLIN", 0L], ["PARIS", 1L]);

        var inspection = CompileSubqueryForInspection(query);
        Assert.Contains("PhysicalHashJoin [LeftSingle]", inspection.PhysicalPlanText);
        Assert.Contains("-> ScalarHashSingle", inspection.PlanningText);
        Assert.Contains("_sq_1_corr_0", inspection.PhysicalPlanText);
    }

    [TestMethod]
    public void WhenScalarSubquery_HasCorrelatedCustomEmptyAggregate_ShouldUseKernelEmptyResult()
    {
        const string query = (
            "\n"
            + "            SELECT a.City, (\n"
            + "                SELECT AggregateValues(b.City) FROM #B.entities() b\n"
            + "                WHERE b.Country = a.Country\n"
            + "            ) AS CountryCities\n"
            + "            FROM #A.entities() a"
        );

        var table = CreateAndRunVirtualMachine(query, CreateScalarSources()).RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(
            table,
            ("City", typeof(string)),
            ("CountryCities", typeof(string))
        );
        TableMaterializationTestHelper.AssertRowsUnordered(
            table,
            ["WARSAW", "KRAKOW,GDANSK"],
            ["BERLIN", string.Empty],
            ["PARIS", "PARIS"]
        );

        var inspection = CompileSubqueryForInspection(query);
        Assert.Contains("PhysicalHashJoin [LeftSingle]", inspection.PhysicalPlanText);
        Assert.Contains(
            "Musoq.Plugins.AggregateValuesStringKernel.Get(_sq_1HashEmptyState)",
            inspection.GeneratedCSharpCode
        );
    }

    [TestMethod]
    public void WhenScalarSubquery_HasCorrelatedCount_ShouldReturnZeroForMissingGroup()
    {
        const string query = (
            "\n"
            + "            SELECT a.City, (\n"
            + "                SELECT Count(b.City) FROM #B.entities() b\n"
            + "                WHERE b.Country = a.Country\n"
            + "            ) AS CountryRows\n"
            + "            FROM #A.entities() a"
        );

        var table = CreateAndRunVirtualMachine(query, CreateScalarSources()).RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(table, ("City", typeof(string)), ("CountryRows", typeof(long?)));
        TableMaterializationTestHelper.AssertRowsUnordered(table, ["WARSAW", 2L], ["BERLIN", 0L], ["PARIS", 1L]);
    }
}
