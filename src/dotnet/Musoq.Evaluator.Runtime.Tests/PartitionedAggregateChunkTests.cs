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

    private sealed class BudgetSource(bool exceeds) : RowSource<int>, IPartitionedRowSource<int>
    {
        public override IEnumerable<IReadOnlyList<int>> Chunks => throw new InvalidOperationException();

        public bool TryConsumePartitions(
            IOrderedPartitionConsumer<int> consumer,
            int maximumParallelism,
            CancellationToken token
        )
        {
            for (var i = 0; i < 3; i++)
            {
                var partial = consumer.CreatePartition();
                Assert.IsTrue(partial.TryAdd(1));
                Assert.IsTrue(partial.TryAdd(2));
                Assert.IsTrue(consumer.TryCommit(partial));
            }

            var final = consumer.CreatePartition();
            Assert.IsTrue(final.TryAdd(3));
            Assert.AreEqual(!exceeds, final.TryAdd(4));
            var committed = consumer.TryCommit(final);
            Assert.AreEqual(!exceeds, committed);
            if (!committed)
            {
                consumer.ConsumeSerial(3);
                consumer.ConsumeSerial(4);
            }
            return true;
        }
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void PartitionBudgetReturnsUnusedAllowanceAndChecksExactRemainingBytes(bool exceeds)
    {
        var groups = new List<Group>();
        const long budget = 64L * 1024 * 1024;
        const int groupBytes = 1024;
        var ran = PartitionedAggregate<int, int, Group>.TryRun(
            new BudgetSource(exceeds),
            Array.Empty<IReadOnlyList<int>>(),
            null,
            CancellationToken.None,
            "Budget",
            2,
            true,
            false,
            groupBytes,
            key => key == 3 ? budget - 2 * groupBytes + (exceeds ? 1 : 0) : 0,
            groups,
            static (scoped in int key) => key,
            static key => new Group(key),
            static (scoped in int key, Group group, ref DecimalAggregationBounds bounds) =>
            {
                group.Count++;
                return true;
            },
            static (destination, partial) => destination.Count += partial.Count
        );
        Assert.IsTrue(ran);
        CollectionAssert.AreEqual(
            new[] { (1, 3), (2, 3), (3, 1), (4, 1) },
            groups.Select(group => (group.Key, group.Count)).ToArray()
        );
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
            new IReadOnlyList<int>[] { first, first, new RowChunk<int>(view, 1, 6), custom, Array.Empty<int>(), first }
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

    private readonly struct ResettableOperations(List<Group> released)
        : IPartitionedAggregateOperations<int, int, Group>,
            IReusablePartitionGroups<Group>
    {
        public int ReadKey(scoped in int row) => row;

        public Group Create(int key) => new(key);

        public bool Accumulate(scoped in int row, Group group, ref DecimalAggregationBounds bounds)
        {
            group.Count++;
            return true;
        }

        public void Merge(Group target, Group partial) => target.Count += partial.Count;

        public void ResetPartial(Group group)
        {
            released.Add(group);
            group.Count = 0;
        }
    }

    [TestMethod]
    public void RecycledSlotsAreChargedOnceAndNeverAliasPublishedGroups()
    {
        IReadOnlyList<int>[] chunks =
        [
            [1, 1],
            [1, 2, 1, 2],
            [3, 3],
            [4, 1, 4, 1],
        ];
        var source = new Source(chunks.Select(static chunk => chunk));
        var groups = new List<Group>();
        var released = new List<Group>();

        var ran = PartitionedAggregate<int, int, Group>.TryRun(
            source,
            source.Chunks,
            null,
            CancellationToken.None,
            "Keys",
            2,
            false,
            false,
            16L * 1024 * 1024,
            null,
            groups,
            new ResettableOperations(released)
        );

        Assert.IsTrue(ran);
        CollectionAssert.AreEqual(
            new[] { (1, 6), (2, 2), (3, 2), (4, 2) },
            groups.Select(group => (group.Key, group.Count)).ToArray()
        );
        Assert.HasCount(5, released);
        Assert.AreSame(released[0], released[2]);
        Assert.AreSame(released[0], released[3]);
        Assert.AreSame(released[1], released[4]);
        Assert.IsFalse(groups.Any(released.Contains));
    }
}
