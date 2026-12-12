using System;
using System.Collections;
using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Evaluator.Helpers;
using Musoq.Runtime.Helpers;
using Musoq.Schema.DataSources;

namespace Musoq.Evaluator.Tests.Runtime;

[TestClass]
public sealed class ChunkMaterializationTests
{
    [TestMethod]
    public void MaterializeChunkedRowsList_WithCovariantArraySlices_ShouldRespectOffsets()
    {
        var source = new[] { "skip", "first", "second", "skip" };
        IReadOnlyList<object>[] chunks = [new RowChunk<object>(source, 1, 2), [], new[] { "third" }];

        var materialized = EvaluationHelper.MaterializeChunkedRowsList(chunks);

        CollectionAssert.AreEqual(new object[] { "first", "second", "third" }, materialized);
    }

    [TestMethod]
    public void MaterializeChunkedRowsList_WithSingleUseChunks_ShouldReadCustomIndexers()
    {
        var chunk = new IndexerOnlyChunk();
        var enumerations = 0;

        var materialized = EvaluationHelper.MaterializeChunkedRowsList(Chunks());

        CollectionAssert.AreEqual(new[] { 10, 11, 12 }, materialized);
        CollectionAssert.AreEqual(new[] { 0, 1, 2 }, chunk.Reads);
        Assert.AreEqual(1, enumerations);

        IEnumerable<IReadOnlyList<int>> Chunks()
        {
            if (++enumerations != 1)
                throw new InvalidOperationException("This source can only be enumerated once.");

            yield return chunk;
        }
    }

    private sealed class IndexerOnlyChunk : IReadOnlyList<int>
    {
        public List<int> Reads { get; } = [];

        public int Count => 3;

        public int this[int index]
        {
            get
            {
                Reads.Add(index);
                return 10 + index;
            }
        }

        public IEnumerator<int> GetEnumerator() => throw new InvalidOperationException("Use the indexer.");

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
