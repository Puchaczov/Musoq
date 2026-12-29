using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Evaluator.Tests.Schema.Generic;

namespace Musoq.Evaluator.Tests;

[TestClass]
public sealed class StoredNumericFilterTests : GenericEntityTestBase
{
    private const string Source =
        "with samples as (select a.Id as Id, b.Value as Value, b.Bound as Bound from #schema.first() a inner join #schema.second() b on a.Id = b.Id) ";

    public sealed record Sample(int Id, double? Value, double? Bound);

    [TestMethod]
    [DataRow(0)]
    [DataRow(1)]
    [DataRow(50)]
    [DataRow(99)]
    [DataRow(100)]
    public void NullTestsAndProjectionKeepIndependentValidityAcrossStorageChunks(int percent)
    {
        var rows = Enumerable
            .Range(0, percent == 50 ? 65_537 : 2051)
            .Select(i => new Sample(i, i % 100 < percent ? null : i, i % 64 is 0 or 63 ? null : i % 9))
            .ToArray();
        const string sql =
            Source
            + "select r.Id as Id, r.Value as V, r.Bound as B from samples r where r.Value is null or (r.Value >= 12 and r.Bound is not null)";
        using var query = CreateAndRunVirtualMachine(sql, rows, rows.Reverse().ToArray());
        using var table = query.RunTable(TestContext.CancellationToken);

        var expected = rows.Where(r => !r.Value.HasValue || (r.Value >= 12 && r.Bound.HasValue)).ToArray();
        var actual = table
            .Select(r => new Sample(r.GetValue<int>(0), r.GetValue<double?>(1), r.GetValue<double?>(2)))
            .ToArray();
        CollectionAssert.AreEqual(expected, actual);
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(1)]
    [DataRow(2)]
    [DataRow(3)]
    [DataRow(4)]
    [DataRow(7)]
    [DataRow(8)]
    [DataRow(9)]
    [DataRow(63)]
    [DataRow(64)]
    [DataRow(65)]
    [DataRow(1024)]
    [DataRow(1025)]
    public void StoredComparisonPreservesUnknownNaNAndSignedZeroAcrossBatchBoundaries(int count)
    {
        double?[] values = [null, double.NaN, -0.0d, +0.0d, double.NegativeInfinity, double.PositiveInfinity, -3d, 7d];
        var rows = Enumerable.Range(0, count).Select(i => new Sample(i, values[i % 8], values[(i / 8) % 8])).ToArray();
        const string sql =
            Source
            + "select r.Id as Id, r.Value as Value from samples r where (r.Value <> r.Bound or r.Value is null) and (r.Id >= 0 and r.Bound is not null)";
        using var query = CreateAndRunVirtualMachine(sql, rows, rows.Reverse().ToArray());
        using var result = query.RunTable(TestContext.CancellationToken);
        var actual = result.ToArray();
        var expected = rows.Where(r => r.Bound.HasValue && (!r.Value.HasValue || r.Value.Value != r.Bound.Value))
            .ToArray();
        Assert.HasCount(expected.Length, actual);
        for (var index = 0; index < actual.Length; index++)
        {
            Assert.AreEqual(expected[index].Id, actual[index].GetValue<int>(0));
            var value = actual[index].GetValue<double?>(1);
            Assert.AreEqual(expected[index].Value.HasValue, value.HasValue);
            Assert.AreEqual(
                BitConverter.DoubleToInt64Bits(expected[index].Value.GetValueOrDefault()),
                BitConverter.DoubleToInt64Bits(value.GetValueOrDefault())
            );
        }
    }
}
