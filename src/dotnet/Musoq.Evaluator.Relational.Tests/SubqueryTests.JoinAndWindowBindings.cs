using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Evaluator.Tests.Schema.Basic;

namespace Musoq.Evaluator.Tests;

public partial class SubqueryTests
{
    [TestMethod]
    [DataRow("exists(select i.K from values {(K:1),(K:2),(K:null)} i where i.K=l.K and i.K=r.K)")]
    [DataRow("r.K in (select i.K from values {(K:1),(K:2),(K:null)} i where i.K=l.K)")]
    [DataRow("(select Count(*) from values {(K:1),(K:2),(K:null)} i where i.K=l.K and i.K=r.K)>0")]
    public void JoinPredicateSubqueryShouldSeeBothCandidateRows(string predicate)
    {
        var sql =
            "select l.K as L,r.K as R from values {(K:1),(K:1),(K:3),(K:null)} l "
            + "left join values {(K:1),(K:1),(K:2),(K:null)} r on "
            + predicate;
        AssertQueryRows(sql, [1, 1], [1, 1], [1, 1], [1, 1], [3, null], [null, null]);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void RankingWindowShouldOrderByGuardedScalarCount(bool named)
    {
        const string keys =
            "order by case when o.K is not null then (select Count(*) from values {(K:1),(K:1),(K:null)} i where i.K=o.K) else 1 end desc";
        var sql =
            "select o.K,Rank() over "
            + (named ? "w" : $"({keys})")
            + " as M from values {(K:1),(K:1),(K:2),(K:null)} o"
            + (named ? $" window w as ({keys})" : string.Empty);

        using var compiled = CreateAndRunVirtualMachine(sql, new Dictionary<string, IEnumerable<BasicEntity>>());
        using var table = compiled.RunTable(TestContext.CancellationToken);
        TableMaterializationTestHelper.AssertRowsUnordered(table, [1, 1L], [1, 1L], [2, 4L], [null, 3L]);
    }
}
