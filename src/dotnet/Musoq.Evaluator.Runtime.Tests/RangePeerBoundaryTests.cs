using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Runtime.Helpers;

namespace Musoq.Evaluator.Tests;

[TestClass]
public sealed class RangePeerBoundaryTests
{
    [TestMethod]
    public void RandomPositionsRespectPeerGroupsAndPartitionOffsets()
    {
        int?[] ordered = [null, null, 0, 1, 1, 2, .. Enumerable.Repeat<int?>(3, 257), 4, 5, 5, 6];
        var keys = ordered.Reverse().ToArray();
        int[] indices = [-1, .. Enumerable.Range(0, ordered.Length).Reverse(), -1];
        foreach (var i in Enumerable.Range(0, ordered.Length).Reverse())
        {
            Assert.AreEqual(
                Array.IndexOf(ordered, ordered[i]),
                WindowFunctionHelpers.ResolveRangePeerFrameStart(keys, indices, 1, keys.Length, i)
            );
            Assert.AreEqual(
                Array.LastIndexOf(ordered, ordered[i]),
                WindowFunctionHelpers.ResolveRangePeerFrameEnd(keys, indices, 1, keys.Length, i)
            );
        }
    }

    [TestMethod]
    public void SequentialRunsHaveLinearComparisonCostAndRandomLookupsRemainLogarithmic()
    {
        var comparisons = 0;
        var indices = Enumerable.Range(0, 4096).ToArray();
        var keys = indices.Select(i => new Key(i / 2, () => comparisons++)).ToArray();
        for (var i = 0; i < keys.Length; )
            i = WindowFunctionHelpers.ResolveRangePeerFrameEnd(keys, indices, 0, keys.Length, i) + 1;
        Assert.IsLessThanOrEqualTo(keys.Length * 2, comparisons);

        Array.Fill(keys, keys[0]);
        comparisons = 0;
        Assert.AreEqual(
            keys.Length - 1,
            WindowFunctionHelpers.ResolveRangePeerFrameEnd(keys, indices, 0, keys.Length, 42)
        );
        Assert.IsLessThan(32, comparisons);
    }

    private sealed record Key(int Value, Action OnComparison) : IComparable<Key>
    {
        public int CompareTo(Key? other)
        {
            OnComparison();
            return other is null ? 1 : Value.CompareTo(other.Value);
        }
    }
}
