using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Evaluator.Tests.Schema.Basic;

namespace Musoq.Evaluator.Tests;

public partial class QualifyTests
{
    [TestMethod]
    [DataRow("qualify Count(*) over (partition by o.K)>1")]
    [DataRow("window w as (partition by o.K) qualify Count(*) over w>1")]
    public void QualifyShouldCountDuplicateRowsBeforeDistinctProjection(string clause)
    {
        var sql = "select distinct o.K as X from values {(K:1),(K:1),(K:2),(K:null),(K:null)} o " + clause;
        using var compiled = CreateAndRunVirtualMachine(sql, CreateSingleSource());
        using var table = compiled.RunTable(TestContext.CancellationToken);
        TableMaterializationTestHelper.AssertRowsUnordered(table, [1], [null]);
    }

    [TestMethod]
    public void WhenQualifyWithOrderBySkipTake_ShouldPageAfterFilteringAndOrdering()
    {
        var query = (
            "\n"
            + "            select Name, RowNumber() over (order by Name) as rn\n"
            + "            from #A.Entities()\n"
            + "            qualify RowNumber() over (order by Name) <= 4\n"
            + "            order by rn desc\n"
            + "            skip 1\n"
            + "            take 2"
        );

        var sources = CreateSingleSource(
            new BasicEntity("Eve"),
            new BasicEntity("Charlie"),
            new BasicEntity("Alice"),
            new BasicEntity("Bob"),
            new BasicEntity("Diana")
        );

        var vm = CreateAndRunVirtualMachine(query, sources);
        var table = vm.RunTable(TestContext.CancellationToken);

        TableMaterializationTestHelper.AssertColumns(table, ("Name", typeof(string)), ("rn", typeof(long)));
        TableMaterializationTestHelper.AssertRowsInOrder(table, ["Charlie", 3L], ["Bob", 2L]);
    }
}
