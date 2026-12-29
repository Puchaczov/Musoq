using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter;
using Musoq.Evaluator.Tests.Schema.Generic;

namespace Musoq.Evaluator.Tests;

public sealed partial class PartitionedAggregateTests
{
    [TestMethod]
    public void StringHintsCannotSplitOrConflateKeysWhenSlotsCollideOrDisappear()
    {
        var copy = new string("east".AsSpan());
        var source = new PartitionedSalesSource(
            [new("east", 0, 1m), new("east", 0, 2m), new("East", 0, 4m), new(copy, 4096, 8m), new(null, 0, 16m)],
            [new("other", 0, 32m), new("east", -1, 64m), new(copy, int.MaxValue, 128m), new(null, -1, 256m)]
        )
        {
            StringKeyHint = sale => sale.Product!.Value,
        };
        const string sql = "select Region, Sum(Amount), Count(*) from #schema.sales() group by Region";
        using var query = InstanceCreator.CompileForExecution(
            sql,
            Guid.NewGuid().ToString("N"),
            source.Provider(),
            _logger,
            Options
        );

        for (var run = 1; run <= 2; run++)
        {
            using var result = query.RunTable(TestContext.CancellationToken);
            var rows = result.ToArray();

            Assert.HasCount(4, rows);
            Assert.AreEqual("east", rows[0].GetValue<string>(0));
            Assert.AreEqual(203m, rows[0].GetValue<decimal?>(1));
            Assert.AreEqual(5L, rows[0].GetValue<long>(2));
            Assert.AreEqual("East", rows[1].GetValue<string>(0));
            Assert.AreEqual(4m, rows[1].GetValue<decimal?>(1));
            Assert.IsNull(rows[2].GetValue<string>(0));
            Assert.AreEqual(272m, rows[2].GetValue<decimal?>(1));
            Assert.AreEqual("other", rows[3].GetValue<string>(0));
            Assert.AreEqual(32m, rows[3].GetValue<decimal?>(1));
            Assert.AreEqual(9 * run, source.HintedRows);
            Assert.AreEqual(0, source.Replayed);
        }
    }

    [TestMethod]
    public void HintCacheLeavesSerialReplayInSourceOrder()
    {
        const decimal large = 10000000000000000000000000000m;
        var source = new PartitionedSalesSource([new("same", 1, large)], [new("same", 1, -large), new("same", 1, 0.1m)])
        {
            StringKeyHint = _ => 0,
        };
        using var query = InstanceCreator.CompileForExecution(
            "select Region, Sum(Amount), Count(*) from #schema.sales() group by Region",
            Guid.NewGuid().ToString("N"),
            source.Provider(),
            _logger,
            Options
        );

        using var result = query.RunTable(TestContext.CancellationToken);
        var row = result.Single();

        Assert.AreEqual(0.1m, row.GetValue<decimal?>(1));
        Assert.AreEqual(3L, row.GetValue<long>(2));
        Assert.AreEqual(3, source.HintedRows);
        Assert.AreEqual(2, source.Replayed);
    }

    [TestMethod]
    [DataRow("select Sum(Amount) from #schema.sales()")]
    [DataRow("select Product, Sum(Amount) from #schema.sales() group by Product")]
    [DataRow("select Region, Product, Sum(Amount) from #schema.sales() group by Region, Product")]
    public void OtherGroupShapesDoNotRequestStringHints(string sql)
    {
        var source = new PartitionedSalesSource([new Sale("north", 1, 2m)]) { StringKeyHint = _ => 1 };
        using var query = InstanceCreator.CompileForExecution(
            sql,
            Guid.NewGuid().ToString("N"),
            source.Provider(),
            _logger,
            Options
        );
        using var result = query.RunTable(TestContext.CancellationToken);

        Assert.AreEqual(1, result.Count());
        Assert.AreEqual(1, source.Attempts);
        Assert.AreEqual(0, source.HintedRows);
    }

    [TestMethod]
    public void StringGroupsRetainOrdinalEqualityAndFirstAppearanceAcrossDifferentPartitionSizes()
    {
        string?[] names =
        [
            null,
            "",
            "A",
            "a",
            "Å",
            "A\u030a",
            "a\0b",
            .. Enumerable.Range(1, 200).Select(i => $"item-{i}"),
        ];
        var first = names.Select(name => new Sale(name, 0, 3m)).ToArray();
        var second = names
            .Reverse()
            .Select(name => new Sale(name is null ? null : new string(name.AsSpan()), 0, 1m))
            .ToArray();
        var source = new PartitionedSalesSource(first, second, [new(null, 0, 2m)], [], second, first);
        using var query = InstanceCreator.CompileForExecution(
            "select Region, Sum(Amount), Count(*) from #schema.sales() group by Region",
            Guid.NewGuid().ToString("N"),
            source.Provider(),
            _logger,
            Options
        );
        using var result = query.RunTable(TestContext.CancellationToken);
        var rows = result.ToArray();

        Assert.HasCount(names.Length, rows);
        for (var index = 0; index < names.Length; index++)
        {
            Assert.AreEqual(names[index], rows[index].GetValue<string>(0));
            Assert.AreEqual(index == 0 ? 10m : 8m, rows[index].GetValue<decimal?>(1));
            Assert.AreEqual(index == 0 ? 5L : 4L, rows[index].GetValue<long>(2));
        }
        Assert.AreEqual(1, source.Attempts);
        Assert.AreEqual(0, source.Replayed);
    }
}
