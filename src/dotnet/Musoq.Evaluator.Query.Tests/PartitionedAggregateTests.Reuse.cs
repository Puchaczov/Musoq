using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter;
using Musoq.Evaluator.Tests.Schema.Generic;

namespace Musoq.Evaluator.Tests;

public sealed partial class PartitionedAggregateTests
{
    [TestMethod]
    [DataRow("Region")]
    [DataRow("Region, Product")]
    public void SuccessiveWindowsResetOnlyTemporaryStates(string keys)
    {
        var source = new PartitionedSalesSource(
            [new("A", 0, 1m), new("A", 0, 3m)],
            [new("B", 1, null), new("B", 1, 5m)],
            [new("C", 2, 9.00m), new("C", 2, 9m)],
            [new("A", 0, -1m), new("A", 0, 1m)],
            [new(null, 3, null), new(null, 3, null)],
            [new("D", 4, -2m), new("D", 4, 4m)],
            [new("A", 0, 6m), new("A", 0, 2m)],
            [new("B", 1, 3m), new("B", 1, 4m)]
        )
        {
            StringKeyHint = static _ => 0,
        };
        var sql =
            $"select Region, Min(Amount), Max(Amount), Avg(Amount), Count(*) from #schema.sales() group by {keys}";
        var provider = source.Provider();
        var plan = InstanceCreator.CompileForInspection(sql, Guid.NewGuid().ToString("N"), provider, _logger, Options);

        using var query = InstanceCreator.CompileForExecution(
            sql,
            Guid.NewGuid().ToString("N"),
            provider,
            _logger,
            Options
        );
        using var result = query.RunTable(TestContext.CancellationToken);
        var rows = result.ToArray();

        Assert.Contains("ReusablePartialGroups", plan.ExecutionPlanText);
        Assert.AreEqual(0, source.Replayed);
        Assert.AreEqual(1, source.Attempts);
        CollectionAssert.AreEqual(
            new string?[] { "A", "B", "C", null, "D" },
            rows.Select(row => row.GetValue<string>(0)).ToArray()
        );
        CollectionAssert.AreEqual(new long[] { 6, 4, 2, 2, 2 }, rows.Select(row => row.GetValue<long>(4)).ToArray());
        CollectionAssert.AreEqual(
            new decimal?[] { -1m, 3m, 9m, null, -2m },
            rows.Select(row => row.GetValue<decimal?>(1)).ToArray()
        );
        CollectionAssert.AreEqual(
            new decimal?[] { 6m, 5m, 9m, null, 4m },
            rows.Select(row => row.GetValue<decimal?>(2)).ToArray()
        );
        CollectionAssert.AreEqual(
            new decimal?[] { 2m, 4m, 9m, null, 1m },
            rows.Select(row => row.GetValue<decimal?>(3)).ToArray()
        );
        Assert.AreEqual((byte)2, rows[2].GetValue<decimal?>(1)!.Value.Scale);
    }

    [TestMethod]
    public void RejectedReusedPartitionReplaysIntoIndependentOutputGroups()
    {
        const decimal large = 10000000000000000000000000000m;
        var source = new PartitionedSalesSource(
            [new("A", 0, 1m), new("A", 0, -1m)],
            [new("B", 1, 2m), new("B", 1, 2m)],
            [new("A", 0, 3m), new("A", 0, -3m)],
            [new("B", 1, 3m), new("B", 1, 3m)],
            [new("A", 0, large), new("A", 0, -large), new("A", 0, 0.1m)],
            [new("B", 1, 6m)]
        )
        {
            StringKeyHint = static _ => 0,
        };
        const string sql = "select Region, Sum(Amount), Count(*) from #schema.sales() group by Region";
        using var query = InstanceCreator.CompileForExecution(
            sql,
            Guid.NewGuid().ToString("N"),
            source.Provider(),
            _logger,
            Options
        );

        using var table = query.RunTable(TestContext.CancellationToken);
        var rows = table.ToArray();

        Assert.AreEqual(4, source.Replayed);
        Assert.HasCount(2, rows);
        Assert.AreEqual(0.1m, rows[0].GetValue<decimal?>(1));
        Assert.AreEqual(7L, rows[0].GetValue<long>(2));
        Assert.AreEqual(16m, rows[1].GetValue<decimal?>(1));
        Assert.AreEqual(5L, rows[1].GetValue<long>(2));
    }
}
