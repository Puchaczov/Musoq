using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Runtime;
using Musoq.Schema.DataSources;

namespace Musoq.Evaluator.Tests;

[TestClass]
public sealed class PartitionedAggregateChunkTests
{
    private sealed class Group(int key)
    {
        public int Key { get; } = key;
        public int Count { get; set; }
    }

    private sealed class Source(IEnumerable<IReadOnlyList<int>> chunks) : RowSource<int>
    {
        public override IEnumerable<IReadOnlyList<int>> Chunks => chunks;
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void SlicesAndSparseKeysPreserveOrderAndMultiplicityAcrossBatches(bool replay)
    {
        int[] first = [1, 2, 3, 4, 5, 6, 7, 8];
        int[] view = [41, int.MinValue, int.MinValue + 1, 0, int.MinValue, int.MaxValue, 0, 42];
        var custom = new List<int> { int.MaxValue, int.MaxValue - 1, -1, 0, int.MinValue, int.MaxValue };
        var source = new Source(
            new List<IReadOnlyList<int>>
            {
                first,
                first,
                new RowChunk<int>(view, 1, 6),
                custom,
                Array.Empty<int>(),
                first,
            }
        );
        var groups = new List<Group>();

        bool Add(scoped in int key, Group group, ref DecimalAggregationBounds proof)
        {
            if (replay && !proof.TryInclude(key == int.MaxValue ? decimal.MaxValue : 1m))
                return false;
            group.Count++;
            return true;
        }

        var ran = PartitionedAggregate<int, int, Group>.TryRun(
            source,
            source.Chunks,
            null,
            CancellationToken.None,
            "Keys",
            2,
            false,
            false,
            128,
            null,
            groups,
            static (scoped in int key) => key,
            static key => new Group(key),
            Add,
            static (destination, partial) => destination.Count += partial.Count
        );

        Assert.IsTrue(ran);
        var expected = first
            .Concat(first)
            .Concat(view.Skip(1).Take(6))
            .Concat(custom)
            .Concat(first)
            .GroupBy(key => key)
            .Select(g => (g.Key, Count: g.Count()))
            .ToArray();
        CollectionAssert.AreEqual(expected, groups.Select(g => (g.Key, g.Count)).ToArray());
    }
}
