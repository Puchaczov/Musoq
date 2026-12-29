using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Evaluator.Tests.Schema.Generic;

namespace Musoq.Evaluator.Tests;

[TestClass]
public sealed class StoredArithmeticProjectionTests : GenericEntityTestBase
{
    public sealed record Sample(int Id, int K);

    [TestMethod]
    [DataRow(0)]
    [DataRow(1)]
    [DataRow(32)]
    [DataRow(63)]
    [DataRow(64)]
    public void FilteredArithmeticPreservesMatchingLanesAndPartialTail(int threshold)
    {
        const string sql = """
            param(cutoff: int);
            with samples as (
                select a.Id as Id, b.K as K from #schema.first() a inner join #schema.second() b on a.Id = b.Id
            )
            select r.Id as Id, r.K * 2 + r.Id - 17 as Score from samples r where r.K >= $cutoff
            """;
        var rows = Enumerable.Range(0, 1031).Select(i => new Sample(i, (i * 13 + 19) % 64)).ToArray();
        using var query = CreateAndRunVirtualMachine(sql, rows, rows.Reverse().ToArray());
        query.TypedParameters.Set("cutoff", threshold);
        using var table = query.RunTable(TestContext.CancellationToken);

        var expected = rows.Where(r => r.K >= threshold).Select(r => (r.Id, r.K * 2 + r.Id - 17)).ToArray();
        CollectionAssert.AreEqual(expected, table.Select(r => (r.GetValue<int>(0), r.GetValue<int>(1))).ToArray());
    }
}
