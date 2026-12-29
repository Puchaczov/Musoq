using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Runtime;

namespace Musoq.Evaluator.Tests;

[TestClass]
public sealed class IntegralOffsetSumsTests
{
    [TestMethod]
    public void MixedSignedOffsetsAgreeWithIndependentCheckedSumsAtEveryPrefix()
    {
        long[] offsets = [8, -20, 42, -7, 0, 8, 1, -3];
        var sums = new IntegralOffsetSums(offsets);
        var expected = new long[offsets.Length];
        sums.Add(null);
        Assert.IsFalse(sums.HasValue);
        var random = new Random(1501);
        for (var n = 0; n < 300; n++)
        {
            long? next = n % 5 == 1 ? null : random.NextInt64(-10000000, 10000000);
            sums.Add(next);
            for (var i = 0; i < offsets.Length; i++)
            {
                if (next.HasValue)
                    expected[i] = checked(expected[i] + (next.Value + offsets[i]));
                Assert.AreEqual(expected[i], sums.GetSum(i));
            }
        }
        Assert.IsTrue(sums.HasValue);
    }

    [TestMethod]
    public void InterpolationUsesTheFullSignedOffsetRangeAndOwnsItsInputs()
    {
        long[] offsets = [long.MaxValue, long.MinValue, 0, -42];
        var sums = new IntegralOffsetSums(offsets);
        offsets[3] = 77;
        sums.Add(0);
        Assert.AreEqual(long.MaxValue, sums.GetSum(0));
        Assert.AreEqual(long.MinValue, sums.GetSum(1));
        Assert.AreEqual(0L, sums.GetSum(2));
        Assert.AreEqual(-42L, sums.GetSum(3));
        Assert.ThrowsExactly<OverflowException>(() => sums.Add(0));
    }

    [TestMethod]
    public void UnderflowInRowExpressionRetainsIndependentAccumulators()
    {
        var sums = new IntegralOffsetSums([-2, 0, 4]);
        sums.Add(long.MinValue);
        sums.Add(null);
        sums.Add(1);
        Assert.AreEqual(long.MaxValue - 2, sums.GetSum(0));
        Assert.AreEqual(long.MinValue + 1, sums.GetSum(1));
        Assert.AreEqual(long.MinValue + 9, sums.GetSum(2));
        Assert.ThrowsExactly<OverflowException>(() => sums.Add(10));
    }
}
