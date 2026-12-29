using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Plugins;
using Musoq.Runtime;

namespace Musoq.Evaluator.Tests;

[TestClass]
public sealed class OrderedBinaryBatchesTests
{
    [TestMethod]
    [DataRow(long.MaxValue, 1)]
    [DataRow(long.MinValue, -1)]
    public void AZeroNetBatchCannotHideOverflow(long initial, int delta)
    {
        var count = new CountAllAggregateKernel.State { Count = 5 };
        var sum = new SumAggregateKernel<long>.State { HasValue = true, Value = initial };
        var totals = new BinaryBatchTotals();
        totals.Add(delta);
        totals.Add(-delta);
        Assert.Throws<OverflowException>(() => totals.Commit(ref count, ref sum));
        Assert.AreEqual(initial, sum.Value);
        Assert.AreEqual(5L, count.Count);
    }

    [TestMethod]
    public void OrderedCommitHandlesEmptyAndMissingValuesAndCheckedCount()
    {
        var count = new CountAllAggregateKernel.State();
        var sum = new SumAggregateKernel<long>.State();
        var totals = new BinaryBatchTotals();
        totals.Commit(ref count, ref sum);
        Assert.AreEqual(0L, count.Count);
        totals.Add(null);
        totals.Commit(ref count, ref sum);
        Assert.IsFalse(sum.HasValue);
        Assert.AreEqual(1L, count.Count);
        totals.Add(-12);
        totals.Add(13);
        totals.Commit(ref count, ref sum);
        Assert.IsTrue(sum.HasValue);
        Assert.AreEqual(1L, sum.Value);
        Assert.AreEqual(4L, count.Count);
        count.Count = long.MaxValue;
        Assert.Throws<OverflowException>(() => totals.Commit(ref count, ref sum));
        Assert.AreEqual(1L, sum.Value);
    }

    [TestMethod]
    public void FailuresAreRethrownInSourceOrderWithoutWrapping()
    {
        using var rows = OrderedBinaryBatches
            .Read<int, object>(
                [Enumerable.Range(0, 40).ToArray()],
                4,
                default,
                static () => new object(),
                static (index, _) => index is 5 or 8 ? throw new InvalidOperationException($"row {index}") : default
            )
            .GetEnumerator();
        for (var i = 0; i < 5; i++)
            Assert.IsTrue(rows.MoveNext());
        var error = Assert.Throws<InvalidOperationException>(() => rows.MoveNext());
        Assert.AreEqual("row 5", error.Message);
    }

    [TestMethod]
    public void CancellationReleasesChunkAndPreservesOriginalToken()
    {
        using var cancellation = new CancellationTokenSource();
        var disposed = false;
        IEnumerable<IReadOnlyList<int>> Chunks()
        {
            try
            {
                yield return Enumerable.Range(0, 160).ToArray();
                Assert.Fail("Unexpected read after cancellation.");
            }
            finally
            {
                disposed = true;
            }
        }

        var rows = OrderedBinaryBatches.Read(
            Chunks(),
            2,
            cancellation.Token,
            static () => new object(),
            (index, _) =>
            {
                if (index == 3)
                    cancellation.Cancel();
                return default;
            }
        );
        var error = Assert.Throws<OperationCanceledException>(() => rows.ToList());
        Assert.AreEqual(cancellation.Token, error.CancellationToken);
        Assert.IsTrue(disposed);
    }

    [TestMethod]
    [DataRow(1)]
    [DataRow(2)]
    [DataRow(4)]
    public void BorrowedChunksAndReadersAreBoundedAndOrdered(int workers)
    {
        var created = 0;
        var completed = 0;
        var buffer = new int[259];
        IEnumerable<IReadOnlyList<int>> Chunks()
        {
            for (var n = 0; n < 2; n++)
            {
                Assert.AreEqual(n * buffer.Length, Volatile.Read(ref completed));
                for (var i = 0; i < buffer.Length; i++)
                    buffer[i] = n * buffer.Length + i;
                yield return buffer;
            }
        }

        var index = 0;
        foreach (
            var totals in OrderedBinaryBatches.Read(
                Chunks(),
                workers,
                default,
                () =>
                {
                    Interlocked.Increment(ref created);
                    return new int[1];
                },
                (row, lane) =>
                {
                    Assert.AreEqual(0, Interlocked.Exchange(ref lane[0], 1));
                    var result = new BinaryBatchTotals();
                    result.Add(row);
                    Interlocked.Increment(ref completed);
                    Volatile.Write(ref lane[0], 0);
                    return result;
                }
            )
        )
        {
            var count = new CountAllAggregateKernel.State();
            var sum = new SumAggregateKernel<long>.State();
            totals.Commit(ref count, ref sum);
            Assert.AreEqual((long)index++, sum.Value);
        }
        Assert.AreEqual(buffer.Length * 2, index);
        Assert.AreEqual(workers, created);
    }
}
