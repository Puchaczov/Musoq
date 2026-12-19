using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Evaluator.Tests.Schema.Basic;

namespace Musoq.Evaluator.Tests;

[global::Musoq.Tests.Common.CultureTestClass]
public class PairedInequalityJoinTests : BasicEntityTestBase
{
    private const string Overlap = "a.Lo < b.Hi and b.Lo < a.Hi";

    [TestMethod]
    [DataRow("inner join")]
    [DataRow("left outer join")]
    [DataRow("right outer join")]
    [DataRow("full outer join")]
    [DataRow("semi join")]
    [DataRow("anti join")]
    public void PairedComparisons_ExhaustiveSmallDomain_ShouldPreserveRowMultiplicity(string join)
    {
        var rows = SmallDomain();
        var projection = join is "semi join" or "anti join" ? "a.Id" : "a.Id, b.Id";
        var source = Inline(rows);
        var sql = $"select {projection} from {source} a {join} {source} b on {Overlap}";

        Check(sql, ReferenceRows(rows, join).ToArray());
    }

    [TestMethod]
    [DataRow("a.K = b.K and a.Lo < b.Hi and b.Lo < a.Hi and a.Id <> b.Id")]
    [DataRow("b.Hi > a.Lo and (a.Id <> b.Id and a.Hi > b.Lo) and b.K = a.K")]
    [DataRow("a.K = b.K and a.Lo + 0 < b.Hi and b.Lo < a.Hi + 0.0d and a.Id <> b.Id")]
    public void PartitionAndResidual_ShouldRejectOtherKeysAndSelfPairs(string condition)
    {
        const string source = "values { (Id:1, K:1, Lo:0, Hi:4), (Id:2, K:1, Lo:1, Hi:2), (Id:3, K:2, Lo:1, Hi:3) }";
        Check($"select a.Id, b.Id from {source} a inner join {source} b on {condition}", [1, 2], [2, 1]);
    }

    [TestMethod]
    [DataRow("inner join", false)]
    [DataRow("left outer join", true)]
    public void EmptyRightInput_ShouldRespectLeftPreservation(string join, bool preserve)
    {
        var sql =
            $"select a.Id, b.Id from #A.Entities() a {join} #B.Entities() b on a.Id < b.Id + 1 and b.Id < a.Id + 1";
        Check(
            sql,
            preserve
                ?
                [
                    [1, null],
                ]
                : []
        );
    }

    [TestMethod]
    [DataRow("left outer join")]
    [DataRow("right outer join")]
    [DataRow("full outer join")]
    [DataRow("semi join")]
    [DataRow("anti join")]
    public void IndexedRanges_WithResidualAndDuplicateRows_ShouldPreserveOnlyUnmatchedSides(string join)
    {
        var sources = new Dictionary<string, IEnumerable<BasicEntity>>
        {
            ["#A"] = [new BasicEntity { Id = 1 }, new BasicEntity { Id = 5 }],
            ["#B"] = [new BasicEntity { Id = 5 }, new BasicEntity { Id = 2 }, new BasicEntity { Id = 2 }],
        };
        var projection = join is "semi join" or "anti join" ? "a.Id" : "a.Id,b.Id";
        var sql =
            $"select {projection} from #A.Entities() a {join} #B.Entities() b on a.Id < b.Id + 1 and b.Id <= a.Id + 1 and a.Id <> b.Id";
        using var compiled = CreateAndRunVirtualMachine(sql, sources);
        using var result = compiled.RunTable(TestContext.CancellationToken);
        TableMaterializationTestHelper.AssertRowsUnordered(result, ExpectedPreservedRows(join));
    }

    private static object?[][] ExpectedPreservedRows(string join) =>
        join switch
        {
            "left outer join" =>
            [
                [1, 2],
                [1, 2],
                [5, null],
            ],
            "right outer join" =>
            [
                [1, 2],
                [1, 2],
                [null, 5],
            ],
            "full outer join" =>
            [
                [1, 2],
                [1, 2],
                [5, null],
                [null, 5],
            ],
            "semi join" =>
            [
                [1],
            ],
            "anti join" =>
            [
                [5],
            ],
            _ => throw new System.ArgumentOutOfRangeException(nameof(join)),
        };

    [TestMethod]
    public void PairedComparisons_ShouldSkipGuardedThrowingResidual()
    {
        Check(
            "select a.Id from #A.Entities() a inner join values { (Lo:2, Hi:3) } b on a.Id < b.Hi and b.Lo < a.Id and a.ThrowException() = 'x'"
        );
    }

    [TestMethod]
    public void PairedComparisons_ShouldEvaluateVolatileResidualForEachDuplicate()
    {
        Check(
            "select a.Id from #A.Entities() a inner join values { (Lo:0, Hi:2), (Lo:0, Hi:2) } b on a.Id < b.Hi and b.Lo < a.Id and a.NextValue() = 1",
            new object?[] { 1 }
        );
    }

    [TestMethod]
    [DataRow("inner join")]
    [DataRow("left outer join")]
    [DataRow("right outer join")]
    [DataRow("full outer join")]
    [DataRow("semi join")]
    [DataRow("anti join")]
    public void IntervalIndex_ShouldHonorEmptyAndTouchingIntervals(string join)
    {
        var source = new Dictionary<string, IEnumerable<BasicEntity>>
        {
            ["#A"] = [new() { Id = 0 }, new() { Id = 3 }],
            ["#B"] = [new() { Id = 0 }, new() { Id = 1 }, new() { Id = 1 }],
        };
        var projection = join is "semi join" or "anti join" ? "a.Id" : "a.Id,b.Id";
        using var compiled = CreateAndRunVirtualMachine(
            $"select {projection} from #A.Entities() a {join} #B.Entities() b on (a.Id,a.Id+2) overlaps (b.Id,b.Id*2)",
            source
        );
        using var result = compiled.RunTable();
        object?[][] expected = join switch
        {
            "semi join" =>
            [
                [0],
            ],
            "anti join" =>
            [
                [3],
            ],
            "left outer join" =>
            [
                [0, 1],
                [0, 1],
                [3, null],
            ],
            "right outer join" =>
            [
                [0, 1],
                [0, 1],
                [null, 0],
            ],
            "full outer join" =>
            [
                [0, 1],
                [0, 1],
                [3, null],
                [null, 0],
            ],
            _ =>
            [
                [0, 1],
                [0, 1],
            ],
        };
        TableMaterializationTestHelper.AssertRowsUnordered(result, expected);
    }

    [TestMethod]
    [DataRow("(a.Id,a.Id+1) overlaps (b.Id,b.Id-1)")]
    [DataRow("(a.Id,a.Id-1) overlaps (b.Id,b.Id+1)")]
    [DataRow("a.City=b.City and (a.Id,a.Id+1) overlaps (b.Id,b.Id-1)")]
    public void IntervalIndex_ShouldPreserveReversalErrorsOutsideCandidateBounds(string condition)
    {
        var source = new Dictionary<string, IEnumerable<BasicEntity>>
        {
            ["#A"] = [new() { Id = 0 }],
            ["#B"] = [new() { Id = 20 }],
        };
        using var compiled = CreateAndRunVirtualMachine(
            $"select a.Id from #A.Entities() a inner join #B.Entities() b on {condition}",
            source
        );
        var error = Assert.Throws<System.Exception>(() =>
        {
            using var result = compiled.RunTable();
            _ = result.Count;
        });
        Assert.IsInstanceOfType<Musoq.Runtime.Exceptions.ReversedIntervalException>(error.GetBaseException());
    }

    [TestMethod]
    [DataRow("a.Id between b.Id and b.Id+1")]
    [DataRow("b.Id between a.Id-1 and a.Id")]
    [DataRow("a.City=b.City and a.Id between b.Id and b.Id+1")]
    public void InclusivePoint_ShouldMatchBothEdges(string condition)
    {
        var source = new Dictionary<string, IEnumerable<BasicEntity>>
        {
            ["#A"] = [new() { Id = 1 }, new() { Id = 2 }, new() { Id = 3 }],
            ["#B"] = [new() { Id = 1 }, new() { Id = 2 }],
        };
        using var compiled = CreateAndRunVirtualMachine(
            $"select a.Id,b.Id from #A.Entities() a inner join #B.Entities() b on {condition}",
            source
        );
        using var result = compiled.RunTable();
        TableMaterializationTestHelper.AssertRowsUnordered(result, [1, 1], [2, 1], [2, 2], [3, 2]);
    }

    [TestMethod]
    public void Between_WithMissingOrReversedBounds_ShouldPreserveUnknownAndNegation()
    {
        const string query =
            "select a.Id,b.Id from values { (Id:1),(Id:2) } a inner join values { (Id:0,Lo:1,Hi:1),(Id:1,Lo:null,Hi:2),(Id:2,Lo:2,Hi:1) } b on ";
        Check(query + "a.Id between b.Lo and b.Hi", [1, 0]);
        Check(query + "a.Id not between b.Lo and b.Hi", [1, 2], [2, 0], [2, 2]);
    }

    [TestMethod]
    [DataRow("a.Id >= b.Id-1 and a.Id <= b.Id+1")]
    [DataRow("a.Id-1 <= b.Id and a.Id+2 >= b.Id+1")]
    public void BoundedDistanceAndContainment_ShouldPreserveDuplicateBoundaries(string condition)
    {
        var source = new Dictionary<string, IEnumerable<BasicEntity>>
        {
            ["#A"] = [new() { Id = 0 }, new() { Id = 2 }, new() { Id = 4 }],
            ["#B"] = [new() { Id = 1 }, new() { Id = 1 }, new() { Id = 2 }],
        };
        using var compiled = CreateAndRunVirtualMachine(
            $"select a.Id,b.Id from #A.Entities() a inner join #B.Entities() b on {condition}",
            source
        );
        using var result = compiled.RunTable();
        TableMaterializationTestHelper.AssertRowsUnordered(result, [0, 1], [0, 1], [2, 1], [2, 1], [2, 2]);
    }

    private void Check(string sql, params object?[][] expected)
    {
        using var compiled = CreateAndRunVirtualMachine(
            sql,
            new Dictionary<string, IEnumerable<BasicEntity>> { ["#A"] = [new BasicEntity { Id = 1 }], ["#B"] = [] }
        );
        using var result = compiled.RunTable(TestContext.CancellationToken);
        TableMaterializationTestHelper.AssertRowsUnordered(result, expected);
    }

    private readonly record struct Bounds(int Id, int? Lo, int? Hi);

    private static Bounds[] SmallDomain()
    {
        int?[] endpoints = [0, 1, 2, null];
        var rows = endpoints
            .SelectMany(lo => endpoints.Select(hi => (lo, hi)))
            .Select((pair, index) => new Bounds(index, pair.lo, pair.hi))
            .ToList();
        rows.Add(new Bounds(16, 0, 2));
        rows.Add(rows[^1]);
        return rows.ToArray();
    }

    private static string Inline(Bounds[] rows)
    {
        static string Literal(int? n) => n?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "null";
        var values = rows.Select(r => $"(Id:{r.Id}, Lo:{Literal(r.Lo)}, Hi:{Literal(r.Hi)})");
        return "values { " + string.Join(", ", values) + " }";
    }

    private static IEnumerable<object?[]> ReferenceRows(Bounds[] rows, string join)
    {
        var matchedRight = new bool[rows.Length];
        foreach (var left in rows)
        {
            var matched = false;
            for (var i = 0; i < rows.Length; i++)
            {
                var right = rows[i];
                if (!(left.Lo < right.Hi && right.Lo < left.Hi))
                    continue;
                matched = matchedRight[i] = true;
                if (join is not ("semi join" or "anti join"))
                    yield return [left.Id, right.Id];
            }
            if (!matched && join is "left outer join" or "full outer join")
                yield return [left.Id, null];
            if ((matched && join == "semi join") || (!matched && join == "anti join"))
                yield return [left.Id];
        }

        if (join is "right outer join" or "full outer join")
            for (var i = 0; i < rows.Length; i++)
                if (!matchedRight[i])
                    yield return [null, rows[i].Id];
    }
}
