using System;
using System.Collections.Generic;
using System.Threading;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Runtime;
using Musoq.Schema.DataSources;

namespace Musoq.Evaluator.Tests;

[TestClass]
public sealed class IndexedIntegralSumTests
{
    [TestMethod]
    public void ARejectedBlockPublishesNoPrefixAndReplaysExactlyOnce()
    {
        var source = new Integers();
        var output = new List<long>();
        Assert.IsTrue(
            IndexedIntegralSum<int, long>.TryRun(
                source,
                [],
                null,
                TestContext.CancellationToken,
                "ledger",
                2,
                13,
                output,
                new Projection()
            )
        );
        Assert.HasCount(1, output);
        Assert.AreEqual(source.Count + 2L, output[0]);
    }

    [TestMethod]
    public void CancellationPreventsReadingTheNextPage()
    {
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(TestContext.CancellationToken);
        var source = new Integers(cancellation);
        var output = new List<long>();
        Assert.ThrowsExactly<OperationCanceledException>(() =>
            IndexedIntegralSum<int, long>.TryRun(
                source,
                [],
                null,
                cancellation.Token,
                "ledger",
                2,
                13,
                output,
                new Projection()
            )
        );
        Assert.IsEmpty(output);
    }

    public TestContext TestContext { get; set; } = null!;

    private readonly struct Projection : IIndexedIntegralSumOperations<int, long>
    {
        public int? ReadKey(scoped in int row) => row % 13;

        public long? ReadValue(scoped in int row) => row;

        public long Create(int? key, long? sum) => sum!.Value;
    }

    private sealed class Integers(CancellationTokenSource? cancellation = null)
        : RowSource<int>,
            IPartitionedRowSource<int>
    {
        internal int Count { get; private set; }

        public override IEnumerable<IReadOnlyList<int>> Chunks => throw new InvalidOperationException();

        public bool TryConsumePartitions(
            IOrderedPartitionConsumer<int> consumer,
            int maximumParallelism,
            CancellationToken token
        )
        {
            var first = consumer.CreatePartition();
            Assert.IsTrue(first.TryAdd(1));
            Assert.IsTrue(consumer.TryCommit(first));
            var block = consumer.CreatePartition();
            cancellation?.Cancel();
            do
            {
                if (++Count > 4_194_304)
                    Assert.Fail("Unbounded speculation");
            } while (block.TryAdd(1));
            Assert.IsFalse(consumer.TryCommit(block));
            for (var index = 0; index < Count; index++)
                consumer.ConsumeSerial(1);
            consumer.ConsumeSerial(1);
            return true;
        }
    }
}
