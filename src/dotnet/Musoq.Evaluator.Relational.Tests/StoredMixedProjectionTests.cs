using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Evaluator.Tests.Schema.Generic;

namespace Musoq.Evaluator.Tests;

[TestClass]
public sealed class StoredMixedProjectionTests : GenericEntityTestBase
{
    public sealed record Sample(int Id, string? Label, int Score);

    [TestMethod]
    [DataRow(63)]
    [DataRow(64)]
    [DataRow(65)]
    [DataRow(1025)]
    public void RebindingBoundsKeepsNullLabelsAndOrderAcrossBatches(int count)
    {
        const string sql = """
            param(lowerBound: int, upperBound: int);
            with samples as (
                select a.Id as Id, a.Label as Label, b.Score as Score
                from #schema.first() a inner join #schema.second() b on a.Id = b.Id
            )
            select r.Id as Id, r.Label as Label from samples r
            where r.Score >= $lowerBound and r.Score < $upperBound
            """;
        var rows = Enumerable
            .Range(0, count)
            .Select(i => new Sample(i, i % 7 == 0 ? null : "label" + i % 4, i % 19))
            .ToArray();
        using var query = CreateAndRunVirtualMachine(sql, rows, rows.Reverse().ToArray());

        foreach (var (lower, upper) in new[] { (3, 17), (0, 0), (0, 20) })
        {
            query.TypedParameters.Set("lowerBound", lower);
            query.TypedParameters.Set("upperBound", upper);
            using var table = query.RunTable(TestContext.CancellationToken);
            var expected = rows.Where(r => r.Score >= lower && r.Score < upper).Select(r => (r.Id, r.Label)).ToArray();
            CollectionAssert.AreEqual(
                expected,
                table.Select(r => (r.GetValue<int>(0), r.GetValue<string?>(1))).ToArray()
            );
        }
    }
}
