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
    public void IntegerKeysHandleChangingRangesAndDictionarySpills(SourceExecutionPermissions permissions)
    {
        int[] keys = [0, 1, 2, 3, 4, 5, 6, 7, -1, int.MinValue, int.MaxValue];
        var batches = Enumerable
            .Range(0, 6)
            .Select(batch =>
                Enumerable
                    .Range(0, 8192)
                    .Select(i => new Sale(null, null, batch + 0.1m, keys[(batch * 3 + i) % keys.Length]))
                    .ToArray()
            )
            .ToArray();
        var source = new PartitionedSalesSource(batches) { Stored = true };
        var expected = batches.SelectMany(batch => batch).GroupBy(row => row.Units).ToArray();
        using var query = InstanceCreator.CompileForExecution(
            "select Units, Sum(Amount), Count(*) from #schema.sales() group by Units",
            Guid.NewGuid().ToString("N"),
            source.Provider(permissions),
            _logger,
            Options
        );

        using var table = query.RunTable(TestContext.CancellationToken);
        var rows = table.ToArray();
        Assert.HasCount(expected.Length, rows);
        for (var i = 0; i < expected.Length; i++)
        {
            Assert.AreEqual(expected[i].Key, rows[i].GetValue<int>(0));
            Assert.AreEqual(expected[i].Sum(item => item.Amount), rows[i].GetValue<decimal?>(1));
            Assert.AreEqual(expected[i].LongCount(), rows[i].GetValue<long>(2));
        }
        Assert.AreEqual(0, source.Replayed);
        Assert.AreEqual(permissions == SourceExecutionPermissions.OrderedPartitions ? 1 : 0, source.Attempts);
    }
}
