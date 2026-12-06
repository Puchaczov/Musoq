using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Musoq.Evaluator.Tests;

public sealed partial class JoinSemiAntiCrossJoinTests
{
    [TestMethod]
    [DataRow("semi")]
    [DataRow("anti")]
    public void MaterializedJoinShouldFindKeysFromEarlierCte(string join)
    {
        var sql = $$"""
            with rb as (select r.K from values {(K:1),(K:1),(K:null)} r),
                 m as (select l.K from values {(K:1),(K:1),(K:2),(K:null)} l {{join}} join rb r on l.K=r.K)
            select m.K from m
            """;
        using var table = RunJoinQuery(sql);
        if (join == "semi")
            TableMaterializationTestHelper.AssertRowsUnordered(table, [1], [1]);
        else
            TableMaterializationTestHelper.AssertRowsUnordered(table, [2], [null]);
    }

    [TestMethod]
    public void SemiJoin_WhenRightSideHasDuplicateMatches_ShouldReturnEachLeftRowOnce()
    {
        var table = RunJoinQuery("select a.Name from #A.entities() a semi join #B.entities() b on a.Id = b.Id");
        TableMaterializationTestHelper.AssertColumns(table, ("Name", typeof(string)));
        TableMaterializationTestHelper.AssertRowsUnordered(table, ["A1"], ["A3"]);
    }

    [TestMethod]
    public void AntiJoin_WhenRightSideHasMatches_ShouldReturnOnlyUnmatchedLeftRows()
    {
        var table = RunJoinQuery("select a.Name from #A.entities() a anti join #B.entities() b on a.Id = b.Id");
        TableMaterializationTestHelper.AssertColumns(table, ("Name", typeof(string)));
        TableMaterializationTestHelper.AssertRowsUnordered(table, ["A2"]);
    }

    [TestMethod]
    public void SemiJoin_WhenEquiPredicateHasResidual_ShouldRespectResidualPredicate()
    {
        var query =
            "select a.Name from #A.entities() a semi join #B.entities() b on a.Id = b.Id and b.Population > 100";
        var table = RunJoinQuery(query);
        TableMaterializationTestHelper.AssertColumns(table, ("Name", typeof(string)));
        TableMaterializationTestHelper.AssertRowsUnordered(table, ["A3"]);
    }

    [TestMethod]
    public void AntiJoin_WhenEquiPredicateHasResidual_ShouldRespectResidualPredicate()
    {
        var query =
            "select a.Name from #A.entities() a anti join #B.entities() b on a.Id = b.Id and b.Population > 100";
        var table = RunJoinQuery(query);
        TableMaterializationTestHelper.AssertColumns(table, ("Name", typeof(string)));
        TableMaterializationTestHelper.AssertRowsUnordered(table, ["A1"], ["A2"]);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void SemiJoin_WhenPredicateIsNonEqui_ShouldUseNestedLoopSemantics(bool useSortMergeJoin)
    {
        var query = "select a.Name from #A.entities() a semi join #B.entities() b on a.Population > b.Population";
        var table = RunJoinQuery(query, new CompilationOptions(useSortMergeJoin: useSortMergeJoin));
        TableMaterializationTestHelper.AssertColumns(table, ("Name", typeof(string)));
        TableMaterializationTestHelper.AssertRowsUnordered(table, ["A1"], ["A3"]);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void AntiJoin_WhenPredicateIsNonEqui_ShouldUseNestedLoopSemantics(bool useSortMergeJoin)
    {
        var query = "select a.Name from #A.entities() a anti join #B.entities() b on a.Population > b.Population";
        var table = RunJoinQuery(query, new CompilationOptions(useSortMergeJoin: useSortMergeJoin));
        TableMaterializationTestHelper.AssertColumns(table, ("Name", typeof(string)));
        TableMaterializationTestHelper.AssertRowsUnordered(table, ["A2"]);
    }
}
