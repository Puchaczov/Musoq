using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter;
using Musoq.Evaluator.Tests.Schema.Generic;

namespace Musoq.Evaluator.Tests;

public sealed partial class PartitionedAggregateTests
{
    [TestMethod]
    public void DifferentInputColumnsKeepTheirOwnValuesAndNullCounts()
    {
        const string sql = "select Sum(Amount), Avg(Product), Count(*) from #schema.sales()";
        var source = Sales();
        var provider = source.Provider();
        var plan = InstanceCreator.CompileForInspection(sql, Guid.NewGuid().ToString("N"), provider, _logger, Options);
        Assert.DoesNotContain("SharedDecimalInput", plan.ExecutionPlanText);

        using var query = InstanceCreator.CompileForExecution(
            sql,
            Guid.NewGuid().ToString("N"),
            provider,
            _logger,
            Options
        );
        using var result = query.RunTable(TestContext.CancellationToken);
        var row = result.Single();

        Assert.AreEqual(11m, row.GetValue<decimal?>(0));
        Assert.AreEqual(2m, row.GetValue<decimal?>(1));
        Assert.AreEqual(6L, row.GetValue<long>(2));
        Assert.AreEqual(1, source.Attempts);
    }

    [TestMethod]
    [DataRow("Sum(Amount), Avg(Amount)", 1, 2)]
    [DataRow("Avg(Amount), Sum(Amount)", 2, 1)]
    public void DecimalTotalsHaveOneProofAndKeepIndependentFinalizers(string totals, int sum, int average)
    {
        var source = new PartitionedSalesSource(
            [new("north", 1, null), new("east", 0, null), new("north", 3, 10.1m)],
            [new("north", 2, -4.25m), new("north", 3, 1.65m), new("east", 5, null)]
        );
        var sql = $"select Region, {totals}, Min(Amount), Max(Amount), Count(*) from #schema.sales() group by Region";
        var provider = source.Provider();
        var plan = InstanceCreator.CompileForInspection(sql, Guid.NewGuid().ToString("N"), provider, _logger, Options);
        Assert.Contains("SharedDecimalInput", plan.ExecutionPlanText, plan.ExecutionPlanText);
        Assert.AreEqual(2, plan.GeneratedCSharpCode.Split("__bounds.TryInclude(").Length);
        Assert.DoesNotContain("shared extrema initialization", plan.ExecutionPlanText);

        using var query = InstanceCreator.CompileForExecution(
            sql,
            Guid.NewGuid().ToString("N"),
            provider,
            _logger,
            Options
        );
        using var result = query.RunTable(TestContext.CancellationToken);
        var rows = result.ToArray();

        Assert.HasCount(2, rows);
        Assert.AreEqual("north", rows[0].GetValue<string>(0));
        Assert.AreEqual(7.5m, rows[0].GetValue<decimal?>(sum));
        Assert.AreEqual(2.5m, rows[0].GetValue<decimal?>(average));
        Assert.AreEqual(-4.25m, rows[0].GetValue<decimal?>(3));
        Assert.AreEqual(10.1m, rows[0].GetValue<decimal?>(4));
        Assert.AreEqual(4L, rows[0].GetValue<long>(5));
        for (var index = 1; index <= 4; index++)
            Assert.IsNull(rows[1].GetValue<decimal?>(index));
        Assert.AreEqual(2L, rows[1].GetValue<long>(5));
        Assert.AreEqual(1, source.Attempts);
    }

    [TestMethod]
    [DataRow(
        "select Min(Amount), Sum(Amount), Count(Amount), Avg(Amount), Max(Amount) from #schema.sales()",
        "SharedDecimalInput [Amount]"
    )]
    [DataRow("select Max(Product), Count(Product), Min(Product) from #schema.sales()", "SharedNumericInput [Product]")]
    [DataRow(
        "select ParallelSum(Rate), ParallelAvg(Rate), Min(Rate) from #schema.sales()",
        "SharedNumericInput [Rate]"
    )]
    public void StableNumericColumnIsSharedWithCompatibleKernels(string sql, string expected)
    {
        var provider = Sales().Provider();
        var plan = InstanceCreator.CompileForInspection(sql, Guid.NewGuid().ToString("N"), provider, _logger, Options);
        Assert.Contains(expected, plan.ExecutionPlanText, plan.ExecutionPlanText);
    }

    [TestMethod]
    public void GroupedExtremaInitializeOnceFromFirstNonNullValueAndKeepEqualDecimalScales()
    {
        var source = new PartitionedSalesSource(
            [new("A", 0, null), new("B", 0, null), new("A", 0, 3.00m), new("A", 0, 3m)],
            [new("A", 0, 5.0m), new("A", 0, 5.00m), new("B", 0, null)]
        );
        const string sql =
            "select Region, Max(Amount), Count(Amount), Min(Amount) from #schema.sales() group by Region";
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

        Assert.Contains("shared extrema initialization", plan.ExecutionPlanText);
        var operation = plan.GeneratedCSharpCode.Split("public bool Accumulate(")[1].Split("public void Merge(")[0];
        Assert.AreEqual(2, operation.Split("if (group.__agg").Length, operation);
        Assert.AreEqual(1, source.Attempts);
        Assert.HasCount(2, rows);
        Assert.AreEqual(5m, rows[0].GetValue<decimal?>(1));
        Assert.AreEqual((byte)1, rows[0].GetValue<decimal?>(1)!.Value.Scale);
        Assert.AreEqual(4L, rows[0].GetValue<long>(2));
        Assert.AreEqual(3m, rows[0].GetValue<decimal?>(3));
        Assert.AreEqual((byte)2, rows[0].GetValue<decimal?>(3)!.Value.Scale);
        Assert.IsNull(rows[1].GetValue<decimal?>(1));
        Assert.AreEqual(0L, rows[1].GetValue<long>(2));
        Assert.IsNull(rows[1].GetValue<decimal?>(3));
    }

    [TestMethod]
    public void NullableIntegerExtremaAndCountsShareOnlyPresentContributions()
    {
        var source = Sales();
        const string sql = "select Min(Product), Count(Product), Max(Product), Count(*) from #schema.sales()";
        using var query = InstanceCreator.CompileForExecution(sql, "integer", source.Provider(), _logger, Options);
        using var table = query.RunTable(TestContext.CancellationToken);
        var row = table.Single();
        Assert.AreEqual(2, row.GetValue<int?>(0));
        Assert.AreEqual(3L, row.GetValue<long>(1));
        Assert.AreEqual(2, row.GetValue<int?>(2));
        Assert.AreEqual(6L, row.GetValue<long>(3));
    }

    [TestMethod]
    public void SharedDecimalCountIncludesEveryReplayedValueOnlyOnce()
    {
        var source = new PartitionedSalesSource(
            [new("A", null, 10000000000000000000000000000m)],
            [new("A", 1, -10000000000000000000000000000m), new("A", 2, null), new("A", 3, 0.5m)]
        );
        const string sql = "select Count(Amount), Avg(Amount), Sum(Amount), Count(*) from #schema.sales()";
        using var query = InstanceCreator.CompileForExecution(sql, "replay", source.Provider(), _logger, Options);
        using var table = query.RunTable(TestContext.CancellationToken);
        var row = table.Single();
        Assert.AreEqual(3L, row.GetValue<long>(0));
        Assert.AreEqual(0.5m / 3m, row.GetValue<decimal?>(1));
        Assert.AreEqual(0.5m, row.GetValue<decimal?>(2));
        Assert.AreEqual(4L, row.GetValue<long>(3));
        Assert.AreEqual(3, source.Replayed);
    }
}
