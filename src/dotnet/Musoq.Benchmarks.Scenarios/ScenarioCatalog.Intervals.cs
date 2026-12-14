namespace Musoq.Benchmarks.Scenarios;

public static partial class ScenarioCatalog
{
    private static IEnumerable<Scenario> Intervals()
    {
        yield return new(
            "B33_InequalityOverlap",
            "Relational",
            "Match executions with overlapping pauses using ordinary comparisons.",
            """
            select q.Id as QueryId, g.Id as PauseId
            from bench.executions() q
            inner join bench.pauses() g
                on q.StartTime < g.EndTime and g.StartTime < q.EndTime
            order by q.Id, g.Id
            """,
            "core/8.9",
            FixtureId: "intervals"
        );
        yield return new(
            "B33_PartitionedOverlap",
            "Relational",
            "Restrict overlapping pauses to the same process.",
            """
            select q.Id as QueryId, g.Id as PauseId
            from bench.executions() q
            inner join bench.pauses() g
                on q.ProcessId = g.ProcessId
                and q.StartTime < g.EndTime and g.StartTime < q.EndTime
            order by q.Id, g.Id
            """,
            "core/8.9",
            FixtureId: "intervals"
        );
        yield return new(
            "B33_PointInRange",
            "Relational",
            "Find executions active when each pause ends.",
            """
            select g.Id as EventId, q.Id as QueryId
            from bench.pauses() g
            inner join bench.executions() q
                on g.EndTime >= q.StartTime and g.EndTime < q.EndTime
            order by g.Id, q.Id
            """,
            "core/8.9",
            FixtureId: "intervals"
        );
        yield return new(
            "B33_OverlapsFilter",
            "Relational",
            "Find executions overlapping a fixed observation window.",
            """
            select q.Id as QueryId
            from bench.executions() q
            where (q.StartTime, q.EndTime) overlaps (5, 10)
            order by q.Id
            """,
            "core/8.9",
            FixtureId: "intervals"
        );
        yield return new(
            "B33_OverlapsJoin",
            "Relational",
            "Match executions with pauses using half-open intervals.",
            """
            select q.Id as QueryId, g.Id as PauseId
            from bench.executions() q
            inner join bench.pauses() g
                on (q.StartTime, q.EndTime) overlaps (g.StartTime, g.EndTime)
            order by q.Id, g.Id
            """,
            "core/8.9",
            FixtureId: "intervals"
        );
        yield return new(
            "B33_OverlapProjection",
            "Relational",
            "Project the shared start, end and duration of each overlapping pair.",
            """
            select q.Id as QueryId, g.Id as PauseId,
                   OverlapStart(q.StartTime,q.EndTime,g.StartTime,g.EndTime) as SharedStart,
                   OverlapEnd(q.StartTime,q.EndTime,g.StartTime,g.EndTime) as SharedEnd,
                   OverlapDuration(q.StartTime,q.EndTime,g.StartTime,g.EndTime) as SharedDuration
            from bench.executions() q
            inner join bench.pauses() g
                on (q.StartTime, q.EndTime) overlaps (g.StartTime, g.EndTime)
            order by q.Id, g.Id
            """,
            "core/8.9",
            FixtureId: "intervals"
        );
        yield return new(
            "B33_IntervalContainment",
            "Relational",
            "Find pauses completely contained within executions.",
            """
            select q.Id as QueryId, g.Id as PauseId
            from bench.executions() q
            inner join bench.pauses() g
                on q.StartTime <= g.StartTime and q.EndTime >= g.EndTime
            order by q.Id, g.Id
            """,
            "core/8.9",
            FixtureId: "intervals"
        );
        yield return new(
            "B34_FloatingInterval",
            "Relational",
            "Filter measurements against a floating-point window.",
            """
            select q.Id as QueryId
            from bench.executions() q
            where (q.StartTime::double, q.EndTime::double) overlaps (5::double, 10::double)
            order by q.Id
            """,
            "core/7.2.1",
            FixtureId: "intervals"
        );
        yield return new(
            "B34_IntervalValueJoin",
            "Relational",
            "Match intervals constructed directly from typed endpoints.",
            """
            select q.Id as QueryId, g.Id as PauseId
            from bench.executions() q
            inner join bench.pauses() g
                on Interval(q.StartTime,q.EndTime) overlaps Interval(g.StartTime,g.EndTime)
            order by q.Id,g.Id
            """,
            "core/7.2.1",
            FixtureId: "intervals"
        );
        yield return new(
            "B34_IntervalCte",
            "Relational",
            "Filter first-class intervals through a named query.",
            """
            with Events as (
                select q.Id as Id, Interval(q.StartTime,q.EndTime) as Period
                from bench.executions() q
            )
            select e.Id as QueryId from Events e
            where e.Period overlaps Interval(5,10)
            order by e.Id
            """,
            "core/7.2.1",
            FixtureId: "intervals"
        );
        yield return new(
            "B34_IntervalIntersection",
            "Relational",
            "Measure positive coverage through scalar intersection.",
            """
            select q.Id as QueryId from bench.executions() q
            where Duration(Intersection(Interval(q.StartTime,q.EndTime),Interval(5,10))) > 0L
            order by q.Id
            """,
            "core/7.2.1",
            FixtureId: "intervals"
        );
        var coverage = new Scenario(
            "B34_IntervalCoverage",
            "Relational",
            "Measure merged coverage and simultaneous activity.",
            """
            select CoveredDuration(Interval(q.StartTime,q.EndTime)) as Busy,
                PeakConcurrency(Interval(q.StartTime,q.EndTime)) as Peak
            from bench.executions() q
            """,
            "core/7.2.1",
            FixtureId: "intervals"
        );
        yield return coverage;
        yield return coverage with
        {
            Id = "B34_UnorderedCoverage",
            Description = "Measure coverage and concurrent activity for out-of-order executions.",
            FixtureId = "intervals-unordered",
            Specification = "core/7.2.4",
        };
        yield return new(
            "B34_TemporalDuration",
            "Relational",
            "Find events active during a UTC observation window using elapsed times.",
            """
            select e.Id as EventId from bench.events() e
            where (e.Started,e.Elapsed) overlaps (e.WindowStart,e.WindowEnd)
            """,
            "core/7.2.1",
            Ordered: false,
            FixtureId: "intervals-temporal"
        );
        yield return new(
            "B34_GapExpansion",
            "Relational",
            "List gaps between pauses inside the observed time span.",
            """
            with Gaps as (
                select Difference(Interval(Min(p.StartTime),Max(p.EndTime)),
                    IntervalUnion(Interval(p.StartTime,p.EndTime))) as Missing
                from bench.pauses() p
            )
            select s.Start as GapStart,s.End as GapEnd,s.End-s.Start as GapLength
            from Gaps g cross apply g.Missing s
            """,
            "core/7.2.4",
            Ordered: false,
            FixtureId: "intervals"
        );
        yield return new(
            "B34_GroupedPeakConcurrency",
            "Relational",
            "Measure busy time and peak active processes after merging each process's executions.",
            """
            with Processes as (
                select q.ProcessId,IntervalUnion(Interval(q.StartTime,q.EndTime)) as Occupied
                from bench.executions() q group by q.ProcessId
            )
            select CoveredDuration(p.Occupied) as Busy,PeakConcurrency(p.Occupied) as ActiveProcesses
            from Processes p
            """,
            "core/7.2.4",
            FixtureId: "intervals"
        );
        yield return new(
            "B34_IntervalSetCte",
            "Relational",
            "Read a normalized union through a CTE.",
            """
            with Coverage as (
                select IntervalUnion(Interval(q.StartTime,q.EndTime)) as Occupied
                from bench.executions() q
            )
            select Duration(c.Occupied) as Busy from Coverage c
            """,
            "core/7.2.1",
            FixtureId: "intervals"
        );
        yield return new(
            "B34_EndpointCte",
            "Relational",
            "Compare two projected boundaries against one interval value through a CTE.",
            """
            with Events as (
                select q.Id as Id,q.StartTime as Lo,q.EndTime as Hi
                from bench.executions() q
            )
            select e.Id as QueryId from Events e
            where (e.Lo,e.Hi) overlaps (5,10)
            order by e.Id
            """,
            "core/7.2.1",
            FixtureId: "intervals"
        );
        yield return new(
            "B34_FragmentedCoverage",
            "Relational",
            "Measure union and covered duration when every observation adds a disjoint segment.",
            """
            select IntervalCount(IntervalUnion(Interval(q.StartTime,q.StartTime+2))) as Segments,
                   CoveredDuration(Interval(q.StartTime,q.StartTime+2)) as Busy
            from bench.executions() q
            """,
            "core/7.2.4",
            FixtureId: "intervals"
        );
        yield return new(
            "B33_BoundedDistance",
            "Relational",
            "Match start times at most five ticks apart.",
            """
            select q.Id as QueryId, g.Id as PauseId
            from bench.executions() q
            inner join bench.pauses() g
                on q.StartTime >= g.StartTime - 5 and q.StartTime <= g.StartTime + 5
            order by q.Id, g.Id
            """,
            "core/8.9",
            FixtureId: "intervals"
        );
    }
}
