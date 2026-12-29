using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Evaluator.Tests.Schema.Generic;

namespace Musoq.Evaluator.Tests;

[TestClass]
public sealed class IntegerOrderBoundaryTests : GenericEntityTestBase
{
    public sealed record Sample(int Id, int K);

    [TestMethod]
    [DataRow(4095, false)]
    [DataRow(4096, true)]
    [DataRow(4097, false)]
    [DataRow(8193, true)]
    [DataRow(65537, false)]
    public void DisorderAcrossAllFourBytesSortsEqualKeysInInputOrder(int count, bool descending)
    {
        int[] keys = [0, int.MinValue, 0x12345678, -257, int.MaxValue, 256, 0x10000, -1, 0x1000000, -65535];
        var rows = Enumerable
            .Range(0, count)
            .Select(i => new Sample(i, i % 3 == 0 ? unchecked(i * 1664525 + 1013904223) : keys[i % keys.Length]))
            .ToArray();
        AssertOrder(rows, descending);
    }

    [TestMethod]
    [DataRow(0, false)]
    [DataRow(1, true)]
    [DataRow(1025, false)]
    [DataRow(1025, true)]
    [DataRow(8193, false)]
    [DataRow(8193, true)]
    public void LastKeyInversionPreservesEarlierPeersAndHandlesSignedExtremes(int count, bool descending)
    {
        var rows = Enumerable
            .Range(0, count)
            .Select(i =>
            {
                int key =
                    i == count - 1 ? int.MinValue
                    : i >= count - 4 ? int.MaxValue
                    : (i / 7) - 100;
                return new Sample(i, descending ? ~key : key);
            })
            .ToArray();
        AssertOrder(rows, descending);
    }

    private void AssertOrder(Sample[] rows, bool descending)
    {
        string direction = descending ? "desc" : "asc";
        using var query = CreateAndRunVirtualMachine(
            $"select r.Id as Id from #schema.first() r order by r.K {direction}",
            rows,
            Array.Empty<Sample>()
        );
        using var table = query.RunTable(TestContext.CancellationToken);

        var sorted = descending ? rows.OrderByDescending(row => row.K) : rows.OrderBy(row => row.K);
        CollectionAssert.AreEqual(
            sorted.Select(row => row.Id).ToArray(),
            table.Select(row => row.GetValue<int>(0)).ToArray()
        );
    }
}
