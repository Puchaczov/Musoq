using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter;
using Musoq.Evaluator.Tests.Schema.Generic;

namespace Musoq.Evaluator.Tests;

public sealed partial class PartitionedAggregateTests
{
    private static Sale Reading(double value) => new("west", 1, null, Rate: value);

    [TestMethod]
    [DataRow(SourceExecutionPermissions.OrderedPartitions)]
    [DataRow(SourceExecutionPermissions.ConcurrentRowProcessing)]
    [DataRow(SourceExecutionPermissions.None)]
    public void ReassociationRequiresExplicitFunctionAndPermission(SourceExecutionPermissions permissions)
    {
        var source = new PartitionedSalesSource([Reading(1e20)], [Reading(-1e20), Reading(3)]);
        var provider = source.Provider(permissions);
        const string sql = "select ParallelSum(Rate), ParallelAvg(Rate), Count(*) from #schema.sales()";
        var inspection = InstanceCreator.CompileForInspection(sql, "inspect", provider, _logger, Options);
        var permitted = permissions != SourceExecutionPermissions.None;
        Assert.AreEqual(
            permitted,
            inspection.ExecutionPlanText.Contains("PartitionedAggregate", StringComparison.Ordinal)
        );
        using var query = InstanceCreator.CompileForExecution(sql, "reorder", provider, _logger, Options);
        using var table = query.RunTable(TestContext.CancellationToken);
        var row = table.Single();
        Assert.AreEqual(permitted ? 0d : 3d, row.GetValue<double?>(0));
        Assert.AreEqual(permitted ? 0d : 1d, row.GetValue<double?>(1));
        Assert.AreEqual(3L, row.GetValue<long>(2));
        Assert.AreEqual(permissions == SourceExecutionPermissions.OrderedPartitions ? 1 : 0, source.Attempts);
    }

    [TestMethod]
    public void OrderedSumInSameQueryRetainsInputOrderForEveryAccumulator()
    {
        var source = new PartitionedSalesSource([Reading(1e20)], [Reading(-1e20), Reading(3)]);
        const string sql = "select Sum(Rate), ParallelSum(Rate), Avg(Rate), ParallelAvg(Rate) from #schema.sales()";
        using var query = InstanceCreator.CompileForExecution(sql, "mixed", source.Provider(), _logger, Options);
        using var table = query.RunTable(TestContext.CancellationToken);
        var row = table.Single();
        Assert.AreEqual(3d, row.GetValue<double?>(0));
        Assert.AreEqual(3d, row.GetValue<double?>(1));
        Assert.AreEqual(1d, row.GetValue<double?>(2));
        Assert.AreEqual(1d, row.GetValue<double?>(3));
        Assert.AreEqual(0, source.Attempts);
    }

    [TestMethod]
    public void RejectsLeadingNaNBeforeMergingAnExtremumAndReplaysCompleteRows()
    {
        var source = new PartitionedSalesSource([Reading(2)], [Reading(double.NaN), Reading(-8)], [Reading(10)]);
        const string sql =
            "select Region, Product, Min(Rate), Max(Rate), ParallelAvg(Rate), Count(*) from #schema.sales() group by Region, Product";
        using var query = InstanceCreator.CompileForExecution(sql, "extrema", source.Provider(), _logger, Options);
        using var table = query.RunTable(TestContext.CancellationToken);
        var row = table.Single();
        Assert.AreEqual(-8d, row.GetValue<double?>(2));
        Assert.AreEqual(10d, row.GetValue<double?>(3));
        Assert.IsTrue(double.IsNaN(row.GetValue<double?>(4)!.Value));
        Assert.AreEqual(4L, row.GetValue<long>(5));
        Assert.AreEqual(3, source.Replayed);
    }

    [TestMethod]
    public void ExtremumTiesPreserveFirstSignedZero()
    {
        var source = new PartitionedSalesSource([Reading(-0d)], [Reading(0d)]);
        const string sql = "select Min(Rate), Max(Rate), ParallelAvg(Rate) from #schema.sales() group by Region";
        using var query = InstanceCreator.CompileForExecution(sql, "zeros", source.Provider(), _logger, Options);
        using var table = query.RunTable(TestContext.CancellationToken);
        var row = table.Single();
        Assert.IsTrue(double.IsNegative(row.GetValue<double?>(0)!.Value));
        Assert.IsTrue(double.IsNegative(row.GetValue<double?>(1)!.Value));
        Assert.AreEqual(0d, row.GetValue<double?>(2));
        Assert.AreEqual(1, source.Attempts);
        Assert.AreEqual(0, source.Replayed);
    }

    [TestMethod]
    public void EmptyAndUnboundedInputsPreserveKernelResults()
    {
        const string sql = "select ParallelSum(Rate), ParallelAvg(Rate) from #schema.sales()";
        var empty = new PartitionedSalesSource([], []);
        using var noRows = InstanceCreator.CompileForExecution(sql, "empty", empty.Provider(), _logger, Options);
        using var emptyTable = noRows.RunTable(TestContext.CancellationToken);
        var row = emptyTable.Single();
        Assert.IsNull(row.GetValue<double?>(0));
        Assert.IsNull(row.GetValue<double?>(1));

        var infinite = new PartitionedSalesSource(
            [Reading(double.PositiveInfinity)],
            [Reading(double.NegativeInfinity)]
        );
        using var query = InstanceCreator.CompileForExecution(sql, "infinite", infinite.Provider(), _logger, Options);
        using var table = query.RunTable(TestContext.CancellationToken);
        var result = table.Single();
        Assert.IsTrue(double.IsNaN(result.GetValue<double?>(0)!.Value));
        Assert.IsTrue(double.IsNaN(result.GetValue<double?>(1)!.Value));
    }
}
