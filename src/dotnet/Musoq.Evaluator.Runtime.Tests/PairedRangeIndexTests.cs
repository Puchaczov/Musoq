using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Evaluator.Helpers;
using Musoq.Evaluator.IR.Expressions;
using Musoq.Runtime;
using Musoq.Runtime.Helpers;

namespace Musoq.Evaluator.Tests;

[TestClass]
public sealed class PairedRangeIndexTests
{
    private sealed record Observation(int Id, int? Start, int? End);

    [TestMethod]
    [DataRow(false, false)]
    [DataRow(true, false)]
    [DataRow(false, true)]
    [DataRow(true, true)]
    public void PartitionSweep_ShouldHandleBackwardsAndInterleavedProbes(bool shuffled, bool validate)
    {
        var rows = Enumerable.Range(0, 104).Select(i => new Observation(i, i / 4, i / 4 + 5)).ToArray();
        var input = shuffled ? rows.Reverse() : rows;
        var index = EvaluationHelper.CreatePairedRangeIndex<Observation, int, int?>(
            input,
            r => r.Id % 2,
            r => r.End,
            BinaryOpKind.LessThan,
            r => r.Start,
            BinaryOpKind.GreaterThan,
            CancellationToken.None,
            validate
        );
        if (validate)
        {
            Assert.IsFalse(index.Find(0, 3, 3).MoveNext());
            Assert.IsTrue(index.Find(0, 99, 1).MoveNext());
        }
        int[] probes = [8, 90, 0, 9, 10, 11, 101, 2, 3, 4];
        var expected =
            from point in probes
            from row in rows
            where point % 2 == row.Id % 2 && row.End > point && row.Start < point + 1
            select (point, row.Id);
        CollectionAssert.AreEquivalent(expected.ToArray(), PartitionMatches(index, probes).ToArray());
    }

    private static IEnumerable<(int, int)> PartitionMatches(
        PartitionedRangeIndex<Observation, int, int?> index,
        int[] points
    )
    {
        foreach (var point in points)
        foreach (var row in index.Find(point % 2, point, point + 1))
            yield return (point, row.Id);
    }

    [TestMethod]
    [DataRow(false, false)]
    [DataRow(false, true)]
    [DataRow(true, false)]
    [DataRow(true, true)]
    public void MixedAndReversedEndpoints_ShouldMatchEveryPair(bool includeUpper, bool includeLower)
    {
        var rows = Enumerable
            .Range(0, 103)
            .Select(i => new Observation(i, i % 11 == 0 ? null : i % 9, i % 13 == 0 ? null : i * 7 % 11))
            .ToArray();
        var index = EvaluationHelper.CreatePairedRangeIndex<Observation, int?>(
            rows,
            r => r.End,
            includeUpper ? BinaryOpKind.LessOrEqual : BinaryOpKind.LessThan,
            r => r.Start,
            includeLower ? BinaryOpKind.GreaterOrEqual : BinaryOpKind.GreaterThan,
            CancellationToken.None
        );
        var expected =
            from a in rows
            from b in rows
            where
                (includeUpper ? a.Start <= b.End : a.Start < b.End)
                && (includeLower ? a.End >= b.Start : a.End > b.Start)
            orderby a.Id, b.End, b.Id
            select (a.Id, b.Id);
        CollectionAssert.AreEqual(expected.ToArray(), Pairs(index, rows).ToArray());
    }

    private static PairedRangeIndex<Observation, int?> Explicit(IEnumerable<Observation> rows) =>
        EvaluationHelper.CreatePairedRangeIndex<Observation, int?>(
            rows,
            r => r.End,
            BinaryOpKind.LessThan,
            r => r.Start,
            BinaryOpKind.GreaterThan,
            CancellationToken.None,
            true
        );

    [TestMethod]
    public void EmptyBuildAndProbe_ShouldPruneEveryCandidateUnlessValidationRequiresReplay()
    {
        var empty = Enumerable.Range(0, 2000).Select(i => new Observation(i, 5, 5)).ToArray();
        var index = Explicit(empty);
        for (int i = 0; i < empty.Length; i++)
            Assert.IsFalse(index.Find(0, 10).MoveNext());
        Assert.IsTrue(index.Find(6, 5).MoveNext());
        Assert.IsFalse(Explicit([new(0, 0, 10)]).Find(5, 5).MoveNext());
        Assert.IsTrue(Explicit([new(0, 9, 7)]).Find(5, 5).MoveNext());
        Assert.IsFalse(index.Find(null, 2).MoveNext());
    }

    [TestMethod]
    public void EmptyBuildRows_ShouldPreserveOriginalPositions()
    {
        var index = Explicit([new(0, 5, 5), new(1, 0, 10), new(2, 7, 7), new(3, 0, 10)]);
        List<int> positions = [];
        foreach (var ordinal in index.Find(2, 4).Positions)
            positions.Add(ordinal);
        CollectionAssert.AreEqual(new[] { 1, 3 }, positions);
        positions.Clear();
        foreach (var ordinal in index.Find(4, 2).Positions)
            positions.Add(ordinal);
        CollectionAssert.AreEqual(new[] { 0, 1, 2, 3 }, positions);
    }

    [TestMethod]
    public void ConcurrentUnorderedProbes_ShouldRecheckCachedBound()
    {
        var rows = Enumerable
            .Range(0, 517)
            .Select(i => new Observation(i, i / 3, i / 3 + 1 + i % 9))
            .Reverse()
            .ToArray();
        var index = Explicit(rows);
        System.Threading.Tasks.Parallel.For(
            0,
            2048,
            i =>
            {
                var point = i * 127 % 197 - 10;
                var expected = rows.Where(r => r.Start <= point && point < r.End).Select(r => r.Id).ToArray();
                List<int> actual = [];
                foreach (var row in index.Find(point, point + 1))
                    actual.Add(row.Id);
                CollectionAssert.AreEquivalent(expected, actual);
            }
        );
    }

    [TestMethod]
    public void ConcurrentChunkBuilds_ShouldKeepIndependentPositions()
    {
        var chunks = Enumerable.Range(0, 10000).Select(i => new Observation(i, i, i + 2)).Chunk(4096).ToArray();
        System.Threading.Tasks.Parallel.For(
            0,
            128,
            i =>
            {
                var index = EvaluationHelper.CreatePairedRangeIndex<Observation, int?>(
                    chunks,
                    r => r.End,
                    BinaryOpKind.LessThan,
                    r => r.Start,
                    BinaryOpKind.GreaterThan,
                    CancellationToken.None,
                    true
                );
                var point = 4096 + i;
                List<int> positions = [];
                foreach (var pos in index.Find(point, point + 1).Positions)
                    positions.Add(pos);
                CollectionAssert.AreEqual(new[] { point - 1, point }, positions);
            }
        );
    }

    [TestMethod]
    public void CancellationBetweenChunks_ShouldDisposeEnumeratorBeforeReadingAnotherKey()
    {
        using var source = new CancellationTokenSource();
        var disposed = false;
        IEnumerable<IReadOnlyList<Observation>> Rows()
        {
            try
            {
                yield return [new(0, 1, 2)];
                source.Cancel();
                yield return [new(1, 2, 3)];
            }
            finally
            {
                disposed = true;
            }
        }
        var reads = 0;
        Assert.ThrowsExactly<System.OperationCanceledException>(() =>
            EvaluationHelper.CreatePairedRangeIndex<Observation, int?>(
                Rows(),
                r =>
                {
                    reads++;
                    return r.End;
                },
                BinaryOpKind.LessThan,
                r => r.Start,
                BinaryOpKind.GreaterThan,
                source.Token,
                true
            )
        );
        Assert.IsTrue(disposed);
        Assert.AreEqual(1, reads);
    }

    private static IEnumerable<(int, int)> Pairs(PairedRangeIndex<Observation, int?> index, Observation[] rows)
    {
        foreach (var a in rows)
        foreach (var b in index.Find(a.Start, a.End))
            yield return (a.Id, b.Id);
    }
}
