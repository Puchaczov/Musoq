using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Runtime.Helpers;

namespace Musoq.Evaluator.Tests;

[TestClass]
public sealed class WindowIntOrderTests
{
    [TestMethod]
    [DataRow(0)]
    [DataRow(1)]
    [DataRow(4)]
    [DataRow(8)]
    [DataRow(9)]
    [DataRow(64)]
    [DataRow(65)]
    [DataRow(1025)]
    public void StrictRunsAndInversionsPreserveRowPositionsInBothDirections(int count)
    {
        var keys = Enumerable
            .Range(0, count)
            .Select(i =>
                i == 0 ? int.MinValue
                : i == count - 1 ? int.MaxValue
                : i - 37
            )
            .ToArray();
        var positions = Enumerable.Range(0, count).ToArray();
        AssertOrder(keys, positions);
        AssertOrder(keys.Reverse().ToArray(), positions);
        if (count > 1)
        {
            (keys[^1], keys[^2]) = (keys[^2], keys[^1]);
            AssertOrder(keys, positions);
        }
    }

    [TestMethod]
    public void NoncontiguousPositionsAndPeerRunsRetainPairedSortOrder()
    {
        var keys = Enumerable.Range(0, 1025).ToArray();
        var positions = keys.ToArray();
        (positions[^1], positions[^2]) = (positions[^2], positions[^1]);
        AssertOrder(keys, positions);
        AssertOrder(keys.Select(key => key / 32).ToArray(), keys);
        AssertOrder(new int[keys.Length], positions);
    }

    private static void AssertOrder(int[] keys, int[] positions)
    {
        var builder = new WindowIntOrderBuilder(keys.Length);
        foreach (var position in positions)
            builder.Add(keys[position], position);
        foreach (var descending in new[] { false, true, false })
        {
            var expected = positions.ToArray();
            var normalized = positions
                .Select(i => unchecked((uint)(keys[i] ^ (descending ? int.MaxValue : int.MinValue))))
                .ToArray();
            Array.Sort(normalized, expected);
            var result = builder.ToSortedPartitionSet(descending);
            CollectionAssert.AreEqual(expected, result.Indices);
            CollectionAssert.AreEqual(keys, builder.OrderKeys);
            Assert.AreSame(result, builder.ToSortedPartitionSet(descending));
        }
    }
}
