using System;
using System.Collections.Generic;
using System.Numerics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Runtime;

namespace Musoq.Evaluator.Tests;

[TestClass]
public sealed class DecimalAggregationBoundsTests
{
    [TestMethod]
    public void ContributionsMatchTheExactCoefficientLimitAcrossScales()
    {
        decimal?[] inputs =
        [
            null,
            -12.0m,
            new decimal(0, 0, 0, true, 6),
            uint.MaxValue,
            uint.MaxValue + 1m,
            new decimal(-1, -1, 0, true, 0),
            new decimal(0, 0, 1, false, 1),
            0.000000001m,
            0.0000000001m,
            -1234567.8900m,
            new decimal(-1, -1, 0, false, 5),
            new decimal(1, 0, 0, true, 18),
            new decimal(1, 0, 0, false, 28),
            decimal.MinValue,
            decimal.MaxValue,
        ];

        foreach (var first in inputs)
        foreach (var second in inputs)
        foreach (var third in inputs)
        {
            var left = new DecimalAggregationBounds();
            var right = new DecimalAggregationBounds();
            Assert.IsTrue(left.TryInclude(first));
            Assert.IsTrue(right.TryInclude(second));
            var sequential = left;

            var pair = Fits([first, second]);
            Assert.AreEqual(pair, sequential.TryInclude(second));
            Assert.AreEqual(pair, left.TryCombine(in right));
            if (!pair)
                continue;

            var triple = Fits([first, second, third]);
            Assert.AreEqual(triple, sequential.TryInclude(third));
            Assert.AreEqual(triple, left.TryInclude(third));
        }
    }

    [TestMethod]
    public void NullableAndDirectInputsAgreeAtTheCountBoundary()
    {
        var bound = new DecimalAggregationBounds();
        Assert.IsTrue(bound.TryInclude(-1m));
        var all = new DecimalAggregationBounds();
        for (var bit = 0; bit < 63; ++bit)
        {
            Assert.IsTrue(all.TryCombine(in bound));
            if (bit < 62)
            {
                var other = bound;
                Assert.IsTrue(bound.TryCombine(in other));
            }
        }

        Assert.IsTrue(all.TryInclude(null));
        Assert.IsFalse(all.TryInclude(0m));
        Assert.IsFalse(all.TryInclude((decimal?)1m));
        var serial = DecimalAggregationBounds.Serial;
        Assert.IsTrue(serial.TryInclude(decimal.MaxValue));
        Assert.IsTrue(serial.TryInclude((decimal?)decimal.MaxValue));
    }

    [TestMethod]
    public void NormalizingAValueBeyond64BitsRetainsItsMagnitudeAtMerge()
    {
        var prefix = new DecimalAggregationBounds();
        var tail = new DecimalAggregationBounds();
        Assert.IsTrue(prefix.TryInclude(ulong.MaxValue));
        Assert.IsTrue(prefix.TryInclude(0.1m));
        Assert.IsTrue(tail.TryInclude(0.0000000001m));

        Assert.IsFalse(prefix.TryCombine(in tail));
    }

    private static bool Fits(IEnumerable<decimal?> inputs)
    {
        BigInteger maximum = 0;
        var scale = 0;
        var count = 0;
        foreach (var input in inputs)
        {
            if (input is not { } value)
                continue;
            var parts = decimal.GetBits(value);
            var coefficient =
                (BigInteger)(uint)parts[0] + ((BigInteger)(uint)parts[1] << 32) + ((BigInteger)(uint)parts[2] << 64);
            var common = Math.Max(scale, value.Scale);
            maximum = BigInteger.Max(
                maximum * BigInteger.Pow(10, common - scale),
                coefficient * BigInteger.Pow(10, common - value.Scale)
            );
            scale = common;
            count++;
        }
        return count * maximum < (BigInteger.One << 96);
    }
}
