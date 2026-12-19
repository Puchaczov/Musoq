using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Musoq.Evaluator.Tests;

public partial class SetsOperatorsTests
{
    [TestMethod]
    public void CorrelatedApplyShouldSortAndPageEachSetBeforeAssigningOrdinality()
    {
        const string sql = """
            select o.G,d.V,d.Ordinal from values {(G:1),(G:2),(G:3),(G:3)} o outer apply (
                select i.G as G,i.V as V from values {(G:1,V:2),(G:2,V:5)} i where i.G=o.G
                union all select j.G,j.V from values {(G:1,V:4),(G:2,V:3)} j where j.G=o.G
                order by 0-V take 1) d with ordinality
            """;
        AssertQueryRows(sql, [1, 4, 0], [2, 5, 0], [3, null, null], [3, null, null]);
    }

    [TestMethod]
    public void ComputedSetOrderShouldPreserveDuplicateColumnLabelsAndCollectionValues()
    {
        const string sql = """
            let nums: int[] = array {4,9};
            select a.N as A,a.M as A,$nums as Items,a.M as X from values {(N:10,M:1)} a
            union all select b.N,b.M,$nums,b.M from values {(N:20,M:2)} b order by 0-X
            """;
        using var compiled = CreateAndRunVirtualMachine(sql, CreateSingleSource());
        using var table = compiled.RunTable(TestContext.CancellationToken);
        TableMaterializationTestHelper.AssertColumns(
            table,
            ("A", typeof(int)),
            ("A", typeof(int)),
            ("Items", typeof(int[])),
            ("X", typeof(int))
        );
        TableMaterializationTestHelper.AssertRowsInOrder(table, [20, 2, new[] { 4, 9 }, 2], [10, 1, new[] { 4, 9 }, 1]);
    }

    [TestMethod]
    public void CorrelatedSetShouldSortWithinEachOuterBindingBeforeItTakesOneRow()
    {
        const string sql = """
            select o.K,(select i.N as X from values {(G:1,N:1),(G:2,N:7)} i where i.G=o.K
                        union all select j.N from values {(G:1,N:4),(G:2,N:5)} j where j.G=o.K
                        order by 0-X take 1) as Pick from values {(K:1),(K:2),(K:3),(K:3)} o
            """;
        AssertQueryRows(sql, [1, 4], [2, 7], [3, null], [3, null]);
    }

    [TestMethod]
    [DataRow("0-X")]
    [DataRow("(select X from values {(D:1)} t) desc")]
    [DataRow("(select t.D from values {(D:1)} t),X desc")]
    public void SetResultShouldEvaluateItsOrderExpressionsInTheCombinedRowScope(string order)
    {
        var sql = $"select N as X from values {{(N:1)}} a union all select M from values {{(M:2)}} b order by {order}";
        using var compiled = CreateAndRunVirtualMachine(sql, CreateSingleSource());
        using var table = compiled.RunTable(TestContext.CancellationToken);
        TableMaterializationTestHelper.AssertRowsInOrder(table, [2], [1]);
    }

    [TestMethod]
    public void SetResultShouldEvaluateCoalescedOrderKeyBeforePaging()
    {
        const string sql = """
            select a.K as X from values {(K:2),(K:1)} a union all select b.K from values {(K:null),(K:3),(K:1)} b
            order by (X ?? 99) desc skip 1 take 3
            """;
        using var compiled = CreateAndRunVirtualMachine(sql, CreateSingleSource());
        using var table = compiled.RunTable(TestContext.CancellationToken);
        TableMaterializationTestHelper.AssertRowsInOrder(table, [3], [2], [1]);
    }
}
