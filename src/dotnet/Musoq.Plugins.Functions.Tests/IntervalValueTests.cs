using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Musoq.Plugins.Functions.Tests;

[TestClass]
public sealed class IntervalValueTests
{
    [TestMethod]
    public void MergedAggregateStatesMatchIndependentActivityCounts()
    {
        var random = new Random(531);
        for (int run = 0; run < 100; run++)
        {
            var coverage = new CoveredDurationKernel<int, long, IntIntervalMeasure>.State[2];
            var peak = new PeakConcurrencyKernel<int>.State[2];
            var union = new IntervalUnionKernel<int>.State[2];
            int[] activity = new int[64];
            for (int i = 0; i < 64; i++)
            {
                var start = random.Next(60);
                var item = new Interval<int>(start, start + random.Next(5));
                for (int j = start; j < item.End; j++)
                    activity[j]++;
                CoveredDurationKernel<int, long, IntIntervalMeasure>.Set(ref coverage[i % 2], item);
                PeakConcurrencyKernel<int>.Set(ref peak[i % 2], item);
                IntervalUnionKernel<int>.Set(ref union[i % 2], item);
            }
            CoveredDurationKernel<int, long, IntIntervalMeasure>.Merge(ref coverage[0], coverage[1]);
            PeakConcurrencyKernel<int>.Merge(ref peak[0], peak[1]);
            IntervalUnionKernel<int>.Merge(ref union[0], union[1]);
            var result = IntervalUnionKernel<int>.Get(union[0])!.Value;
            long maximum = 0,
                busy = 0;
            for (int j = 0; j < activity.Length; j++)
            {
                maximum = Math.Max(maximum, activity[j]);
                if (activity[j] > 0)
                    busy++;
                Assert.AreEqual(activity[j] > 0, result.Contains(j));
            }
            Assert.AreEqual(busy, CoveredDurationKernel<int, long, IntIntervalMeasure>.Get(coverage[0]));
            Assert.AreEqual(maximum, PeakConcurrencyKernel<int>.Get(peak[0]));
            IntervalUnionKernel<int>.Reset(ref union[0]);
            Assert.IsNull(IntervalUnionKernel<int>.Get(union[0]));
        }
    }

    [TestMethod]
    public void MergingPartialSetGroupsRetainsKnownEmptyCoverage()
    {
        IntervalUnionSetKernel<int>.State target = default,
            source = default;
        IntervalUnionSetKernel<int>.Set(ref target, null);
        Assert.IsNull(IntervalUnionSetKernel<int>.Get(target));
        IntervalUnionSetKernel<int>.Set(ref source, default(IntervalSet<int>));
        IntervalUnionSetKernel<int>.Merge(ref target, source);
        Assert.AreEqual(0, IntervalUnionSetKernel<int>.Get(target)?.Count);
        IntervalUnionSetKernel<int>.Set(ref source, new IntervalSet<int>(new Interval<int>(1, 2)));
        Assert.AreEqual(0, IntervalUnionSetKernel<int>.Get(target)?.Count);
        IntervalUnionSetKernel<int>.Merge(ref target, source);
        IntervalUnionSetKernel<int>.Reset(ref source);
        Assert.AreEqual(1, IntervalUnionSetKernel<int>.Get(target)?.Count);
    }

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
