using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Runtime;
using Musoq.Runtime.Helpers;

namespace Musoq.Evaluator.Tests;

[TestClass]
public sealed class OrderedJoinStorageTests
{
    private sealed record Item(int? Key, int Id);

    private readonly record struct ReverseKey(int Value) : IComparable<ReverseKey>
    {
        public int CompareTo(ReverseKey other) => other.Value.CompareTo(Value);
    }

    [TestMethod]
    public void RowBuffersRespectCustomOrderingAndSkipInvalidAsOfKeys()
    {
        var items = Enumerable.Range(0, 512).Select(i => new Item(i, i)).ToArray();
        var range = RangeJoinIndex<Item, ReverseKey>.Create(
            items,
            row => new ReverseKey(row.Id),
            BinaryOpKind.GreaterOrEqual
        );
        var expectedId = 511;
        foreach (var item in range.Find(new ReverseKey(497)))
            Assert.AreSame(items[expectedId--], item);
        Assert.AreEqual(496, expectedId);

        var asof = AsOfJoinIndex<Item, double, int>.Create(
            items,
            null,
            row => row.Id % 32 == 0 ? row.Id : double.NaN,
            BinaryOpKind.GreaterOrEqual
        );
        Assert.AreSame(items[480], asof.Find(default, 511));
        Assert.IsNull(asof.Find(default, -1));
    }

    [TestMethod]
    [DataRow(false, false)]
    [DataRow(false, true)]
    [DataRow(true, false)]
    [DataRow(true, true)]
    public void FilteredAndRepeatedKeysPreserveOrderAcrossChunks(bool reverse, bool partitioned)
    {
        var items = Enumerable.Range(0, 129).Select(i => new Item(i % 9 == 0 ? null : i / 3, i)).ToArray();
        if (reverse)
            Array.Reverse(items);
        var chunks = items.Chunk(17).ToArray();
        var range = partitioned
            ? RangeJoinIndex<Item, int?>.CreateFromChunks(
                chunks,
                row => row.Id % 2,
                row => row.Key,
                BinaryOpKind.GreaterOrEqual
            )
            : RangeJoinIndex<Item, int?>.CreateFromChunks(chunks, row => row.Key, BinaryOpKind.GreaterOrEqual);
        var asof = AsOfJoinIndex<Item, int?, int>.CreateFromChunks(
            chunks,
            partitioned ? row => new NativeEqualityKey<int>(true, row.Id % 2) : null,
            row => row.Key,
            BinaryOpKind.GreaterOrEqual,
            row => row.Id,
            true,
            default
        );
        foreach (var probe in new[] { -1, 0, 3, 29, 100 })
        {
            var expected = items
                .Where(row => row.Key <= probe && (!partitioned || row.Id % 2 == 0))
                .OrderBy(row => row.Key)
                .ToArray();
            var matches = partitioned ? range.Find(0, probe) : range.Find(probe);
            var observed = new List<Item>();
            foreach (var row in matches)
                observed.Add(row);
            CollectionAssert.AreEqual(expected, observed);
            Assert.AreSame(
                expected.OrderByDescending(row => row.Key).ThenByDescending(row => row.Id).FirstOrDefault(),
                asof.Find(new NativeEqualityKey<int>(true, 0), probe)
            );
        }
    }

    [TestMethod]
    public void OrderedKeysAndEmptyChunksSupportStrictAndInclusiveProbes()
    {
        var items = Enumerable.Range(0, 64).Select(i => new Item(i, i)).ToArray();
        IReadOnlyList<Item>[] chunks = [items[..32], Array.Empty<Item>(), items[32..]];
        var asof = AsOfJoinIndex<Item, int?, int>.CreateFromChunks(
            chunks,
            null,
            row => row.Key,
            BinaryOpKind.GreaterThan
        );
        var range = RangeJoinIndex<Item, int?>.CreateFromChunks(chunks, row => row.Key, BinaryOpKind.LessOrEqual);
        Assert.AreSame(items[31], asof.Find(default, 32));
        Assert.IsNull(asof.Find(default, 0));
        Assert.IsNull(asof.Find(default, null));
        var index = 32;
        foreach (var row in range.Find(32))
            Assert.AreSame(items[index++], row);
        Assert.AreEqual(items.Length, index);
    }
}
