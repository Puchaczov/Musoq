using System;
using System.Collections.Generic;
using System.Threading;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Runtime;
using Musoq.Schema.DataSources;

namespace Musoq.Evaluator.Tests;

[TestClass]
public sealed class OrderedDoubleAggregateTests
{
    private const int KeyCount = 128;
    private const int ExtraReadings = 50_000;

    [TestMethod]
    public void RecycledPartitionSharesPageCapacityAcrossChangingKeys()
    {
        var groups = new List<Group>();
        var ran = OrderedDoubleAggregate<int, int, Group>.TryRun(
            new RotatingSource(),
            [],
            null,
            TestContext.CancellationToken,
            "readings",
            2,
            1024,
            null,
            groups,
            new Readings()
        );

        Assert.IsTrue(ran);
        Assert.HasCount(KeyCount, groups);
        for (var key = 0; key < KeyCount; key++)
        {
            var count = KeyCount + ExtraReadings;
            Assert.AreEqual((long)count, groups[key].Rows);
            Assert.AreEqual((double)key * count, groups[key].Sum);
        }
    }

    public TestContext TestContext { get; set; } = null!;

    private sealed class Group
    {
        public long Rows;
        public double Sum;
    }

    private readonly struct Readings : IOrderedDoubleOperations<int, int, Group>
    {
        public int ReadKey(scoped in int row) => row;

        public double? ReadValue(scoped in int row) => row;

        public Group Create(int key) => new();

        public void Apply(Group group, scoped ReadOnlySpan<double> values, long rows)
        {
            group.Rows += rows;
            foreach (var value in values)
                group.Sum += value;
        }
    }

    private sealed class RotatingSource : RowSource<int>, IPartitionedRowSource<int>
    {
        public override IEnumerable<IReadOnlyList<int>> Chunks => throw new InvalidOperationException();

        public bool TryConsumePartitions(
            IOrderedPartitionConsumer<int> consumer,
            int maximumParallelism,
            CancellationToken token
        )
        {
            // One live block fits easily. Retaining each key's largest block would
            // require over 48 MiB even before counting page headers.
            for (var hotKey = 0; hotKey < KeyCount; hotKey++)
            {
                token.ThrowIfCancellationRequested();
                var block = consumer.CreatePartition();
                for (var key = 0; key < KeyCount; key++)
                    Assert.IsTrue(block.TryAdd(key));
                for (var i = 0; i < ExtraReadings; i++)
                    if (!block.TryAdd(hotKey))
                        Assert.Fail($"Unexpected replay while collecting key {hotKey}.");
                Assert.IsTrue(consumer.TryCommit(block));
            }
            return true;
        }
    }
}
