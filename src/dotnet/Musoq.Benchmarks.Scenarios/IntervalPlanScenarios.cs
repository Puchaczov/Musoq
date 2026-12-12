namespace Musoq.Benchmarks.Scenarios;

internal static class IntervalPlanScenarios
{
    private static Scenario Join(string name, string description, string predicate, string source = "rows") =>
        new(
            "EP_Interval" + name,
            "Execution plans",
            description,
            $"select a.Id as LeftId,b.Id as RightId from bench.rows() a inner join bench.{source}() b on {predicate}",
            "core/8.9",
            Ordered: false
        );

    internal static IEnumerable<Scenario> Cases()
    {
        yield return Join("AllEmpty", "Every build interval is empty.", "(a.Id,a.Id+1000) overlaps (b.Id,b.Id)");
        yield return Join(
            "EmptyHeavy",
            "Skewed keys give mostly empty intervals.",
            "(a.Id,a.Id+4) overlaps (b.Id,b.Id+b.Key)",
            "skewed"
        );
        yield return Join(
            "CompositePartition",
            "Two equality keys precede the bounds.",
            "a.Key=b.Key and a.Id=b.Id and (a.Id,a.Id+2) overlaps (b.Id,b.Id+2)"
        );
        yield return Join(
            "NativeResidual",
            "An additional inequality selects the next row.",
            "(a.Id,a.Id+2) overlaps (b.Id,b.Id+2) and a.Id<b.Id"
        );
        yield return Join(
            "LongLived",
            "One long probe spans 128 consecutive unit intervals.",
            "(a.Id,a.Id+128) overlaps (b.Id,b.Id+1)"
        );
        yield return Join(
            "Decimal",
            "Exact decimal endpoint comparisons.",
            "(a.Amount,a.Amount+1) overlaps (b.Amount,b.Amount+1)"
        );
        yield return new(
            "EP_IntervalTemporal",
            "Execution plans",
            "Filter timestamps against a fixed UTC window.",
            "select a.Id as LeftId from bench.rows() a where (a.Time, ToDateTime('2030-01-01')) overlaps (ToDateTime('2020-01-01'),ToDateTime('2020-01-01 00:00:02'))",
            "core/8.9",
            Ordered: false
        );
        yield return new(
            "EP_IntervalMixedProjection",
            "Execution plans",
            "Evaluate empty, positive, touching and disjoint projections against a fixed window.",
            "select a.Id as LeftId,OverlapStart(a.Id,a.Id*2,1,2) as Lo,OverlapEnd(a.Id,a.Id*2,1,2) as Hi,OverlapDuration(a.Id,a.Id*2,1,2) as D from bench.rows() a",
            "core/8.9",
            Ordered: false
        );
        yield return new(
            "EP_IntervalScalarReuse",
            "Execution plans",
            "Reuse validated bounds of matching executions.",
            "select a.Id as LeftId,b.Id as RightId,OverlapStart(a.StartTime,a.EndTime,b.StartTime,b.EndTime) as Lo,OverlapEnd(a.StartTime,a.EndTime,b.StartTime,b.EndTime) as Hi,OverlapDuration(a.StartTime,a.EndTime,b.StartTime,b.EndTime) as D from bench.executions() a inner join bench.executions() b on (a.StartTime,a.EndTime) overlaps (b.StartTime,b.EndTime) order by a.Id,b.Id",
            "core/8.9",
            FixtureId: "intervals"
        );

        yield return new(
            "EP_IntervalSparse",
            "Execution plans",
            "Sparse interval comparisons.",
            "select a.Id as LeftId, b.Id as RightId from bench.rows() a inner join bench.rows() b "
                + "on a.Id < b.Id + 1 and b.Id < a.Id + 1",
            "core/8.9",
            Ordered: false
        );
        yield return new(
            "EP_IntervalDisjoint",
            "Execution plans",
            "Disjoint interval comparisons.",
            "select a.Id as LeftId, b.Id as RightId from bench.rows() a inner join bench.rows() b "
                + "on a.Id * 2 < b.Id * 2 + 2 and b.Id * 2 + 1 < a.Id * 2 + 1",
            "core/8.9",
            Ordered: false
        );
        yield return new(
            "EP_IntervalDense",
            "Execution plans",
            "Dense interval comparisons.",
            "select a.Id as LeftId, b.Id as RightId from bench.rows() a inner join bench.rows() b "
                + "on a.Id >= b.Id - 8 and a.Id <= b.Id + 8",
            "core/8.9",
            Ordered: false
        );
        yield return new(
            "EP_IntervalNested",
            "Execution plans",
            "Nested interval comparisons.",
            "select a.Id as LeftId, b.Id as RightId from bench.rows() a inner join bench.lookup() b "
                + "on b.Id <= a.Id and a.Id < 1000000 - b.Id",
            "core/8.9",
            Ordered: false
        );
        yield return new(
            "EP_IntervalTouching",
            "Execution plans",
            "Touching interval comparisons.",
            "select a.Id as LeftId, b.Id as RightId from bench.rows() a inner join bench.rows() b "
                + "on a.Id <= b.Id + 1 and b.Id <= a.Id + 1",
            "core/8.9",
            Ordered: false
        );
        yield return new(
            "EP_IntervalPartition",
            "Execution plans",
            "Partition interval comparisons.",
            "select a.Id as LeftId, b.Id as RightId from bench.rows() a inner join bench.rows() b "
                + "on a.Key = b.Key and a.Id < b.Id + 5 and b.Id < a.Id + 5",
            "core/8.9",
            Ordered: false
        );
        yield return new(
            "EP_IntervalSkew",
            "Execution plans",
            "Skew interval comparisons.",
            "select a.Id as LeftId, b.Id as RightId from bench.skewed() a inner join bench.skewed() b "
                + "on a.Key = b.Key and a.Id < b.Id + 2 and b.Id < a.Id + 2",
            "core/8.9",
            Ordered: false
        );
        yield return new(
            "EP_IntervalPoint",
            "Execution plans",
            "Point interval comparisons.",
            "select a.Id as LeftId, b.Id as RightId from bench.rows() a inner join bench.rows() b "
                + "on a.Id >= b.Id and a.Id < b.Id + 2",
            "core/8.9",
            Ordered: false
        );
        yield return new(
            "EP_IntervalContains",
            "Execution plans",
            "Contains interval comparisons.",
            "select a.Id as LeftId, b.Id as RightId from bench.rows() a inner join bench.rows() b "
                + "on a.Id >= b.Id and a.Id + 2 <= b.Id + 4",
            "core/8.9",
            Ordered: false
        );
        yield return new(
            "EP_IntervalDistance",
            "Execution plans",
            "Distance interval comparisons.",
            "select a.Id as LeftId, b.Id as RightId from bench.rows() a inner join bench.rows() b "
                + "on a.Id >= b.Id - 2 and a.Id <= b.Id + 2",
            "core/8.9",
            Ordered: false
        );
        yield return new(
            "EP_IntervalComputed",
            "Execution plans",
            "Computed interval comparisons.",
            "select a.Id as LeftId, b.Id as RightId from bench.rows() a inner join bench.rows() b "
                + "on a.Id * 2 < b.Id * 2 + 3 and b.Id * 2 < a.Id * 2 + 3",
            "core/8.9",
            Ordered: false
        );
        yield return new(
            "EP_IntervalNullable",
            "Execution plans",
            "Nullable interval comparisons.",
            "select a.Id as LeftId, b.Id as RightId from bench.rows() a inner join bench.rows() b "
                + "on a.Optional < b.Id + 2 and b.Id < a.Optional + 2",
            "core/8.9",
            Ordered: false
        );
        yield return new(
            "EP_IntervalSemi",
            "Execution plans",
            "Semi interval comparisons.",
            "select a.Id as LeftId from bench.rows() a semi join bench.rows() b "
                + "on a.Id >= b.Id and a.Id < b.Id + 1",
            "core/8.9",
            Ordered: false
        );
        yield return new(
            "EP_IntervalAnti",
            "Execution plans",
            "Anti interval comparisons.",
            "select a.Id as LeftId from bench.rows() a anti join bench.rows() b "
                + "on a.Id > b.Id and a.Id < b.Id + 2",
            "core/8.9",
            Ordered: false
        );
    }
}
