using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter;
using Musoq.Evaluator.Tests.Components;
using Musoq.Evaluator.Tests.Schema.Generic;

namespace Musoq.Evaluator.Tests;

[TestClass]
public sealed partial class PartitionedAggregateTests : MSTestContextTestBase
{
    private static readonly CompilationOptions Options = new(
        ParallelizationMode.Full,
        usePrimitiveTypeValidation: false,
        maxDegreeOfParallelismOverride: 2
    );
    private readonly TestsLoggerResolver _logger = new();

    private static PartitionedSalesSource Sales() =>
        new(
            [new("north", null, 3m), new(null, 2, null)],
            [],
            [new("north", null, 7m), new("east", 2, 1m)],
            [new(null, 2, null), new("east", null, null)]
        );

    [TestMethod]
    [DataRow("select Count(Amount) from #schema.sales()", "3")]
    [DataRow("select Count(*) from #schema.sales() group by Region", "2,2,2")]
    [DataRow("select Count(*) from #schema.sales() group by Region, Product", "2,2,1,1")]
    [DataRow("select Count(Amount) from #schema.sales() group by Region, Product having Count(*) > 1", "2,0")]
    [DataRow(
        "select Count(*) from #schema.sales() group by Region, Product, Amount, Units, Dept, Team, Code, Batch",
        "1,2,1,1,1"
    )]
    public void DirectConsumptionPreservesOrderAndNulls(string sql, string expected)
    {
        var source = Sales();
        var provider = source.Provider();
        var inspection = InstanceCreator.CompileForInspection(
            sql,
            Guid.NewGuid().ToString("N"),
            provider,
            _logger,
            Options
        );
        Assert.Contains("PartitionedAggregate", inspection.ExecutionPlanText, inspection.PlanningText);
        Assert.Contains("IPartitionedAggregateOperations<", inspection.GeneratedCSharpCode);
        Assert.Contains("new PartitionOperations", inspection.GeneratedCSharpCode);
        using var query = InstanceCreator.CompileForExecution(
            sql,
            Guid.NewGuid().ToString("N"),
            provider,
            _logger,
            Options
        );
        using var table = query.RunTable(TestContext.CancellationToken);
        Assert.AreEqual(expected, string.Join(",", table.Select(row => row.GetValue<long>(0))));
        Assert.AreEqual(1, source.Attempts);
        Assert.AreEqual(0, source.Enumerations);
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void DenseCountUsesTheSameFallbackLookupForNullableKeys(bool decline)
    {
        var source = new PartitionedSalesSource(
            [new("north", null, 2m), new(null, 2, 1m)],
            [new("east", null, 3m), new("west", 2, 1m)]
        )
        {
            Decline = decline,
        };
        const string sql = "select Count(Region) from #schema.sales() group by Product";
        using var query = InstanceCreator.CompileForExecution(
            sql,
            Guid.NewGuid().ToString("N"),
            source.Provider(),
            _logger,
            Options
        );
        using var table = query.RunTable(TestContext.CancellationToken);
        CollectionAssert.AreEqual(new long[] { 2, 1 }, table.Select(row => row.GetValue<long>(0)).ToArray());
        Assert.AreEqual(1, source.Attempts);
        Assert.AreEqual(decline ? 1 : 0, source.Enumerations);
    }

    [TestMethod]
    public void ConcurrentStoredChunksUseExactNumericAggregationAcrossBatches()
    {
        var rows = Enumerable.Range(0, 4096).Select(i => new Sale("East", i % 2, i % 2 + 0.1m)).ToArray();
        var source = new PartitionedSalesSource(Enumerable.Repeat(rows, 16).ToArray()) { Stored = true };
        using var query = InstanceCreator.CompileForExecution(
            "select Sum(Amount), Avg(Amount), Count(*) from #schema.sales() group by Region, Product",
            Guid.NewGuid().ToString("N"),
            source.Provider(SourceExecutionPermissions.ConcurrentRowProcessing),
            _logger,
            Options
        );
        using var table = query.RunTable(TestContext.CancellationToken);
        var results = table.ToArray();
        Assert.HasCount(2, results);
        for (var index = 0; index < results.Length; index++)
        {
            Assert.AreEqual((index + 0.1m) * 32768, results[index].GetValue<decimal?>(0));
            Assert.AreEqual(index + 0.1m, results[index].GetValue<decimal?>(1));
            Assert.AreEqual(32768L, results[index].GetValue<long>(2));
        }
        Assert.AreEqual(1, source.Enumerations);
    }

    [TestMethod]
    public void DirectConsumptionPreservesSourceProfile()
    {
        var source = Sales();
        var result = InstanceCreator.Profile(
            "select Region, Avg(Amount), Count(*) from #schema.sales() group by Region",
            Guid.NewGuid().ToString("N"),
            source.Provider(),
            _logger,
            Options,
            TestContext.CancellationToken
        );
        Assert.AreEqual(3, result.Rows.Count());
        Assert.AreEqual(6L, result.Profile.Sources.Single().RowsRead);
        Assert.AreEqual(1, source.Attempts);
        Assert.AreEqual(0, source.Enumerations);
    }

    [TestMethod]
    [DataRow(SourceExecutionPermissions.OrderedPartitions, 1)]
    [DataRow(SourceExecutionPermissions.ConcurrentRowProcessing, 0)]
    [DataRow(SourceExecutionPermissions.None, 0)]
    public void ChunkFallbackEnumeratesOnce(SourceExecutionPermissions permissions, int attempts)
    {
        var source = new PartitionedSalesSource([new(null, null, 1m)], [new("x", 2, null)], [new(null, null, 2m)])
        {
            Decline = true,
        };
        const string sql = "select Count(*) from #schema.sales() group by Region, Product";
        using var query = InstanceCreator.CompileForExecution(
            sql,
            Guid.NewGuid().ToString("N"),
            source.Provider(permissions),
            _logger,
            Options
        );
        using var table = query.RunTable(TestContext.CancellationToken);
        CollectionAssert.AreEqual(new long[] { 2, 1 }, table.Select(row => row.GetValue<long>(0)).ToArray());
        Assert.AreEqual(attempts, source.Attempts);
        Assert.AreEqual(1, source.Enumerations);
    }
}
