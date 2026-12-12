using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter;
using Musoq.Evaluator.Tests.Schema.Basic;

namespace Musoq.Evaluator.Tests;

[global::Musoq.Tests.Common.CultureTestClass]
public sealed class IntervalCompositionTests : BasicEntityTestBase
{
    private const string Source =
        "values { (Id:1,Lo:0,Hi:3),(Id:2,Lo:2,Hi:4),(Id:3,Lo:4,Hi:6),(Id:4,Lo:7,Hi:7),(Id:5,Lo:null,Hi:6) }";
    private const string Predicate = "(a.Lo,a.Hi) overlaps (2,4)";
    private const string Joined =
        "select a.Id as L,b.Id as R from #A.Entities() a inner join #B.Entities() b on (a.Id,a.Id+2) overlaps (b.Id,b.Id+2)";

    private static Dictionary<string, IEnumerable<BasicEntity>> Sources() =>
        new()
        {
            ["#A"] = [new() { Id = 1 }, new() { Id = 2 }, new() { Id = 5 }],
            ["#B"] = [new() { Id = 1 }, new() { Id = 3 }],
        };

    [TestMethod]
    public void LetCteAndPagination_ShouldReuseBoundValues()
    {
        Check(
            $"let lo:int=2; with Hits as (select a.Id as Id, OverlapDuration(a.Lo,a.Hi,$lo,4) as D from {Source} a where (a.Lo,a.Hi) overlaps ($lo,4)) select h.Id,h.D from Hits h order by h.D desc skip 1 take 1",
            [1, 1L]
        );
    }

    [TestMethod]
    public void AggregationHaving_ShouldCountOnlyNonemptyPairs()
    {
        Check($"select t.L,Count(t.R) from ({Joined}) t group by t.L having Count(t.R)>1", [2, 2L]);
    }

    [TestMethod]
    public void Qualify_ShouldRankByDuration()
    {
        Check(
            "select a.Id,b.Id from #A.Entities() a inner join #B.Entities() b on (a.Id,a.Id+2) overlaps (b.Id,b.Id+2) qualify RowNumber() over (partition by a.Id order by OverlapDuration(a.Id,a.Id+2,b.Id,b.Id+2) desc,b.Id) = 1 order by a.Id",
            [1, 1],
            [2, 1]
        );
    }

    [TestMethod]
    public void SetOperations_ShouldPreserveUnknownAndNegation()
    {
        Check(
            $"select a.Id as Id from {Source} a where {Predicate} union all select a.Id from {Source} a where not ({Predicate}) order by Id",
            [1],
            [2],
            [3],
            [4]
        );
    }

    [TestMethod]
    public void ApplyOrdinality_ShouldNumberFilteredValues()
    {
        Check(
            "select a.Id,x.Ordinal from #A.Entities() a cross apply a.Array x with ordinality where (a.Id,a.Id+1) overlaps (x.Value,x.Value+1) order by a.Id",
            [1, 1],
            [2, 2]
        );
    }

    [TestMethod]
    public void AsOfJoin_ShouldFilterSelectedRow()
    {
        Check(
            "select a.Id,b.Id from #A.Entities() a asof join #B.Entities() b on a.Id >= b.Id where (a.Id,a.Id+2) overlaps (b.Id,b.Id+2) order by a.Id",
            [1, 1],
            [2, 1]
        );
    }

    [TestMethod]
    public void CorrelatedExists_ShouldPreserveHalfOpenBounds()
    {
        Check(
            "select a.Id from #A.Entities() a where exists (select b.Id from #B.Entities() b where (a.Id,a.Id+2) overlaps (b.Id,b.Id+2)) order by a.Id",
            [1],
            [2]
        );
    }

    [TestMethod]
    public void MissingRow_ShouldYieldUnknownProjection()
    {
        Check(
            "select a.Id,b is missing,(a.Id,a.Id+2) overlaps (b.Id,b.Id+2) as Matches from #A.Entities() a left outer join #B.Entities() b on (a.Id,a.Id+2) overlaps (b.Id,b.Id+2) where b is missing",
            [5, true, null]
        );
    }

    [TestMethod]
    public void Case_ShouldGuardInvalidData()
    {
        Check(
            $"select a.Id,case when a.Lo<=a.Hi then OverlapDuration(a.Lo,a.Hi,1,3) else 0L end as D from values {{ (Id:1,Lo:4,Hi:0),(Id:2,Lo:1,Hi:3) }} a order by a.Id",
            [1, 0L],
            [2, 2L]
        );
    }

    [TestMethod]
    public void NullProjection_ShouldRemainUnknownUnderNot()
    {
        Check(
            $"select a.Id,not ({Predicate}) as N from {Source} a order by a.Id",
            [1, false],
            [2, false],
            [3, true],
            [4, true],
            [5, null]
        );
    }

    [TestMethod]
    public void ArtifactRoundTrip_ShouldKeepPredicateAndProjection()
    {
        const string sql =
            "select OverlapDuration(a.Id,a.Id+3,2,5) as D from values {(Id:1),(Id:7)} a where (a.Id,a.Id+3) overlaps (2,5)";
        var provider = new SpecStressAliasedCoupledSchemaProvider();
        var build = InstanceCreator.CompileArtifactWithDiagnostics(
            sql,
            Guid.NewGuid().ToString(),
            provider,
            LoggerResolver
        );
        Assert.IsTrue(build.Succeeded, string.Join(" ", build.Errors));
        var loaded = InstanceCreator.CreateExecutableFromArtifactWithDiagnostics(
            sql,
            build.Artifact!,
            provider,
            LoggerResolver
        );
        using var compiled = loaded.CompiledQuery;
        Assert.IsTrue(loaded.Succeeded, string.Join(" ", loaded.Errors));
        using var result = compiled!.Run();
        TableMaterializationTestHelper.AssertRowsInOrder(result, new object?[] { 2L });
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void ExecutionOptions_ShouldPreserveAllMatches(bool optimized)
    {
        var options = new CompilationOptions(
            parallelizationMode: optimized ? ParallelizationMode.Full : ParallelizationMode.None,
            useSortMergeJoin: optimized,
            useConstantFolding: optimized,
            useCommonSubexpressionElimination: optimized
        );
        var sql =
            $"select a.Id,b.Id from {Source} a inner join {Source} b on (a.Lo,a.Hi) overlaps (b.Lo,b.Hi) order by a.Id,b.Id";
        using var compiled = InstanceCreator.CompileForExecution(
            sql,
            Guid.NewGuid().ToString(),
            new SpecStressAliasedCoupledSchemaProvider(),
            LoggerResolver,
            options
        );
        Assert.Throws<OperationCanceledException>(() =>
        {
            using var cancelled = compiled.Run(new CancellationToken(true));
            _ = cancelled.Count;
        });
        for (var i = 0; i < 2; i++)
        {
            using var table = compiled.Run();
            TableMaterializationTestHelper.AssertRowsInOrder(table, [1, 1], [1, 2], [2, 1], [2, 2], [3, 3]);
        }
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void UnsortedNullableIntervals_ShouldAgreeWithAllPairs(bool partition)
    {
        var random = new Random(703);
        BasicEntity Next()
        {
            var lo = random.Next(-30, 60);
            return new BasicEntity
            {
                Id = lo,
                NullableValue = random.Next(8) == 0 ? null : lo + random.Next(10),
                City = random.Next(4).ToString(System.Globalization.CultureInfo.InvariantCulture),
            };
        }
        var a = Enumerable.Range(0, 147).Select(_ => Next()).ToArray();
        var b = Enumerable.Range(0, 213).Select(_ => Next()).ToArray();
        var rows = (
            from x in a
            from y in b
            where
                (!partition || x.City == y.City)
                && x.NullableValue is int hi
                && y.NullableValue is int end
                && Math.Max(x.Id, y.Id) < Math.Min(hi, end)
            select new object?[]
            {
                x.Id,
                y.Id,
                (long)Math.Min(x.NullableValue!.Value, y.NullableValue!.Value) - Math.Max(x.Id, y.Id),
            }
        ).ToArray();
        var guard = partition ? "a.City=b.City and " : "";
        using var compiled = CreateAndRunVirtualMachine(
            $"select a.Id,b.Id,OverlapDuration(a.Id,a.NullableValue,b.Id,b.NullableValue) from #A.Entities() a inner join #B.Entities() b on {guard}(a.Id,a.NullableValue) overlaps (b.Id,b.NullableValue)",
            new Dictionary<string, IEnumerable<BasicEntity>> { ["#A"] = a, ["#B"] = b }
        );
        using var result = compiled.Run();
        TableMaterializationTestHelper.AssertRowsUnordered(result, rows);
    }

    [TestMethod]
    public void InvalidConstants_ShouldBeDiagnosedEvenWithFoldingDisabled()
    {
        var build = InstanceCreator.CompileWithDiagnostics(
            "select (2+3,4) overlaps (3,6) from values {(Id:1)} a",
            Guid.NewGuid().ToString(),
            new SpecStressAliasedCoupledSchemaProvider(),
            LoggerResolver,
            new CompilationOptions(useConstantFolding: false)
        );
        using var compiled = build.CompiledQuery;
        Assert.IsTrue(build.Errors.Any(d => d.CodeString == "MQ3123"), string.Join(" ", build.Diagnostics));
    }

    [TestMethod]
    public void FalseGuard_ShouldSuppressReversedIntervals()
    {
        Check(
            "select a.Id from #A.Entities() a inner join #B.Entities() b on a.Id > 100 and (a.Id,a.Id-1) overlaps (b.Id,b.Id+2)"
        );
    }

    [TestMethod]
    public void SpecificationExample_ShouldExcludeTouchingWindow()
    {
        Check(
            """
            select a.Id as EventId, b.Id as WindowId,
                   OverlapStart(a.Lo, a.Hi, b.Lo, b.Hi) as SharedStart,
                   OverlapEnd(a.Lo, a.Hi, b.Lo, b.Hi) as SharedEnd,
                   OverlapDuration(a.Lo, a.Hi, b.Lo, b.Hi) as SharedDuration
            from values { (Id:1, Lo:2, Hi:6), (Id:2, Lo:7, Hi:9) } a
            inner join values { (Id:3, Lo:4, Hi:7) } b
                on (a.Lo, a.Hi) overlaps (b.Lo, b.Hi)
            """,
            new object?[] { 1, 3, 4, 6, 2L }
        );
    }

    [TestMethod]
    public void FullJoin_ShouldRetainPartitionCheckWhileTrackingUnmatchedRows()
    {
        Check(
            "select a.Id,b.Id from #A.Entities() a full outer join #B.Entities() b on a.Id=b.Id and (a.Id,a.Id+3) overlaps (b.Id,b.Id+3) order by a.Id,b.Id",
            [null, 3],
            [1, 1],
            [2, null],
            [5, null]
        );
    }

    private void Check(string sql, params object?[][] rows)
    {
        using var compiled = CreateAndRunVirtualMachine(sql, Sources());
        using var table = compiled.Run(TestContext.CancellationToken);
        TableMaterializationTestHelper.AssertRowsInOrder(table, rows);
    }
}
