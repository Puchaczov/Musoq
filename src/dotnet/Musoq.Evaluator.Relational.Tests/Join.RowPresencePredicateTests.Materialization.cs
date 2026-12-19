using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Musoq.Evaluator.Tests;

public partial class JoinRowPresencePredicateTests
{
    [TestMethod]
    [DataRow("z.K=r.K", false)]
    [DataRow("z.K is not distinct from r.K", true)]
    public void MissingJoinRowShouldSupplyTypedNullToCorrelatedPredicate(string comparison, bool missingMatches)
    {
        var query = $$"""
            with rb as (select v.K from values {(K:1),(K:1),(K:null)} v)
            select o.K as L,r.K as R,case when o.K is not null then
                exists(select z.K from rb z where {{comparison}}) else false end as E
            from values {(K:1),(K:1),(K:2),(K:null)} o left join rb r on o.K=r.K
            """;
        AssertQueryRows(
            query,
            [1, 1, true],
            [1, 1, true],
            [1, 1, true],
            [1, 1, true],
            [2, null, missingMatches],
            [null, null, false]
        );
    }

    [TestMethod]
    [DataRow("r.V ?? 8")]
    [DataRow("case when r.V is null then 8 else r.V end")]
    public void CoalescingAnOuterJoinedIntegerShouldKeepMatchesAndSupplyMissingValues(string value)
    {
        var query =
            "select l.K,"
            + value
            + " as V from values {(K:1),(K:1),(K:2),(K:3),(K:null)} l "
            + "left join values {(K:1,V:7),(K:1,V:7),(K:2,V:9)} r on l.K=r.K";
        AssertQueryRows(query, [1, 7], [1, 7], [1, 7], [1, 7], [2, 9], [3, 8], [null, 8]);
    }

    [TestMethod]
    [DataRow("case when r.K is null then 0 else r.K end")]
    [DataRow("case when r.K is not null then r.K else 0 end")]
    [DataRow("r.K ?? 0")]
    public void GuardedOuterJoinValuesShouldRetainTheirResultTypeInACte(string value)
    {
        var query =
            "with q as (select l.Id as L,r.Id as R,"
            + value
            + " as Z from values {(Id:1,K:1),(Id:1,K:1),(Id:2,K:2),(Id:3,K:null)} l "
            + "left join values {(Id:4,K:1),(Id:4,K:1),(Id:5,K:3),(Id:6,K:null)} r on l.K=r.K) "
            + "select q.L,q.R,q.Z from q";
        AssertQueryRows(query, [1, 4, 1], [1, 4, 1], [1, 4, 1], [1, 4, 1], [2, null, 0], [3, null, 0]);
    }

    private const string DuplicateLeftJoin =
        " from values { (K:1),(K:2) } a left join values { (K:1),(K:1) } b on a.K=b.K";

    [TestMethod]
    [DataRow("select b is missing from values {(D:1)} t")]
    [DataRow("select (select b is missing from values {(D:1)} u) from values {(D:1)} t")]
    public void ScalarSubqueryShouldCaptureOuterRowPresenceAcrossQueryBlocks(string body)
    {
        var sql = $"select ({body}) as P from values {{(K:1)}} a left join values {{(N:2)}} b on a.K=b.N";
        AssertQueryRows(sql, [true]);
    }

    [TestMethod]
    public void CorrelatedPresenceShouldDistinguishAllNullMatchesFromAbsentRows()
    {
        const string sql = """
            select a.K from values {(K:1),(K:2),(K:2)} a left join values {(N:null),(N:null)} b on a.K=1
            where exists (select t.D from values {(D:1)} t where b is missing)
            """;
        AssertQueryRows(sql, [2], [2]);
    }

    [TestMethod]
    [DataRow(1)]
    [DataRow(2)]
    public void ASecondLeftJoinPreservesTheAbsenceOfAnEarlierSource(int secondKey)
    {
        var sql =
            "select b is present as P from values { (K:1) } a left join values { (K:2) } b on a.K=b.K"
            + $" left join values {{ (K:{secondKey}) }} c on a.K=c.K";
        using var query = CreateAndRunVirtualMachine(sql, CreateSingleSource());
        using var result = query.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertRowsUnordered(result, [false]);
    }

    [TestMethod]
    public void GroupedPresenceReadsTheJoinedRowCarrier()
    {
        const string sql = "select b is present as P,Count(*) as N" + DuplicateLeftJoin + " group by b is present";
        using var query = CreateAndRunVirtualMachine(sql, CreateSingleSource());
        using var result = query.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertRowsUnordered(result, [true, 2L], [false, 1L]);
    }

    [TestMethod]
    public void WindowPartitionReadsTheOptionalSideOfEachJoinRow()
    {
        const string sql = "select a.K,Count(*) over (partition by b is present) as N" + DuplicateLeftJoin;
        using var query = CreateAndRunVirtualMachine(sql, CreateSingleSource());
        using var result = query.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertRowsUnordered(result, [1, 2L], [1, 2L], [2, 1L]);
    }

    [TestMethod]
    public void WindowFilterCountsOnlyPresentJoinRows()
    {
        const string sql = "select Count(*) filter (where b is present) over () as N" + DuplicateLeftJoin;
        using var query = CreateAndRunVirtualMachine(sql, CreateSingleSource());
        using var result = query.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertRowsUnordered(result, [2L], [2L], [2L]);
    }

    [TestMethod]
    public void FullJoinProjectsBothStoredPresenceKeys()
    {
        const string sql =
            "select a is present as L,b is present as R,Count(*) as N from values { (K:1),(K:2) } a"
            + " full join values { (K:1),(K:3) } b on a.K=b.K group by a is present,b is present";
        using var query = CreateAndRunVirtualMachine(sql, CreateSingleSource());
        using var result = query.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertRowsUnordered(
            result,
            [true, true, 1L],
            [true, false, 1L],
            [false, true, 1L]
        );
    }
}
