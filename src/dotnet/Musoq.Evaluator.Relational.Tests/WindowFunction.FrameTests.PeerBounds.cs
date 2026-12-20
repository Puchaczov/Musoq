using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Evaluator.Exceptions;
using Musoq.Evaluator.Tests.Schema.Basic;
using Musoq.Runtime.Exceptions;

namespace Musoq.Evaluator.Tests;

public partial class WindowFunctionFrameTests
{
    [TestMethod]
    public void RunningPeersCanShareBoundsAcrossPartitionsWithDifferentOffsets()
    {
        const string frame = "over (partition by Country order by NullableValue desc nulls last)";
        var sql =
            $"select Id, Sum(Population) {frame} as Total, Count(Population) {frame} as Seen from #A.Entities() order by Id";
        var rows = CreateSingleSource(
            new BasicEntity("a")
            {
                Id = 1,
                Country = "x",
                NullableValue = null,
                Population = 4,
            },
            new BasicEntity("b")
            {
                Id = 2,
                Country = "y",
                NullableValue = 5,
                Population = 2,
            },
            new BasicEntity("c")
            {
                Id = 3,
                Country = "x",
                NullableValue = 3,
                Population = 1,
            },
            new BasicEntity("d")
            {
                Id = 4,
                Country = "y",
                NullableValue = 5,
                Population = 8,
            },
            new BasicEntity("e")
            {
                Id = 5,
                Country = "x",
                NullableValue = null,
                Population = 16,
            }
        );
        using var query = CreateAndRunVirtualMachine(sql, rows);
        for (var i = 0; i < 2; ++i)
            TableMaterializationTestHelper.AssertRowsInOrder(
                query.RunTable(TestContext.CancellationToken),
                [1, 21m, 3L],
                [2, 10m, 2L],
                [3, 1m, 1L],
                [4, 10m, 2L],
                [5, 21m, 3L]
            );
    }

    [TestMethod]
    [DataRow(false, false)]
    [DataRow(true, false)]
    [DataRow(true, true)]
    public void WidePeerFramesShareBoundsAcrossSumAndCount(bool descending, bool mixed)
    {
        var input = Enumerable
            .Range(0, 96)
            .Select(i => new BasicEntity($"row{i}")
            {
                Id = i,
                Country = i < 80 ? "large" : "small",
                NullableValue = i % 23 == 0 ? null : i / 2 * 3,
                Population = mixed && i % 3 == 0 ? -0.75m : i + 1,
            })
            .Reverse()
            .ToArray();
        var order = descending ? "desc" : "asc";
        var frame =
            $"over (partition by Country order by NullableValue {order} nulls last range between 1 following and 64 following)";
        var fields = $"Sum(Population) {frame} as Total, Count(Population) {frame} as Present";
        var sql = $"select Id, {fields} from #A.Entities() order by Id";
        using var query = CreateAndRunVirtualMachine(sql, CreateSingleSource(input));
        var table = query.RunTable(TestContext.CancellationToken);
        Assert.AreEqual(input.Length, table.Count);
        foreach (var row in input)
        {
            var peers = input
                .Where(other =>
                    row.Country == other.Country
                    && (
                        row.NullableValue is null
                            ? other.NullableValue is null
                            : (other.NullableValue - row.NullableValue) * (descending ? -1 : 1) is >= 1 and <= 64
                    )
                )
                .ToArray();
            Assert.AreEqual(row.Id, table[row.Id].GetValue<int>(0));
            Assert.AreEqual(
                peers.Length == 0 ? (decimal?)null : peers.Sum(p => p.Population),
                table[row.Id].GetValue<decimal?>(1)
            );
            Assert.AreEqual(peers.LongLength, table[row.Id].GetValue<long>(2));
        }
    }

    [TestMethod]
    public void WidePeerSumPreservesOverflowAndCancellation()
    {
        const string sql =
            "select Sum(Population) over (order by Id range between 64 preceding and current row) as Total from #A.Entities()";
        var rows = CreateSingleSource(
            Enumerable
                .Range(0, 64)
                .Select(i => new BasicEntity("row") { Id = i, Population = i == 0 ? decimal.MaxValue : 1m })
                .ToArray()
        );
        using var query = CreateAndRunVirtualMachine(sql, rows);
        var failure = Assert.Throws<QueryExecutionException>(() => query.Run(TestContext.CancellationToken).ToArray());
        Assert.IsInstanceOfType<OverflowException>(failure.InnerException);
        Assert.Throws<OperationCanceledException>(() =>
            query.Run(new System.Threading.CancellationToken(true)).ToArray()
        );
    }

    [TestMethod]
    public void SharedPeerFrameSumPreservesCheckedDecimalOverflow()
    {
        const string sql =
            "select Sum(Population) over (order by Id range between 1 preceding and current row) as Total from #A.Entities()";
        var rows = CreateSingleSource(
            new BasicEntity("first") { Id = 1, Population = decimal.MaxValue },
            new BasicEntity("second") { Id = 1, Population = 1m }
        );
        using var query = CreateAndRunVirtualMachine(sql, rows);
        var failure = Assert.Throws<QueryExecutionException>(() => query.Run(TestContext.CancellationToken).ToArray());
        Assert.IsInstanceOfType<OverflowException>(failure.InnerException);
    }

    [TestMethod]
    public void SharedDescendingRangeFramesKeepPeerValuesCountsAndEmptyFrames()
    {
        const string frame =
            "over (partition by Country order by NullableValue desc nulls last range between 1 following and 2 following)";
        var sql =
            $"select Name, Sum(Population) {frame} as Total, Count(Population) {frame} as Present from #A.Entities() order by Name";
        var rows = CreateSingleSource(
            new BasicEntity("a")
            {
                Country = "one",
                NullableValue = 4,
                Population = 1,
            },
            new BasicEntity("b")
            {
                Country = "one",
                NullableValue = 4,
                Population = 2,
            },
            new BasicEntity("c")
            {
                Country = "one",
                NullableValue = 3,
                Population = 4,
            },
            new BasicEntity("d")
            {
                Country = "one",
                NullableValue = 2,
                Population = 8,
            },
            new BasicEntity("e")
            {
                Country = "two",
                NullableValue = 4,
                Population = 16,
            }
        );
        var result = CreateAndRunVirtualMachine(sql, rows).RunTable(TestContext.CancellationToken);
        TableMaterializationTestHelper.AssertRowsInOrder(
            result,
            ["a", 12m, 2L],
            ["b", 12m, 2L],
            ["c", 8m, 1L],
            ["d", null, 0L],
            ["e", null, 0L]
        );
    }
}
