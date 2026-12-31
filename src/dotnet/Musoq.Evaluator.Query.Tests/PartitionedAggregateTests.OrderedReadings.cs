using System;
using System.Linq;
using System.Threading;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter;
using Musoq.Evaluator.Tests.Schema.QueryRows;

namespace Musoq.Evaluator.Tests;

public sealed partial class PartitionedAggregateTests
{
    private const string ReadingsQuery = """
        select Region, Min(Reading), Avg(Reading), Max(Reading), Count(*)
        from #readings.rows() group by Region
        """;

    [TestMethod]
    [DataRow(3)]
    [DataRow(24)]
    public void OrderedReadingsHonorWorkerLimitAcrossReusedPartitions(int degree)
    {
        var options = new CompilationOptions(
            ParallelizationMode.Full,
            usePrimitiveTypeValidation: false,
            maxDegreeOfParallelismOverride: degree
        );
        var first = Enumerable.Repeat(new object?[] { "A", 3d }, 513).ToArray();
        var second = Enumerable.Repeat(new object?[] { "B", 5d }, 385).ToArray();
        var source = new OrderedReadingSchema([
            [.. first, ["B", null]],
            [
                ["A", null],
                .. second,
            ],
            [
                ["B", 7d],
                ["A", 1d],
            ],
        ]);
        using var query = InstanceCreator.CompileForExecution(ReadingsQuery, "limit", source, _logger, options);
        using var table = query.RunTable(TestContext.CancellationToken);
        var rows = table.ToArray();
        Assert.HasCount(2, rows);
        Assert.AreEqual(1540d / 514, rows[0].GetValue<double?>(2));
        Assert.AreEqual(515L, rows[0].GetValue<long>(4));
        Assert.AreEqual(1932d / 386, rows[1].GetValue<double?>(2));
        Assert.AreEqual(387L, rows[1].GetValue<long>(4));
        Assert.AreEqual(3, source.Commits);
        Assert.AreEqual(degree, source.WorkerLimit);
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void OrderedReadingsPreserveExactOrderNullsAndFirstValue(bool decline)
    {
        var source = new OrderedReadingSchema([
            [
                ["A", 1e20],
                [null, null],
                ["B", -0d],
                ["C", double.NaN],
            ],
            [],
            [
                ["A", -1e20],
                ["A", 3d],
                ["B", 0d],
                ["C", 6d],
            ],
            [
                ["B", null],
                ["A", null],
                [null, null],
            ],
        ])
        {
            Decline = decline,
        };
        using var query = InstanceCreator.CompileForExecution(ReadingsQuery, "ordered", source, _logger, Options);
        using var table = query.RunTable(TestContext.CancellationToken);
        var rows = table.ToArray();
        Assert.HasCount(4, rows);
        Assert.AreEqual("A", rows[0].GetValue<string>(0));
        Assert.AreEqual(1d, rows[0].GetValue<double?>(2));
        Assert.AreEqual(4L, rows[0].GetValue<long>(4));
        Assert.IsNull(rows[1].GetValue<string>(0));
        for (var field = 1; field <= 3; field++)
            Assert.IsNull(rows[1].GetValue<double?>(field));
        Assert.AreEqual(2L, rows[1].GetValue<long>(4));
        Assert.AreEqual(long.MinValue, BitConverter.DoubleToInt64Bits(rows[2].GetValue<double?>(1)!.Value));
        Assert.AreEqual(long.MinValue, BitConverter.DoubleToInt64Bits(rows[2].GetValue<double?>(3)!.Value));
        Assert.AreEqual(3L, rows[2].GetValue<long>(4));
        for (var field = 1; field <= 3; field++)
            Assert.IsTrue(double.IsNaN(rows[3].GetValue<double?>(field)!.Value));
        Assert.AreEqual(1, source.Attempts);
        Assert.AreEqual(decline ? 0 : 4, source.Commits);
    }

    [TestMethod]
    public void OrderedReadingsReuseMultiplePagesWithoutReadingStaleValues()
    {
        var large = Enumerable.Range(0, 1300).Select(i => new object?[] { "A", i % 2 == 0 ? 1d : null }).ToArray();
        var source = new OrderedReadingSchema([
            large,
            [
                ["B", null],
                ["B", null],
            ],
            [
                ["C", 5d],
                ["C", 7d],
            ],
            large,
        ]);
        using var query = InstanceCreator.CompileForExecution(ReadingsQuery, "pages", source, _logger, Options);
        using var table = query.RunTable(TestContext.CancellationToken);
        var rows = table.ToArray();
        Assert.HasCount(3, rows);
        Assert.AreEqual(1d, rows[0].GetValue<double?>(2));
        Assert.AreEqual(2600L, rows[0].GetValue<long>(4));
        Assert.IsNull(rows[1].GetValue<double?>(2));
        Assert.AreEqual(2L, rows[1].GetValue<long>(4));
        Assert.AreEqual(6d, rows[2].GetValue<double?>(2));
        Assert.AreEqual(4, source.Commits);
    }

    [TestMethod]
    [DataRow(127)]
    [DataRow(128)]
    [DataRow(129)]
    public void OrderedTotalsPreserveEveryAdditionAcrossPageBoundaries(int prefixLength)
    {
        const string sql = """
            select Region, Sum(Reading), Avg(Reading), Min(Reading), Max(Reading), Count(Reading), Count(*)
            from #readings.rows() group by Region
            """;
        var zeros = Enumerable.Repeat(new object?[] { "A", 0d }, prefixLength - 1);
        var source = new OrderedReadingSchema([
            [
                ["A", null],
                ["B", -0d],
            ],
            [.. zeros, ["A", 1e20], ["A", null], ["A", -1e20], ["A", 3d], ["B", null]],
            [
                ["A", null],
            ],
        ]);
        using var query = InstanceCreator.CompileForExecution(sql, "boundaries", source, _logger, Options);
        using var table = query.RunTable(TestContext.CancellationToken);
        var rows = table.ToArray();

        Assert.HasCount(2, rows);
        Assert.AreEqual(3d, rows[0].GetValue<double?>(1));
        Assert.AreEqual(3d / (prefixLength + 2), rows[0].GetValue<double?>(2));
        Assert.AreEqual(-1e20, rows[0].GetValue<double?>(3));
        Assert.AreEqual(1e20, rows[0].GetValue<double?>(4));
        Assert.AreEqual(prefixLength + 2L, rows[0].GetValue<long>(5));
        Assert.AreEqual(prefixLength + 5L, rows[0].GetValue<long>(6));
        Assert.AreEqual(long.MinValue, BitConverter.DoubleToInt64Bits(rows[1].GetValue<double?>(1)!.Value));
        Assert.AreEqual(long.MinValue, BitConverter.DoubleToInt64Bits(rows[1].GetValue<double?>(2)!.Value));
        Assert.AreEqual(3, source.Commits);
    }

    [TestMethod]
    public void OrderedReadingsReplayAnEntireRejectedBlockAfterACorrectPrefix()
    {
        var distinct = Enumerable.Range(0, 18000).Select(i => new object?[] { "X" + i, 1d }).ToArray();
        distinct[0] = ["A", -1e20];
        var source = new OrderedReadingSchema([
            [
                ["A", 1e20],
            ],
            distinct,
            [
                ["A", 3d],
                ["A", null],
            ],
        ]);
        using var query = InstanceCreator.CompileForExecution(ReadingsQuery, "replay", source, _logger, Options);
        using var table = query.RunTable(TestContext.CancellationToken);
        var rows = table.ToArray();
        Assert.HasCount(distinct.Length, rows);
        Assert.AreEqual(1d, rows[0].GetValue<double?>(2));
        Assert.AreEqual(4L, rows[0].GetValue<long>(4));
        Assert.AreEqual("X17999", rows[^1].GetValue<string>(0));
        Assert.AreEqual(1, source.Commits);
        Assert.AreEqual(distinct.Length + 2, source.Replayed);
    }

    [TestMethod]
    public void OrderedReadingsReuseTheFirstBufferAcrossManySmallPartitions()
    {
        object?[][] rows =
        [
            ["A", double.PositiveInfinity],
            ["A", double.NegativeInfinity],
        ];
        var source = new OrderedReadingSchema(Enumerable.Repeat(rows, 25000).ToArray());
        using var query = InstanceCreator.CompileForExecution(ReadingsQuery, "first", source, _logger, Options);
        using var table = query.RunTable(TestContext.CancellationToken);
        var row = table.Single();
        Assert.AreEqual(double.NegativeInfinity, row.GetValue<double?>(1));
        Assert.IsTrue(double.IsNaN(row.GetValue<double?>(2)!.Value));
        Assert.AreEqual(double.PositiveInfinity, row.GetValue<double?>(3));
        Assert.AreEqual(50000L, row.GetValue<long>(4));
        Assert.AreEqual(25000, source.Commits);
        Assert.AreEqual(0, source.Replayed);
    }

    [TestMethod]
    public void CancellationBeforeOrderedCommitAbortsTheFold()
    {
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(TestContext.CancellationToken);
        var source = new OrderedReadingSchema([
            [
                ["A", 1d],
                ["A", 2d],
            ],
        ])
        {
            BeforeCommit = stop.Cancel,
        };
        using var query = InstanceCreator.CompileForExecution(ReadingsQuery, "cancel", source, _logger, Options);
        Assert.Throws<OperationCanceledException>(() => query.RunTable(stop.Token));
        Assert.AreEqual(0, source.Commits);
    }

    [TestMethod]
    [DataRow("Avg", 1d)]
    [DataRow("Sum", 3d)]
    public void SingleOrderedTotalUsesSourceOrderWithoutExtrema(string aggregate, double expected)
    {
        var source = new OrderedReadingSchema([
            [
                ["A", 1e20],
                ["B", null],
            ],
            [
                ["A", -1e20],
                ["A", 3d],
            ],
        ]);
        var sql = $"select Region, {aggregate}(Reading) from #readings.rows() group by Region";
        using var query = InstanceCreator.CompileForExecution(sql, "total", source, _logger, Options);
        using var table = query.RunTable(TestContext.CancellationToken);
        var rows = table.ToArray();
        Assert.HasCount(2, rows);
        Assert.AreEqual(expected, rows[0].GetValue<double?>(1));
        Assert.IsNull(rows[1].GetValue<double?>(1));
        Assert.AreEqual(2, source.Commits);
    }

    [TestMethod]
    public void CompositeKeysKeepPresentCountsSeparateFromRowCounts()
    {
        const string sql = """
            select Region, Device, Sum(Reading), Count(Reading), Avg(Reading), Count(*)
            from #readings.rows() group by Region, Device
            """;
        var source = new OrderedReadingSchema([
            [
                ["A", 1e20, 1],
                ["A", null, 2],
                [null, 8d, 1],
            ],
            [
                ["A", -1e20, 1],
                ["A", null, 1],
                ["A", 3d, 1],
            ],
        ]);
        using var query = InstanceCreator.CompileForExecution(sql, "devices", source, _logger, Options);
        using var table = query.RunTable(TestContext.CancellationToken);
        var rows = table.ToArray();
        Assert.HasCount(3, rows);
        Assert.AreEqual(3d, rows[0].GetValue<double?>(2));
        Assert.AreEqual(3L, rows[0].GetValue<long>(3));
        Assert.AreEqual(1d, rows[0].GetValue<double?>(4));
        Assert.AreEqual(4L, rows[0].GetValue<long>(5));
        Assert.IsNull(rows[1].GetValue<double?>(2));
        Assert.AreEqual(0L, rows[1].GetValue<long>(3));
        Assert.IsNull(rows[1].GetValue<double?>(4));
        Assert.AreEqual(1L, rows[1].GetValue<long>(5));
        Assert.IsNull(rows[2].GetValue<string>(0));
        Assert.AreEqual(8d, rows[2].GetValue<double?>(4));
        Assert.AreEqual(2, source.Commits);
    }

    [TestMethod]
    [DataRow("select Region, Avg(Reading), Sum(Other) from #readings.rows() group by Region")]
    [DataRow("select Region, Avg(Reading), Count(Other) from #readings.rows() group by Region")]
    [DataRow("select Region, Sum(Reading), ParallelAvg(Reading) from #readings.rows() group by Region")]
    [DataRow("select Min(Reading), Avg(Reading) from #readings.rows()")]
    [DataRow("select Region, Avg(Reading), Max(Reading) from #readings.rows() where Reading > 0 group by Region")]
    [DataRow("select Region, Max(Reading), ParallelAvg(Reading) from #readings.rows() group by Region")]
    public void OtherStrategiesDoNotRequestAnOrderedDoubleFold(string sql)
    {
        var source = new OrderedReadingSchema([
            [
                ["A", 1d],
            ],
        ]);
        var plan = InstanceCreator.CompileForInspection(sql, "other", source, _logger, Options);
        Assert.DoesNotContain("OrderedDoubleFold", plan.ExecutionPlanText);
        Assert.DoesNotContain("IOrderedDoubleOperations", plan.GeneratedCSharpCode);
    }
}
