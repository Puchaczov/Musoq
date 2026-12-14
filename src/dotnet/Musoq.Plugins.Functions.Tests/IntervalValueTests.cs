using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Musoq.Plugins.Functions.Tests;

[TestClass]
public sealed class IntervalValueTests
{
    [TestMethod]
    public void NormalizedSetAlgebraAgreesWithPointMembership()
    {
        var random = new Random(4096);
        for (int run = 0; run < 100; run++)
        {
            var a = Make(out var first);
            var b = Make(out var second);
            var union = a.Union(b);
            var intersection = a.Intersection(b);
            var difference = a.Difference(b);
            var exclusive = a.SymmetricDifference(b);
            Assert.AreEqual(a, a.Union(a));
            Assert.AreEqual(union.GetHashCode(), b.Union(a).GetHashCode());
            Assert.AreEqual(!intersection.Equals(default(IntervalSet<int>)), a.Overlaps(b));
            Assert.IsTrue(union.Contains(a));
            for (int j = 0; j < 32; j++)
            {
                Assert.AreEqual(first[j] || second[j], union.Contains(j));
                Assert.AreEqual(first[j] && second[j], intersection.Contains(j));
                Assert.AreEqual(first[j] && !second[j], difference.Contains(j));
                Assert.AreEqual(first[j] != second[j], exclusive.Contains(j));
            }
            foreach (var set in new[] { union, intersection, difference, exclusive })
            {
                for (int j = 0; j < set.Count; j++)
                {
                    Assert.IsFalse(set[j].IsEmpty);
                    if (j != 0)
                        Assert.IsTrue(set[j - 1].End < set[j].Start);
                }
            }
        }

        IntervalSet<int> Make(out bool[] points)
        {
            points = new bool[32];
            IntervalSet<int> value = default;
            for (int j = 0; j < 10; j++)
            {
                var start = random.Next(28);
                var end = start + random.Next(5);
                value = value.Union(new IntervalSet<int>(new Interval<int>(start, end)));
                for (int k = start; k < end; k++)
                    points[k] = true;
            }
            return value;
        }
    }

    [TestMethod]
    public void BoundsAndContainmentUseHalfOpenSemantics()
    {
        var period = new Interval<int>(1, 4);
        Assert.IsTrue(period.Contains(1));
        Assert.IsFalse(period.Contains(4));
        Assert.IsTrue(period.Contains(new Interval<int>(2, 4)));
        Assert.IsFalse(period.Overlaps(new Interval<int>(4, 7)));
        Assert.IsTrue(period.Contains(new Interval<int>(7, 7)));
        Assert.IsFalse(period.Overlaps(new Interval<int>(2, 2)));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Interval<int>(5, 4));
        Assert.Throws<OverflowException>(() => new Interval<double>(double.NaN, 1));
    }
}
