using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Evaluator.Helpers;
using Musoq.Evaluator.IR.Expressions;

namespace Musoq.Evaluator.Tests;

[TestClass]
public sealed class PairedRangeIndexTests
{
    private sealed record Observation(int Id, int? Start, int? End);

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void PartitionSweep_ShouldHandleBackwardsAndInterleavedProbes(bool shuffled)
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
            CancellationToken.None
        );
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

    private static IEnumerable<(int, int)> Pairs(PairedRangeIndex<Observation, int?> index, Observation[] rows)
    {
        foreach (var a in rows)
        foreach (var b in index.Find(a.Start, a.End))
            yield return (a.Id, b.Id);
    }
}
