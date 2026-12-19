using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Evaluator.Tests.Schema.Basic;

namespace Musoq.Evaluator.Tests;

public partial class SubqueryTests
{
    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void BoundSubqueryInACteShouldReadAnEarlierCte(bool parallelCtes)
    {
        const string query = """
            with innerRows as (select v.V from values {(V:1),(V:2),(V:2),(V:null)} v),
                 carried as (select o.K,case when o.K is not null then
                                    (select Count(*) from innerRows i where i.V<=o.K)
                                    else 0L end as S
                             from values {(K:1),(K:2),(K:2),(K:null)} o)
            select c.K,c.S from carried c
            """;
        using var compiled = CreateAndRunVirtualMachine(
            query,
            new Dictionary<string, IEnumerable<BasicEntity>>(),
            new CompilationOptions(useCteParallelization: parallelCtes)
        );
        using var table = compiled.RunTable(TestContext.CancellationToken);
        TableMaterializationTestHelper.AssertRowsUnordered(table, [1, 1L], [2, 3L], [2, 3L], [null, 0L]);
    }
}
