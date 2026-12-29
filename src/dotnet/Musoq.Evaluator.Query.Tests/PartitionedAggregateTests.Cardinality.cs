using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter;
using Musoq.Evaluator.Tests.Schema.Generic;

namespace Musoq.Evaluator.Tests;

public sealed partial class PartitionedAggregateTests
{
    [TestMethod]
    public void RepeatingPrefixPreservesCountsAcrossStoredChunks()
    {
        const int keys = 4096;
        var batch = Enumerable.Range(0, keys * 8).Select(i => new Sale(null, null, 1m, i % keys)).ToArray();
        var source = new PartitionedSalesSource(batch, batch, batch, batch) { Stored = true };
        using var query = InstanceCreator.CompileForExecution(
            "select Units, Count(*) from #schema.sales() group by Units",
            Guid.NewGuid().ToString("N"),
            source.Provider(SourceExecutionPermissions.ConcurrentRowProcessing),
            _logger,
            Options
        );

        using var table = query.RunTable(TestContext.CancellationToken);
        var result = table.ToArray();
        Assert.HasCount(keys, result);
        for (var index = 0; index < result.Length; index++)
        {
            Assert.AreEqual(index, result[index].GetValue<int>(0));
            Assert.AreEqual(32L, result[index].GetValue<long>(1));
        }
    }

    [TestMethod]
    [DataRow(512)]
    [DataRow(2048)]
    [DataRow(4096)]
    [DataRow(8192)]
    [DataRow(16384)]
    [DataRow(32768)]
    public void DistinctPrefixCanBeFollowedByRepeatedKeys(int distinct) =>
        AssertDistinctPrefix(distinct, Options, distinct == 32768);

    [TestMethod]
    public void SmallPerWorkerBudgetKeepsTheEarlyCutoff()
    {
        var limited = new CompilationOptions(
            ParallelizationMode.Full,
            usePrimitiveTypeValidation: false,
            maxDegreeOfParallelismOverride: 64
        );
        AssertDistinctPrefix(4096, limited, true);
    }

    private void AssertDistinctPrefix(int distinct, CompilationOptions options, bool replay)
    {
        const int rows = 32768;
        var batch = Enumerable.Range(0, rows).Select(i => new Sale(null, null, 1m, i % distinct)).ToArray();
        var source = new PartitionedSalesSource(batch);
        using var query = InstanceCreator.CompileForExecution(
            "select Units, Sum(Amount), Count(*) from #schema.sales() group by Units",
            Guid.NewGuid().ToString("N"),
            source.Provider(),
            _logger,
            options
        );

        using var table = query.RunTable(TestContext.CancellationToken);
        var result = table.ToArray();
        Assert.AreEqual(1, source.Attempts);
        Assert.AreEqual(replay ? rows : 0, source.Replayed);
        Assert.HasCount(distinct, result);
        for (var index = 0; index < result.Length; index++)
        {
            Assert.AreEqual(index, result[index].GetValue<int>(0));
            Assert.AreEqual((decimal)(rows / distinct), result[index].GetValue<decimal?>(1));
            Assert.AreEqual((long)(rows / distinct), result[index].GetValue<long>(2));
        }
    }
}
