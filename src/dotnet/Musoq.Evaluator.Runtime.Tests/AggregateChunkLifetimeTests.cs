using System;
using System.Collections.Generic;
using System.Threading;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Runtime;
using Musoq.Runtime.Diagnostics;
using Musoq.Schema.DataSources;

namespace Musoq.Evaluator.Tests;

[TestClass]
public sealed class AggregateChunkLifetimeTests
{
    private sealed class Total
    {
        public int Value;
    }

    private sealed class Input(IEnumerable<IReadOnlyList<int>> chunks) : RowSource<int>
    {
        public override IEnumerable<IReadOnlyList<int>> Chunks => chunks;
    }

    private static IEnumerable<IReadOnlyList<int>> ReusingBuffer()
    {
        var buffer = new int[1];
        for (var i = 1; i <= 4; i++)
        {
            buffer[0] = i;
            yield return buffer;
        }
    }

    private sealed class FailingSource : RowSource<string>, IPartitionedRowSource<string>
    {
        public override IEnumerable<IReadOnlyList<string>> Chunks => [];
        public IStringKeyPartition<string>? Pending { get; private set; }

        public bool TryConsumePartitions(
            IOrderedPartitionConsumer<string> consumer,
            int maximumParallelism,
            CancellationToken token
        )
        {
            Pending = (IStringKeyPartition<string>)consumer.CreatePartition();
            Assert.IsTrue(Pending.TryAdd("west", 1));
            throw new InvalidOperationException("Provider stopped");
        }
    }

    [TestMethod]
    public void WorkerFailureRetiresUncommittedStringHints()
    {
        var source = new FailingSource();
        var output = new List<Total>();
        var error = Assert.ThrowsExactly<InvalidOperationException>(() =>
            PartitionedAggregate<string, string, Total>.TryRun(
                source,
                source.Chunks,
                null,
                CancellationToken.None,
                "r:1",
                2,
                true,
                false,
                128,
                null,
                output,
                static (scoped in string row) => row,
                static _ => new Total(),
                static (scoped in string row, Total group, ref DecimalAggregationBounds proof) => true,
                static (_, _) => { }
            )
        );
        Assert.AreEqual("Provider stopped", error.Message);
        Assert.IsEmpty(output);
        Assert.IsNotNull(source.Pending);
        Assert.IsFalse(source.Pending.TryAdd("west", 1));
    }

    [TestMethod]
    [DataRow(false, false)]
    [DataRow(true, false)]
    [DataRow(false, true)]
    [DataRow(true, true)]
    public void ReusableChunksAreConsumedBeforeNextMove(bool progress, bool profile)
    {
        var source = new Input(ReusingBuffer());
        var result = new Total();
        Assert.IsTrue(TrySum(source, progress, profile, result));
        Assert.AreEqual(10, result.Value);
    }

    [TestMethod]
    [DataRow(false, false)]
    [DataRow(true, false)]
    [DataRow(false, true)]
    [DataRow(true, true)]
    public void DiagnosticsKeepSmallStoredInputOnTheSerialPath(bool progress, bool profile)
    {
        var source = new Input(new IReadOnlyList<int>[] { new[] { 1 }, new[] { 2 }, new[] { 3 }, new[] { 4 } });
        var result = new Total();
        Assert.IsFalse(TrySum(source, progress, profile, result));
        Assert.AreEqual(0, result.Value);
    }

    private static bool TrySum(Input source, bool progress, bool profile, Total result)
    {
        var chunks = DataSourceLifecycle.Read(source, "test", "rows", "r", "r:1");
        if (progress)
        {
            var context = new QueryRunContext(CancellationToken.None, queryProgress: (_, _) => { });
            chunks = QueryProgressRuntime.WrapChunks(chunks, context, "r:1");
        }
        if (profile)
            chunks = ProfiledChunkedEnumerable<int>.Create(
                chunks,
                new SourceProfileRecorder("r", StopwatchProfileClock.Instance)
            );

        return PartitionedAggregate<int, int, Total>.TryRun(
            source,
            chunks,
            null,
            CancellationToken.None,
            "r:1",
            2,
            false,
            true,
            128,
            null,
            [result],
            static (scoped in int row) => 0,
            static _ => new Total(),
            static (scoped in int row, Total group, ref DecimalAggregationBounds proof) =>
            {
                group.Value += row;
                return true;
            },
            static (total, partial) => total.Value += partial.Value
        );
    }
}
