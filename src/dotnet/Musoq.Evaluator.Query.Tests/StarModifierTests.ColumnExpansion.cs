using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Evaluator.Tests.Schema.Basic;

namespace Musoq.Evaluator.Tests;

public partial class StarModifierTests
{
    [TestMethod]
    [DataRow("*")]
    [DataRow("q.*")]
    [DataRow("* like 'A'")]
    [DataRow("A")]
    public void WildcardOnCteShouldRetainAnExplicitlyProjectedArray(string projection)
    {
        var sql = $"with q as (select b.Array as A from #A.Entities() b) select {projection} from q";
        using var compiled = CreateAndRunVirtualMachine(sql, CreateSingleSource(new BasicEntity("Ada")));
        using var table = compiled.RunTable(TestContext.CancellationToken);
        TableMaterializationTestHelper.AssertColumns(table, ("A", typeof(int[])));
        TableMaterializationTestHelper.AssertRowsUnordered(table, [new[] { 0, 1, 2 }]);
    }

    [TestMethod]
    public void WildcardOnJoinedCteShouldKeepMissingRowsAndTheProjectedArray()
    {
        const string sql = """
            with q as (select 1 as K,b.Array as A from #A.Entities() b)
            select * like 'A' from values {(N:1),(N:2),(N:2)} l left join q r on l.N=r.K
            """;
        using var compiled = CreateAndRunVirtualMachine(sql, CreateSingleSource(new BasicEntity("Ada")));
        using var table = compiled.RunTable(TestContext.CancellationToken);
        TableMaterializationTestHelper.AssertColumns(table, ("A", typeof(int[])));
        TableMaterializationTestHelper.AssertRowsUnordered(table, [new[] { 0, 1, 2 }], [null], [null]);
    }

    [TestMethod]
    public void StarLikeWildcardShouldMatchLineFeedInColumnName()
    {
        AssertQueryRows("select * like 'A_B' from values { ([A\nB]: 7) } v", [7]);
    }

    [TestMethod]
    public void RepeatedStarsShouldKeepTheirOwnColumnFilters()
    {
        AssertQueryRows("select * like 'A',* like 'B' from values {(A:1,B:2)} v", [1, 2]);
    }

    [TestMethod]
    public void QualifiedWildcardShouldPreserveAnEarlierFullJoinProjection()
    {
        AssertQueryRows("select *,l.* like 'A' from values {(A:1,B:2)} l cross join values {(C:3)} r", [1, 2, 3, 1]);
    }

    [TestMethod]
    public void RepeatedWildcardReplacementsShouldRetainEachExpressionAndItsName()
    {
        const string sql = """
            select v.* replace (A+5 as A) rename (A as FirstA),
                   v.* replace (A+9 as A) rename (A as SecondA)
            from values {(A:1,B:2),(A:1,B:null)} v
            """;
        using var compiled = CreateAndRunVirtualMachine(sql, CreateSingleSource());
        using var table = compiled.RunTable(TestContext.CancellationToken);
        TableMaterializationTestHelper.AssertColumns(
            table,
            ("FirstA", typeof(int)),
            ("B", typeof(int?)),
            ("SecondA", typeof(int)),
            ("B", typeof(int?))
        );
        TableMaterializationTestHelper.AssertRowsUnordered(table, [6, 2, 10, 2], [6, null, 10, null]);
    }

    [TestMethod]
    public void StarLikeExactPatternShouldMatchTheWholeColumnName()
    {
        AssertQueryRows("select * like 'A' from values { (A: 1, [A\n]: 2) } v", [1]);
    }
}
