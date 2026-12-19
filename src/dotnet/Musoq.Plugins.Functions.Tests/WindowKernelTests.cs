using System;
using System.Threading;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Musoq.Plugins.Tests;

[TestClass]
public sealed class WindowKernelTests
{
    [TestMethod]
    public void TypedFrameAndRankingOperations_ShouldReturnExpectedValues()
    {
        decimal?[] values = [1m, 2m, null];
        int[] indices = [0, 1, 2];
        var frame = new WindowFrameContext<decimal?>(values, indices, 1, 0, 1);
        var peers = new WindowRankingContext(1, 0, 1, 1, 3);

        Assert.AreEqual(1m, FirstValueKernel<decimal>.Get(in frame));
        Assert.AreEqual(2m, NthValueKernel<decimal>.Get(in frame, 2));
        Assert.AreEqual(1L, RankKernel.Get(in peers));
    }

    [TestMethod]
    [DataRow(-1, 0, new int[] { 0, 0, 1 }, new int[] { 0, 1, 2 })]
    [DataRow(-3, -1, new int[] { 0, 0, 0 }, new int[] { -1, 0, 1 })]
    [DataRow(1, int.MaxValue, new int[] { 1, 2, 3 }, new int[] { 2, 2, 2 })]
    [DataRow(null, null, new int[] { 0, 0, 0 }, new int[] { 2, 2, 2 })]
    public void RowBounds_MatchResolvedBatchEndpoints(int? start, int? end, int[] starts, int[] ends)
    {
        decimal?[] values = [1m, null, 2m];
        int[] indices = [2, 0, 1];
        var expected = new decimal?[3];
        var actual = new decimal?[3];
        var resolved = new WindowBatchContext<decimal?, decimal?>(values, indices, starts, ends, expected);
        var computed = WindowBatchContext<decimal?, decimal?>.ForRows(values, indices, start, end, actual);
        for (var index = 0; index < indices.Length; index++)
        {
            Assert.AreEqual(starts[index], computed.FrameStarts[index]);
            Assert.AreEqual(ends[index], computed.FrameEnds[index]);
        }
        Assert.IsTrue(DecimalSumWindowBatch.TryEvaluate(in resolved));
        Assert.IsTrue(DecimalSumWindowBatch.TryEvaluate(in computed));
        CollectionAssert.AreEqual(expected, actual);
    }

    [TestMethod]
    public void DecimalBatch_WhenFramesOverlap_ShouldReturnExpectedSums()
    {
        decimal?[] values = [1.00m, 2.00m, null];
        int[] indices = [0, 1, 2];
        int[] starts = [0, 0, 1];
        int[] ends = [0, 1, 2];
        var results = new decimal?[3];
        var context = new WindowBatchContext<decimal?, decimal?>(values, indices, starts, ends, results);

        Assert.IsTrue(DecimalSumWindowBatch.TryEvaluate(in context));
        CollectionAssert.AreEqual(new decimal?[] { 1.00m, 3.00m, 2.00m }, results);
    }

    [TestMethod]
    public void DecimalBatch_WhenSignedMixedScaleFramesRepeat_ShouldReuseSerialResults()
    {
        var negativeZero = new decimal(0, 0, 0, true, 3);
        decimal?[] values = [null, 5.00m, -2.000m, negativeZero, null];
        int[] indices = [1, 2, 0, 3, 4];
        int[] starts = [-1, 0, 0, 3, 4];
        int[] ends = [2, 2, 2, 3, 3];
        var results = new decimal?[5];
        var context = new WindowBatchContext<decimal?, decimal?>(values, indices, starts, ends, results);

        Assert.IsTrue(DecimalSumWindowBatch.TryEvaluate(in context));

        CollectionAssert.AreEqual(new decimal?[] { 3.000m, 3.000m, 3.000m, negativeZero, null }, results);
        CollectionAssert.AreEqual(decimal.GetBits(3.000m), decimal.GetBits(results[0]!.Value));
        CollectionAssert.AreEqual(decimal.GetBits(negativeZero), decimal.GetBits(results[3]!.Value));
    }

    [TestMethod]
    public void DecimalBatch_WhenLaterFrameOverflows_ShouldDeclineWithoutPublishingEarlierFrames()
    {
        decimal?[] values = [-1m, 0m, decimal.MaxValue, 1m, -1m];
        int[] indices = [0, 1, 2, 3, 4];
        int[] starts = [0, 0, 2, 2, 2];
        int[] ends = [1, 1, 4, 4, 4];
        decimal?[] results = [42m, 42m, 42m, 42m, 42m];
        var context = new WindowBatchContext<decimal?, decimal?>(values, indices, starts, ends, results);

        Assert.IsFalse(DecimalSumWindowBatch.TryEvaluate(in context));

        CollectionAssert.AreEqual(new decimal?[] { 42m, 42m, 42m, 42m, 42m }, results);
    }

    [TestMethod]
    public void DecimalBatch_WhenRepeatedFrameIsCancelled_ShouldLeaveResultsUnpublished()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        decimal?[] results = [42m, 42m];

        Assert.Throws<OperationCanceledException>(() =>
        {
            var context = new WindowBatchContext<decimal?, decimal?>(
                new decimal?[] { -1m, 2m },
                [0, 1],
                [0, 0],
                [1, 1],
                results,
                cancellation.Token
            );
            DecimalSumWindowBatch.TryEvaluate(in context);
        });

        CollectionAssert.AreEqual(new decimal?[] { 42m, 42m }, results);
    }

    [TestMethod]
    public void Int32DistinctBatch_WhenFramesHaveAtMostThreeRows_ShouldCountOnlyDistinctNonNullValues()
    {
        int?[] values = [null, 2, 2, 3];
        long[] results = new long[4];
        var context = new WindowBatchContext<int?, long>(values, [0, 1, 2, 3], [0, 1, 0, 1], [0, 1, 2, 3], results);

        Assert.IsTrue(Int32DistinctWindowBatch.TryEvaluate(in context));

        CollectionAssert.AreEqual(new long[] { 0, 1, 1, 2 }, results);
    }

    [TestMethod]
    public void Int32DistinctBatch_WithWiderFrame_ShouldDeclineBeforeWriting()
    {
        int?[] values = [1, 2, 3, 4];
        long[] results = [42, 42, 42, 42];
        var context = new WindowBatchContext<int?, long>(values, [0, 1, 2, 3], [0, 0, 0, 0], [0, 1, 2, 3], results);

        Assert.IsFalse(Int32DistinctWindowBatch.TryEvaluate(in context));

        CollectionAssert.AreEqual(new long[] { 42, 42, 42, 42 }, results);
    }

    [TestMethod]
    public void Int32DistinctBatch_WhenCheckedSumOverflows_ShouldFailInFrameOrder()
    {
        Assert.Throws<OverflowException>(static () =>
        {
            int?[] values = [int.MaxValue, 1, -1];
            var context = new WindowBatchContext<int?, int?>(values, [0, 1, 2], [0, 0, 0], [0, 1, 2], new int?[3]);
            Int32DistinctWindowBatch.TryEvaluate(in context);
        });
    }
}
