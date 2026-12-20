using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Evaluator;
using Musoq.Evaluator.IR.CodeGeneration;
using MusoqApi = Musoq.Converter.Musoq;

namespace Musoq.Converter.Tests;

[TestClass]
public sealed class TypedHashJoinTests
{
    private const string Join = " from #A.entities() a inner join #B.entities() b on a.Id = b.Id";
    private const string Query = "select a.Id as Id, b.Label as Label" + Join;

    public sealed record Input(int Id, string? Label);

    public readonly record struct Pair(string? Label, int Id);

    public sealed class Output
    {
        public int Id { get; set; }
        public string? Label { get; set; }
    }

    private static Input[][] Left =>
        [
            [new(2, "a"), new(1, "b")],
            [new(3, "c")],
        ];
    private static Input[][] Right =>
        [
            [new(1, null), new(2, "first")],
            [new(2, "second")],
        ];

    [TestMethod]
    public void SerialInnerJoinConstructsTypedRowsAtTheMatch()
    {
        var inspection = MusoqApi
            .Query(Query)
            .Source<Input>("#A", "entities")
            .Source<Input>("#B", "entities")
            .WithCompilationOptions(new CompilationOptions(ParallelizationMode.None))
            .InspectTyped<Pair>();
        Assert.AreEqual(FinalResultSinkKind.TypedSerialEnumerable, inspection.SelectedResultSinkKind);
        Assert.IsFalse(inspection.BuffersFinalRows);
        var code = inspection.GeneratedCSharpCode;
        Assert.Contains("TryGetValue(", code);
        Assert.IsFalse(code.Contains("new ResultShape0(", StringComparison.Ordinal));
        Assert.IsFalse(code.Contains("__musoqShapeRow", StringComparison.Ordinal));
    }

    [TestMethod]
    public void SerialInnerJoinPreservesNullsAndOrderWithReorderedConstructorOrProperties()
    {
        Pair[] expected = [new("first", 2), new("second", 2), new(null, 1)];
        var pairs = MusoqApi.CompileAndRun<Input, Input, Pair>(Query, Left, Right, CancellationToken.None).ToArray();
        CollectionAssert.AreEqual(expected, pairs);
        var properties = MusoqApi.CompileAndRun<Input, Input, Output>(Query, Left, Right, CancellationToken.None);
        CollectionAssert.AreEqual(expected, properties.Select(x => new Pair(x.Label, x.Id)).ToArray());
    }

    public readonly record struct Identifier(int Id);

    [TestMethod]
    public void StreamedBuildGuardsReservationWithObservedDistinctKeys()
    {
        var inspection = MusoqApi
            .Query(Query)
            .Source<Input>("#A", "entities")
            .Source<Input>("#B", "entities")
            .WithCompilationOptions(new CompilationOptions(ParallelizationMode.None))
            .InspectTyped<Pair>();
        var code = inspection.GeneratedCSharpCode;
        Assert.Contains("HashInitialKeys", code);
        Assert.Contains("Hash.EnsureCapacity(", code);
        Assert.Contains("Hash.Count - ", code);
        Assert.DoesNotContain("TryGetNonEnumeratedCount(", code);
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(1)]
    [DataRow(63)]
    [DataRow(64)]
    [DataRow(65)]
    [DataRow(128)]
    [DataRow(4048)]
    [DataRow(4049)]
    [DataRow(4050)]
    [DataRow(4051)]
    [DataRow(17000)]
    public void StreamedBuildKeepsDuplicateOrderAcrossEmptyAndUnevenChunks(int size)
    {
        Input[] build = Enumerable.Range(0, size).Reverse().Select(i => new Input(i, "original")).ToArray();
        Input[][] probe =
        [
            [new(0, null), new(-1, null)],
        ];
        Input[][] chunks =
        [
            [],
            build,
            [],
            [new(0, "last"), new(0, null)],
        ];
        var actual = MusoqApi.CompileAndRun<Input, Input, Pair>(Query, probe, chunks, CancellationToken.None);
        var expected = new Pair[] { new("original", 0), new("last", 0), new(null, 0) };
        CollectionAssert.AreEqual(size == 0 ? expected[1..] : expected, actual.ToArray());
    }

    [TestMethod]
    public void DuplicateHeavyBuildRetainsEveryMatchAndIgnoresNullCompositeKeys()
    {
        const string sql =
            "select a.Id as Id from #A.entities() a inner join #B.entities() b on a.Id = b.Id and a.Key = b.Key";
        NullableKey[][] probe =
        [
            [new(8, null), new(4, 9)],
        ];
        NullableKey[][] chunks =
        [
            Enumerable.Repeat(new NullableKey(4, 9), 2048).ToArray(),
            [new(8, null), new(4, 9), new(4, 10)],
        ];
        var actual = MusoqApi.CompileAndRun<NullableKey, NullableKey, Identifier>(
            sql,
            probe,
            chunks,
            CancellationToken.None
        );
        CollectionAssert.AreEqual(Enumerable.Repeat(new Identifier(4), 2049).ToArray(), actual.ToArray());
    }

    public sealed record NullableKey(int Id, long? Key);

    public sealed record WideKey(int Id, long Key);

    [TestMethod]
    public void NullableKeysDoNotMatchNullsOrDiscardDuplicates()
    {
        const string sql = "select a.Id as Id from #A.entities() a inner join #B.entities() b on a.Key = b.Key";
        NullableKey[][] left =
        [
            [new(1, null), new(2, 7), new(3, 8)],
        ];
        NullableKey[][] right =
        [
            [new(4, null), new(5, 7), new(6, 7)],
        ];
        var matches = MusoqApi.CompileAndRun<NullableKey, NullableKey, Identifier>(
            sql,
            left,
            right,
            CancellationToken.None
        );
        CollectionAssert.AreEqual(new Identifier[] { new(2), new(2) }, matches.ToArray());
    }

    [TestMethod]
    public void CountedMatchesPreserveWideKeysAndLargeDuplicateBuckets()
    {
        const string sql = "select a.Id as Id from #A.entities() a inner join #B.entities() b on a.Key = b.Key";
        const long key = (1L << 32) + 7;
        WideKey[][] left =
        [
            [new(1, key), new(2, 7)],
        ];
        WideKey[][] right = [Enumerable.Range(0, 1025).Select(id => new WideKey(id, key)).ToArray()];
        var matches = MusoqApi.CompileAndRun<WideKey, WideKey, Identifier>(sql, left, right, CancellationToken.None);
        CollectionAssert.AreEqual(Enumerable.Repeat(new Identifier(1), 1025).ToArray(), matches.ToArray());
    }

    [TestMethod]
    public void ProbeOnlyProjectionUsesCountsAndRepeatsEveryDuplicateInOrder()
    {
        const string sql = "select a.Id as Id" + Join;
        var inspection = MusoqApi
            .Query(sql)
            .Source<Input>("#A", "entities")
            .Source<Input>("#B", "entities")
            .InspectTyped<Identifier>();
        Assert.Contains("Dictionary<int, int>", inspection.GeneratedCSharpCode);
        Assert.IsFalse(inspection.GeneratedCSharpCode.Contains("HashJoinBucket<", StringComparison.Ordinal));
        var actual = MusoqApi
            .CompileAndRun<Input, Input, Identifier>(sql, Left, Right, CancellationToken.None)
            .ToArray();
        CollectionAssert.AreEqual(new Identifier[] { new(2), new(2), new(1) }, actual);
        Assert.IsFalse(
            MusoqApi
                .CompileAndRun<Input, Input, Identifier>(sql, Left, [Array.Empty<Input>()], CancellationToken.None)
                .Any()
        );
    }

    [TestMethod]
    public void RepeatedMatchesObserveCancellationBetweenYields()
    {
        using var source = new CancellationTokenSource();
        var rows = MusoqApi.CompileAndRun<Input, Input, Identifier>(
            "select a.Id as Id" + Join,
            Left,
            Right,
            source.Token
        );
        using var enumerator = rows.GetEnumerator();
        Assert.IsTrue(enumerator.MoveNext());
        source.Cancel();
        Assert.Throws<OperationCanceledException>(() => enumerator.MoveNext());
    }

    [TestMethod]
    [DataRow("select b.Id as Id" + Join)]
    [DataRow("select a.Id as Id" + Join + " and a.Label <> b.Label")]
    [DataRow("select a.Id as Id from #A.entities() a left outer join #B.entities() b on a.Id = b.Id")]
    [DataRow("select a.Id as Id from #A.entities() a inner join #B.entities() b on a.Label = b.Label")]
    public void OtherJoinShapesKeepRowBuckets(string sql)
    {
        var code = MusoqApi
            .Query(sql)
            .Source<Input>("#A", "entities")
            .Source<Input>("#B", "entities")
            .InspectTyped<Identifier>()
            .GeneratedCSharpCode;
        Assert.Contains("HashJoinBucket<", code);
    }

    [TestMethod]
    public void EarlyDisposalEndsProbeEnumeration()
    {
        bool disposed = false;
        IEnumerable<IReadOnlyList<Input>> Probe()
        {
            try
            {
                yield return Left[0];
                throw new InvalidOperationException("Read past first match");
            }
            finally
            {
                disposed = true;
            }
        }
        var first = MusoqApi.CompileAndRun<Input, Input, Pair>(Query, Probe(), Right, CancellationToken.None).First();
        Assert.AreEqual(new Pair("first", 2), first);
        Assert.IsTrue(disposed);
    }
}
