using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Musoq.Plugins.Functions.Tests;

[TestClass]
public sealed class IntervalValueTests
{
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
