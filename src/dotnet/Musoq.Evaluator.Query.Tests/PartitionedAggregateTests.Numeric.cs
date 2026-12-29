using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter;
using Musoq.Evaluator.Tests.Schema.Generic;

namespace Musoq.Evaluator.Tests;

public sealed partial class PartitionedAggregateTests
{
    [TestMethod]
    [DataRow(SourceExecutionPermissions.OrderedPartitions)]
    [DataRow(SourceExecutionPermissions.ConcurrentRowProcessing)]
    public void KeyedNumericPartialsPreserveNullsAndFirstAppearance(SourceExecutionPermissions permissions)
    {
        const string sql =
            "select Region, Product, Min(Amount), Avg(Amount), Max(Amount), Sum(Amount), Count(*), Count(Amount) from #schema.sales() group by Region, Product";
        var source = Sales();
        var provider = source.Provider(permissions);
        var plan = InstanceCreator.CompileForInspection(sql, Guid.NewGuid().ToString("N"), provider, _logger, Options);
        Assert.Contains("PartitionedAggregate", plan.ExecutionPlanText, plan.PlanningText);
        Assert.Contains("__bounds.TryInclude(", plan.GeneratedCSharpCode);
        using var query = InstanceCreator.CompileForExecution(
            sql,
            Guid.NewGuid().ToString("N"),
            provider,
            _logger,
            Options
        );
        using var table = query.RunTable(TestContext.CancellationToken);
        var rows = table.ToArray();
        Assert.HasCount(4, rows);
        Assert.AreEqual("north", rows[0].GetValue<string>(0));
        Assert.IsNull(rows[0].GetValue<int?>(1));
        CollectionAssert.AreEqual(
            new decimal?[] { 3m, 5m, 7m, 10m },
            Enumerable.Range(2, 4).Select(i => rows[0].GetValue<decimal?>(i)).ToArray()
        );
        Assert.IsNull(rows[1].GetValue<string>(0));
        Assert.AreEqual(2, rows[1].GetValue<int?>(1));
        foreach (var column in Enumerable.Range(2, 4))
            Assert.IsNull(rows[1].GetValue<decimal?>(column));
        Assert.AreEqual(2L, rows[1].GetValue<long>(6));
        Assert.AreEqual(0L, rows[1].GetValue<long>(7));
        Assert.AreEqual(0, source.Replayed);
        Assert.AreEqual(permissions == SourceExecutionPermissions.OrderedPartitions ? 1 : 0, source.Attempts);
    }

    [TestMethod]
    public void CrossPartitionScaleChangeReplaysOnlyUncommittedRows()
    {
        const decimal large = 10000000000000000000000000000m;
        var source = new PartitionedSalesSource(
            [new("A", 1, large)],
            [new("A", 1, -large), new("A", 1, 0.1m)],
            [new("B", 1, 4m)]
        );
        const string sql = "select Region, Avg(Amount), Sum(Amount), Count(*) from #schema.sales() group by Region";
        using var query = InstanceCreator.CompileForExecution(
            sql,
            Guid.NewGuid().ToString("N"),
            source.Provider(),
            _logger,
            Options
        );
        using var table = query.RunTable(TestContext.CancellationToken);
        var rows = table.ToArray();
        Assert.HasCount(2, rows);
        Assert.AreEqual(0.1m / 3m, rows[0].GetValue<decimal?>(1));
        Assert.AreEqual(0.1m, rows[0].GetValue<decimal?>(2));
        Assert.AreEqual(3L, rows[0].GetValue<long>(3));
        Assert.AreEqual(4m, rows[1].GetValue<decimal?>(1));
        Assert.AreEqual(3, source.Replayed);
        Assert.AreEqual(0, source.Enumerations);
    }

    [TestMethod]
    public void RejectsMergeBeforeAnyGroupChanges()
    {
        var source = new PartitionedSalesSource(
            [new("A", 1, 1m), new("B", 1, 3m)],
            [new("A", 1, 2m), new("B", 1, decimal.MaxValue - 4)]
        );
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
        Assert.AreEqual(3m, rows[0].GetValue<decimal?>(1));
        Assert.AreEqual(2L, rows[0].GetValue<long>(2));
        Assert.AreEqual(decimal.MaxValue - 1m, rows[1].GetValue<decimal?>(1));
        Assert.AreEqual(2, source.Replayed);
    }

    [TestMethod]
    [DataRow("Avg(Amount)")]
    [DataRow("Avg(Amount), Sum(Amount)")]
    [DataRow("Sum(Amount), Avg(Amount)")]
    public void GlobalAveragePreservesCheckedSerialOverflow(string aggregates)
    {
        var source = new PartitionedSalesSource([new("A", 1, decimal.MaxValue)], [new("A", 1, 1m), new("A", 1, -1m)]);
        var sql = $"select {aggregates} from #schema.sales()";
        using var query = InstanceCreator.CompileForExecution(
            sql,
            Guid.NewGuid().ToString("N"),
            source.Provider(),
            _logger,
            Options
        );
        var failure = Assert.ThrowsExactly<Musoq.Runtime.Exceptions.QueryExecutionException>(() =>
            query.Run().ToArray()
        );
        Assert.IsInstanceOfType<OverflowException>(failure.InnerException);
        Assert.AreEqual(1, source.Replayed);
    }

    [TestMethod]
    public void WidenedIntegerAverageUsesNonNullCounts()
    {
        const string sql = "select Avg(Product), Min(Units), Max(Units) from #schema.sales()";
        var source = Sales();
        using var query = InstanceCreator.CompileForExecution(
            sql,
            Guid.NewGuid().ToString("N"),
            source.Provider(),
            _logger,
            Options
        );
        using var table = query.RunTable(TestContext.CancellationToken);
        var row = table.Single();
        Assert.AreEqual(2m, row.GetValue<decimal?>(0));
        Assert.AreEqual(1, row.GetValue<int?>(1));
        Assert.AreEqual(1, source.Attempts);
    }

    [TestMethod]
    public void EmptyGlobalAndEmptyGroupingKeepTheirOwnCardinalities()
    {
        var source = new PartitionedSalesSource();
        using var global = InstanceCreator.CompileForExecution(
            "select Sum(Amount), Avg(Amount), Count(*) from #schema.sales()",
            Guid.NewGuid().ToString("N"),
            source.Provider(),
            _logger,
            Options
        );
        using var globalResult = global.RunTable(TestContext.CancellationToken);
        var row = globalResult.Single();
        Assert.IsNull(row.GetValue<decimal?>(0));
        Assert.IsNull(row.GetValue<decimal?>(1));
        Assert.AreEqual(0L, row.GetValue<long>(2));
        using var grouped = InstanceCreator.CompileForExecution(
            "select Region, Sum(Amount) from #schema.sales() group by Region",
            Guid.NewGuid().ToString("N"),
            source.Provider(),
            _logger,
            Options
        );
        using var groupedResult = grouped.RunTable(TestContext.CancellationToken);
        Assert.IsEmpty(groupedResult.ToArray());
        Assert.AreEqual(2, source.Attempts);
    }

    [TestMethod]
    public void WideKeysSwitchToSerialWithoutReopeningTheSource()
    {
        var region = new string('a', 280000);
        var source = new PartitionedSalesSource(
            Enumerable.Range(0, 128).Select(i => new Sale(region, i, 4m)).ToArray(),
            [new(region, 1, 5m)]
        );
        const string sql = "select Product, Sum(Amount) from #schema.sales() group by Region, Product";
        using var query = InstanceCreator.CompileForExecution(
            sql,
            Guid.NewGuid().ToString("N"),
            source.Provider(),
            _logger,
            Options
        );
        using var table = query.RunTable(TestContext.CancellationToken);
        var rows = table.ToArray();
        Assert.HasCount(128, rows);
        Assert.AreEqual(9m, rows[1].GetValue<decimal?>(1));
        Assert.AreEqual(129, source.Replayed);
        Assert.AreEqual(0, source.Enumerations);
    }

    [TestMethod]
    public void ScaleProofAlsoCoversLossOfPrecisionAcrossPreviouslyAcceptedPartitions()
    {
        var source = new PartitionedSalesSource(
            [new("A", 1, 15m)],
            [new("A", 1, -15m)],
            [new("A", 1, 0.0000000000000000000000000001m)]
        );
        const string sql = "select Sum(Amount), Count(*) from #schema.sales()";
        using var query = InstanceCreator.CompileForExecution(
            sql,
            Guid.NewGuid().ToString("N"),
            source.Provider(),
            _logger,
            Options
        );
        using var table = query.RunTable(TestContext.CancellationToken);
        var row = table.Single();
        Assert.AreEqual(0.0000000000000000000000000001m, row.GetValue<decimal?>(0));
        Assert.AreEqual(3L, row.GetValue<long>(1));
        Assert.AreEqual(1, source.Replayed);
    }

    [TestMethod]
    [DataRow("select Avg(Rate) from #schema.sales()")]
    [DataRow("select Sum(Units) from #schema.sales()")]
    [DataRow("select Count(Distinct Amount) from #schema.sales() group by Region, Product")]
    [DataRow("select Count(*) from #schema.sales() where Units > 0 group by Region")]
    [DataRow("select Count(*), Avg(Rate) from #schema.sales() group by Region")]
    public void UnsupportedOperationsStayOnOriginalPath(string sql)
    {
        var source = Sales();
        using var query = InstanceCreator.CompileForExecution(
            sql,
            Guid.NewGuid().ToString("N"),
            source.Provider(),
            _logger,
            Options
        );
        using var table = query.RunTable(TestContext.CancellationToken);
        Assert.AreEqual(0, source.Attempts);
        Assert.AreEqual(1, source.Enumerations);
    }
}
