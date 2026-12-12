namespace Musoq.Benchmarks.Scenarios;

internal static class IntervalPlanScenarios
{
    internal static IEnumerable<Scenario> Cases()
    {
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
