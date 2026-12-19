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
    public void IntervalSurvivesFiveCtesAndTwoConsumers()
    {
        Check(
            $"""
            with A as (select v.Id as Id, Interval(v.Lo,v.Hi) as Period from {Source} v),
            B as (select * from A),
            C as (select b.Id, b.Period from B b),
            D as (select c.* from C c),
            E as (select * from D)
            select x.Id,y.Id,Duration(x.Period) as Width
            from E x inner join E y on x.Period overlaps y.Period
            order by x.Id,y.Id
            """,
            [1, 1, 3L],
            [1, 2, 3L],
            [2, 1, 2L],
            [2, 2, 2L],
            [3, 3, 2L]
        );
    }

    [TestMethod]
    public void NullableIntervalsSurviveDerivedTableAndOuterJoin()
    {
        Check(
            $"""
            select a.Id,Duration(b.Period) as Width
            from {Source} a
            left outer join (select x.Id,Interval(x.Lo,x.Hi) as Period from {Source} x) b
                on a.Id=b.Id and b.Id<>2
            order by a.Id
            """,
            [1, 3L],
            [2, null],
            [3, 2L],
            [4, 0L],
            [5, null]
        );
    }

    [TestMethod]
    public void IntervalWindowAndCorrelatedQueryPreservePartitions()
    {
        Check(
            """
            with Items as (select v.Id, Interval(v.Lo,v.Hi) as Period from values {
               (Id:1,Lo:1,Hi:3),(Id:2,Lo:1,Hi:3),(Id:3,Lo:3,Hi:4)
            } v)
            select a.Id, RowNumber() over (partition by a.Period order by a.Id) as Seq,
                Duration((select b.Period from Items b where b.Id=a.Id)) as Length
            from Items a order by a.Id
            """,
            [1, 1L, 2L],
            [2, 2L, 2L],
            [3, 1L, 1L]
        );
    }

    [TestMethod]
    public void IntervalOrderDiagnosticSuggestsBoundaries()
    {
        var result = InstanceCreator.CompileWithDiagnostics(
            "select x.Id from values { (Id:1) } x order by Interval(x.Id,4)",
            Guid.NewGuid().ToString(),
            new SpecStressAliasedCoupledSchemaProvider(),
            LoggerResolver,
            TestCompilationOptions
        );
        using var compiled = result.CompiledQuery;
        Assert.IsFalse(result.Succeeded);
        Assert.IsTrue(
            result.Errors.Any(e =>
                e.CodeString == "MQ3007" && e.Message.Contains("IntervalStart", StringComparison.Ordinal)
            )
        );
    }

    [TestMethod]
    public void CompiledArtifactPreservesCteInterval()
    {
        const string sql =
            "with periods as (select Interval(v.Id,5) as Period from values { (Id:2) } v) select p.Period from periods p";
        var source = new SpecStressAliasedCoupledSchemaProvider();
        var build = InstanceCreator.CompileArtifactWithDiagnostics(
            sql,
            Guid.NewGuid().ToString(),
            source,
            LoggerResolver
        );
        Assert.IsTrue(build.Succeeded, string.Join(" ", build.Errors));
        var loaded = InstanceCreator.CreateExecutableFromArtifactWithDiagnostics(
            sql,
            build.Artifact!,
            source,
            LoggerResolver
        );
        using var query = loaded.CompiledQuery;
        Assert.IsTrue(loaded.Succeeded, string.Join(" ", loaded.Errors));
        using var table = query!.RunTable();
        TableMaterializationTestHelper.AssertRowsInOrder(
            table,
            new object?[] { new Musoq.Plugins.Interval<int>(2, 5) }
        );
    }

    [TestMethod]
    public void DifferenceExpandsToTypedSegments()
    {
        Check(
            """
            with Parts as (select Difference(Interval(x.Id,8),Interval(3,5)) as Pieces from values { (Id:1) } x)
            select s.Start as Lo,s.End as Hi from Parts p cross apply p.Pieces s order by s.Start
            """,
            [1, 3],
            [5, 8]
        );
    }

    [TestMethod]
    public void AggregateUnionMergesTouchingSegmentsAndPeakCountsDuplicates()
    {
        Check(
            """
            with Items as (select v.Id, Interval(v.Lo,v.Hi) as Period from values {
                (Id:1,Lo:3,Hi:6),(Id:1,Lo:1,Hi:3),(Id:1,Lo:1,Hi:3),
                (Id:2,Lo:1,Hi:1),(Id:3,Lo:null,Hi:2),(Id:1,Lo:9,Hi:10)
            } v)
            select a.Id,CoveredDuration(a.Period) as Busy,PeakConcurrency(a.Period) as Peak,
                Duration(IntervalUnion(a.Period)) as Total,IntervalCount(IntervalUnion(a.Period)) as Segments
            from Items a group by a.Id order by a.Id
            """,
            [1, 6L, 2L, 6L, 2],
            [2, 0L, 0L, 0L, 0],
            [3, null, null, null, null]
        );
    }

    [TestMethod]
    public void AggregateFilterPrecedesIntervalConstruction()
    {
        Check(
            """
            select CoveredDuration(Interval(v.Lo,v.Hi)) filter (where v.Lo<v.Hi) as Busy,
                   PeakConcurrency(Interval(v.Lo,v.Hi)) filter (where v.Lo<v.Hi) as Peak
            from values { (Lo:1,Hi:4),(Lo:3,Hi:6),(Lo:6,Hi:5) } v
            """,
            new object?[] { 5L, 2L }
        );
    }

    [TestMethod]
    public void AggregateCoverageUsesTemporalUnits()
    {
        Check(
            """
            select CoveredDuration(Interval(ToDateTime('2025-01-01'),ToDateTime('2025-01-02'))) as Busy
            from values { (Id:1),(Id:2) } v
            """,
            new object?[] { TimeSpan.FromDays(1) }
        );
    }

    [TestMethod]
    public void ReusedCoverageAndGapSegmentsHaveIndependentReaders()
    {
        Check(
            """
            with Items as (
                select v.Id,Interval(v.Lo,v.Hi) as Period from values {
                    (Id:1,Lo:1,Hi:3),(Id:1,Lo:3,Hi:5),(Id:1,Lo:6,Hi:8),(Id:2,Lo:0,Hi:10)
                } v
            ), Coverage as (
                select i.Id,IntervalUnion(i.Period) as Occupied from Items i group by i.Id
            ), Gaps as (
                select c.Id,Difference(Interval(0,10),c.Occupied) as Missing from Coverage c
            )
            select g.Id,s.Start as Lo,s.End as Hi,Duration(g.Missing) as MissingBytes,IntervalCount(c.Occupied) as Sections
            from Gaps g inner join Coverage c on g.Id=c.Id
            outer apply g.Missing s order by g.Id,s.Start
            """,
            [1, 0, 1, 4L, 2],
            [1, 5, 6, 4L, 2],
            [1, 8, 10, 4L, 2],
            [2, null, null, 0L, 1]
        );
    }

    [TestMethod]
    public void OverlappingObservationsDoNotDoubleCountSharedTime()
    {
        Check(
            """
            with Requests as (select r.Id,Interval(r.Lo,r.Hi) as Period from values { (Id:1,Lo:2,Hi:9) } r),
            Pauses as (select Interval(g.Lo,g.Hi) as Period from values { (Lo:0,Hi:5),(Lo:3,Hi:6),(Lo:7,Hi:10) } g),
            Shared as (select r.Id,Intersection(r.Period,g.Period) as Pause
               from Requests r inner join Pauses g on r.Period overlaps g.Period)
            select s.Id,CoveredDuration(s.Pause) as Busy,PeakConcurrency(s.Pause) as Peak
            from Shared s group by s.Id
            """,
            new object?[] { 1, 6L, 2L }
        );
    }

    [TestMethod]
    public void DistinctSetsUseStructuralEqualityAcrossQueryBranches()
    {
        Check(
            """
            with Sets as (
               select IntervalUnion(Interval(0,2),Interval(3,5)) as Region from values { (Id:1) } a
               union all
               select Difference(Interval(0,5),Interval(2,3)) as Region from values { (Id:2) } b
            )
            select Duration(s.Region) as Length,Count(*) as Copies from Sets s group by s.Region
            """,
            new object?[] { 4L, 2L }
        );
    }

    [TestMethod]
    public void EmptyAndNullSetsPreserveParentsInOuterApply()
    {
        Check(
            """
            with Sets as (select a.Id,Difference(Interval(a.Lo,5),Interval(0,5)) as Pieces
              from values { (Id:1,Lo:1),(Id:2,Lo:null) } a)
            select x.Id,IntervalCount(x.Pieces) as N,s.Start as Lo from Sets x outer apply x.Pieces s order by x.Id
            """,
            [1, 0, null],
            [2, null, null]
        );
    }

    [TestMethod]
    public void RecursiveSetDifferenceReachesEmptyFrontier()
    {
        Check(
            """
            with recursive Slots(N,Remaining) as (
                select v.Id, IntervalUnion(Interval(0,1),Interval(1,3)) from values { (Id:0) } v
                union all
                select s.N+1,Difference(s.Remaining,Interval(s.N,s.N+1)) from Slots s where s.N<3
            )
            select t.N,Duration(t.Remaining) as Remaining from Slots t order by t.N
            """,
            [0, 3L],
            [1, 2L],
            [2, 1L],
            [3, 0L]
        );
    }

    [TestMethod]
    public void ProcessCoverageRollsUpToHostCoverageWithoutDoubleCounting()
    {
        Check(
            """
            with Processes as (
                select x.Host,x.Pid,IntervalUnion(Interval(x.Lo,x.Hi)) as Occupied
                from values { (Host:1,Pid:1,Lo:1,Hi:5),(Host:1,Pid:1,Lo:2,Hi:4),
                    (Host:1,Pid:2,Lo:3,Hi:7),(Host:2,Pid:3,Lo:1,Hi:1) } x
                group by x.Host,x.Pid
            )
            select p.Host,CoveredDuration(p.Occupied) as Busy,PeakConcurrency(p.Occupied) as ActiveProcesses,
                   Duration(IntervalUnion(p.Occupied)) as Merged
            from Processes p group by p.Host order by p.Host
            """,
            [1, 6L, 2L, 6L],
            [2, 0L, 0L, 0L]
        );
    }

    [TestMethod]
    public void SegmentOrdinalityFollowsAscendingCoverage()
    {
        Check(
            """
            with Parts as (select IntervalUnion(Interval(4,6),Interval(1,2)) as Pieces from values { (Id:1) } v)
            select x.Ordinal,x.Start from Parts p cross apply p.Pieces x with ordinality order by x.Ordinal
            """,
            [0, 1],
            [1, 4]
        );
    }

    [TestMethod]
    public void GroupingUsesStructuralIntervalEquality()
    {
        Check(
            """
            with Periods as (
                select Interval(v.Lo,v.Hi) as Period
                from values { (Lo:1,Hi:3),(Lo:1,Hi:3),(Lo:2,Hi:5) } v
            )
            select IntervalStart(p.Period) as Lo,Count(*) as N
            from Periods p group by p.Period order by IntervalStart(p.Period)
            """,
            [1, 2L],
            [2, 1L]
        );
    }

    [TestMethod]
    public void RecursiveFrontierPreservesIntervalType()
    {
        Check(
            """
            with recursive Slots(N,Period) as (
                select v.Id, Interval(0,2) from values { (Id:1) } v
                union all
                select s.N+1, Interval(IntervalEnd(s.Period),IntervalEnd(s.Period)+2)
                from Slots s where s.N<3
            )
            select t.N,IntervalStart(t.Period) from Slots t order by t.N
            """,
            [1, 0],
            [2, 2],
            [3, 4]
        );
    }

    [TestMethod]
    public void CteUnionDistinctAndCaseRetainTypedNulls()
    {
        Check(
            """
            with Periods as (
                select case when a.Id=1 then Interval(1,3) else null end as Period from values { (Id:1),(Id:2) } a
                union all
                select Interval(1,3) as Period from values { (Id:1) } b
            )
            select distinct Duration(p.Period) as D from Periods p order by D
            """,
            [null],
            [2L]
        );
    }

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
        using var result = compiled!.RunTable();
        TableMaterializationTestHelper.AssertRowsInOrder(result, new object?[] { 2L });
    }

    [TestMethod]
    [DataRow(true, true)]
    [DataRow(true, false)]
    [DataRow(false, true)]
    [DataRow(false, false)]
    public void IndexedParity_ShouldProvePlanAndMatchOracle(bool optimized, bool parallel)
    {
        var ranges = IntervalOracle.Sample(75);
        var rows = ranges
            .Select(r => new BasicEntity
            {
                Money = r.Id,
                NullableValue = r.Start,
                Id = r.End!.Value,
            })
            .ToArray();
        var provider = new BasicSchemaProvider<BasicEntity>(
            new Dictionary<string, IEnumerable<BasicEntity>> { ["#A"] = rows, ["#B"] = rows }
        );
        var options = new CompilationOptions(
            useSortMergeJoin: optimized,
            parallelizationMode: parallel ? ParallelizationMode.Full : ParallelizationMode.None
        );
        const string sql =
            "select a.Money as L,b.Money as R from #A.Entities() a inner join #B.Entities() b on (a.NullableValue,a.Id) overlaps (b.NullableValue,b.Id) order by a.Money,b.Money";
        var analysis = InstanceCreator.CreateForAnalyze(
            sql,
            Guid.NewGuid().ToString(),
            provider,
            LoggerResolver,
            options
        );
        var plan = Musoq.Evaluator.IR.Physical.PhysicalPlanPrinter.Print(analysis.PhysicalPlan!);
        Assert.AreEqual(optimized, plan.Contains("[paired:", StringComparison.Ordinal), plan);
        using var compiled = InstanceCreator.CompileForExecution(
            sql,
            Guid.NewGuid().ToString(),
            provider,
            LoggerResolver,
            options
        );
        using var table = compiled.RunTable(TestContext.CancellationToken);
        CollectionAssert.AreEqual(
            new[] { typeof(decimal), typeof(decimal) },
            table.Columns.Select(c => c.ColumnType).ToArray()
        );
        var expected = IntervalOracle
            .Matches(ranges, ranges)
            .Select(m => new object?[] { (decimal)m.Left, (decimal)m.Right })
            .ToArray();
        TableMaterializationTestHelper.AssertRowsInOrder(table, expected);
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
            using var cancelled = compiled.RunTable(new CancellationToken(true));
            _ = cancelled.Count;
        });
        for (var i = 0; i < 2; i++)
        {
            using var table = compiled.RunTable();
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
        using var result = compiled.RunTable();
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

    [TestMethod]
    public void MaintenanceWindows_ShouldPreserveEveryJoinKind()
    {
        const string left = "select a.Id,b.Id from #A.Entities() a ";
        const string right = " join #B.Entities() b on (a.Id,a.Id+1) overlaps (b.Id,b.Id+1) order by a.Id,b.Id";
        Check(left + "inner" + right, new object?[] { 1, 1 });
        Check(left + "left outer" + right, [1, 1], [2, null], [5, null]);
        Check(left + "right outer" + right, [null, 3], [1, 1]);
        Check(left + "full outer" + right, [null, 3], [1, 1], [2, null], [5, null]);
        const string side = "select a.Id from #A.Entities() a ";
        const string tail = " join #B.Entities() b on (a.Id,a.Id+1) overlaps (b.Id,b.Id+1) order by a.Id";
        Check(side + "semi" + tail, new object?[] { 1 });
        Check(side + "anti" + tail, [2], [5]);
    }

    [TestMethod]
    public void SelfJoin_ShouldMatchDistinctReservations()
    {
        Check(
            "select a.Id,b.Id from #A.Entities() a inner join #A.Entities() b on (a.Id,a.Id+2) overlaps (b.Id,b.Id+2) and a.Id<b.Id",
            new object?[] { 1, 2 }
        );
    }

    [TestMethod]
    public void IntervalThenAsOf_ShouldPreserveEveryMatch()
    {
        Check(
            "select a.Id,b.Id,c.Id from #A.Entities() a inner join #B.Entities() b on (a.Id,a.Id+2) overlaps (b.Id,b.Id+2) asof join #A.Entities() c on b.Id >= c.Id order by a.Id,b.Id",
            [1, 1, 1],
            [2, 1, 1],
            [2, 3, 2]
        );
    }

    [TestMethod]
    public void AsOfThenInterval_ShouldJoinActiveRows()
    {
        Check(
            "select a.Id,b.Id,c.Id from #A.Entities() a asof join #B.Entities() b on a.Id >= b.Id inner join #B.Entities() c on (b.Id,b.Id+1) overlaps (c.Id,c.Id+1) order by a.Id",
            [1, 1, 1],
            [2, 1, 1],
            [5, 3, 3]
        );
    }

    [TestMethod]
    public void OuterApply_ShouldExposeActiveElements()
    {
        Check(
            "select a.Id,x.Value from #A.Entities() a outer apply a.Array x where (a.Id,a.Id+1) overlaps (x.Value,x.Value+1) order by a.Id",
            [1, 1],
            [2, 2]
        );
    }

    [TestMethod]
    public void ReusedCte_ShouldKeepParameterBoundsAcrossConsumers()
    {
        Check(
            "param (lo:int=1); let hi:int=4; with Ranges as (select a.Id as Lo,a.Id+1 as Hi from #A.Entities() a), Hits as (select r.Lo as Id from Ranges r where (r.Lo,r.Hi) overlaps ($lo,$hi)) select x.Id,y.Id from Hits x inner join Hits y on (x.Id,x.Id+2) overlaps (y.Id,y.Id+2) order by x.Id,y.Id",
            [1, 1],
            [1, 2],
            [2, 1],
            [2, 2]
        );
    }

    [TestMethod]
    public void ScalarSubquery_ShouldFindFirstMatchingWindow()
    {
        Check(
            "select a.Id,(select b.Id from #B.Entities() b where (b.Id,b.Id+2) overlaps (a.Id,a.Id+2) order by b.Id take 1) as WindowId from #A.Entities() a order by a.Id",
            [1, 1],
            [2, 1],
            [5, null]
        );
    }

    [TestMethod]
    public void IndependentSubqueries_ShouldPreserveWindowBounds()
    {
        Check(
            "select a.Id,(select b.Id from #B.Entities() b where (b.Id,b.Id+1) overlaps (3,4)) as WindowId from #A.Entities() a where exists (select x.Id from #B.Entities() x where (x.Id,x.Id+1) overlaps (1,2)) order by a.Id",
            [1, 3],
            [2, 3],
            [5, 3]
        );
    }

    [TestMethod]
    public void SetOperations_ShouldRespectIntervalMembership()
    {
        const string left = "select a.Id as Id from #A.Entities() a where (a.Id,a.Id+1) overlaps (1,4) ";
        const string right =
            " (Id) select b.Id as Id from #B.Entities() b where (b.Id,b.Id+1) overlaps (1,4) order by Id";
        Check(left + "union" + right, [1], [2], [3]);
        Check(left + "intersect" + right, new object?[] { 1 });
        Check(left + "except" + right, new object?[] { 2 });
    }

    [TestMethod]
    public void PauseAttribution_ShouldAggregateConditionalDurations()
    {
        Check(
            "select a.Id,Sum(case when b.Id>1 then OverlapDuration(a.Id,a.Id+2,b.Id,b.Id+2) else 0L end) as D from #A.Entities() a inner join #B.Entities() b on (a.Id,a.Id+2) overlaps (b.Id,b.Id+2) group by a.Id having Count(b.Id)>1",
            new object?[] { 2, 1L }
        );
    }

    [TestMethod]
    public void SlidingDuration_ShouldUsePreviousMatch()
    {
        Check(
            "with Hits as (select a.Id as Id, OverlapDuration(a.Id,a.Id+2,1,4) as D from #A.Entities() a) select h.Id,Sum(h.D) over (order by h.Id rows between 1 preceding and current row) as S from Hits h order by h.Id",
            [1, 2L],
            [2, 4L],
            [5, 2L]
        );
    }

    [TestMethod]
    public void TiedDuration_ShouldPageByStableKey()
    {
        Check(
            "select a.Id,OverlapDuration(a.Id,a.Id+2,1,4) as D from #A.Entities() a order by D desc,a.Id skip 1 take 1",
            new object?[] { 2, 2L }
        );
    }

    [TestMethod]
    public void ObservationWindowShouldReportCoveredTimePeakAndGaps()
    {
        Check(
            """
            with Work as (
                select v.Id, Interval(v.Lo, v.Hi) as Period
                from values { (Id:1, Lo:1, Hi:5), (Id:1, Lo:3, Hi:7), (Id:1, Lo:9, Hi:10) } v
            )
            select w.Id, CoveredDuration(w.Period) as Busy,
                   PeakConcurrency(w.Period) as Peak,
                   Duration(Difference(Interval(0, 10), IntervalUnion(w.Period))) as Idle
            from Work w
            group by w.Id
            """,
            new object?[] { 1, 7L, 2L, 3L }
        );
    }

    [TestMethod]
    public void OverlappingTextEditsShouldCountEachChangedByteOncePerBinarySection()
    {
        const string sql = """
            binary Section { Lo: byte, Hi: byte };
            text Edit { Lo: chars[1], Hi: chars[1] };
            with Sections as (
                select r.Id, Interval(s.Lo,s.Hi) as Region
                from values { (Id:1,Data:'0004'),(Id:2,Data:'0306'),(Id:3,Data:'0608') } r
                cross apply Interpret<Section>(FromHexToBytes(r.Data)) s
            ), Changes as (
                select Interval(ToInt32(e.Lo),ToInt32(e.Hi)) as Region
                from values { (S:'24'),(S:'35') } r cross apply Parse<Edit>(r.S) e
            )
            select a.Id,CoveredDuration(Intersection(a.Region,b.Region)) as ChangedBytes
            from Sections a inner join Changes b on a.Region overlaps b.Region
            group by a.Id order by a.Id
            """;
        using var compiled = InstanceCreator.CompileForExecution(
            sql,
            Guid.NewGuid().ToString(),
            new Components.TestSchemaProvider(),
            LoggerResolver,
            TestCompilationOptions
        );
        using var result = compiled.RunTable();
        TableMaterializationTestHelper.AssertRowsInOrder(result, [1, 2L], [2, 2L]);
    }

    [TestMethod]
    public void BinarySections_ShouldDetectSharedBytes()
    {
        const string sql =
            "binary Section { Lo: byte, Hi: byte } with Sections as (select r.Id as Id,s.Lo as Lo,s.Hi as Hi from values {(Id:1,Data:'0004'),(Id:2,Data:'0306'),(Id:3,Data:'0608')} r cross apply Interpret<Section>(FromHexToBytes(r.Data)) s) select a.Id,b.Id from Sections a inner join Sections b on a.Id<b.Id and (a.Lo,a.Hi) overlaps (b.Lo,b.Hi)";
        using var compiled = InstanceCreator.CompileForExecution(
            sql,
            Guid.NewGuid().ToString(),
            new Components.TestSchemaProvider(),
            LoggerResolver,
            TestCompilationOptions
        );
        using var result = compiled.RunTable();
        TableMaterializationTestHelper.AssertRowsInOrder(result, new object?[] { 1, 2 });
    }

    [TestMethod]
    public void FullJoin_ShouldDistinguishMissingFromRealNull()
    {
        Check(
            "select a.Id,b.Id,b is missing,Coalesce(b.NullableValue,0) from #A.Entities() a full outer join #B.Entities() b on (a.Id,a.Id+1) overlaps (b.Id,b.Id+1) order by a.Id,b.Id",
            [null, 3, false, 0],
            [1, 1, false, 0],
            [2, null, true, 0],
            [5, null, true, 0]
        );
    }

    [TestMethod]
    public void ReloadedArtifact_ShouldKeepRuntimeFailureLocation()
    {
        const string sql = "select (a.Id+1,a.Id) overlaps (1,4) as M from values {(Id:1)} a";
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
        for (int i = 0; i < 2; i++)
        {
            var error = Assert.Throws<Exception>(() =>
            {
                using var table = compiled!.RunTable();
                _ = table.Count;
            });
            var reversal = Assert.IsInstanceOfType<Musoq.Runtime.Exceptions.ReversedIntervalException>(
                error.GetBaseException()
            );
            Assert.AreEqual(7, reversal.Span?.Start);
        }
    }

    [TestMethod]
    public void SharedCompiledJoin_ShouldIsolateConcurrentRuns()
    {
        using var compiled = InstanceCreator.CompileForExecution(
            Joined,
            Guid.NewGuid().ToString(),
            new BasicSchemaProvider<BasicEntity>(Sources()),
            LoggerResolver,
            TestCompilationOptions
        );
        System.Threading.Tasks.Parallel.For(
            0,
            32,
            _ =>
            {
                using var result = compiled.RunTable();
                TableMaterializationTestHelper.AssertRowsUnordered(result, [1, 1], [2, 1], [2, 3]);
            }
        );
    }

    private void Check(string sql, params object?[][] rows)
    {
        using var compiled = CreateAndRunVirtualMachine(sql, Sources());
        using var table = compiled.RunTable(TestContext.CancellationToken);
        TableMaterializationTestHelper.AssertRowsInOrder(table, rows);
    }
}
