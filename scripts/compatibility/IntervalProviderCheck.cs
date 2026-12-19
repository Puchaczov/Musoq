using System;
using System.Linq;
using System.Threading;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Musoq.Benchmarks.Scenarios;
using Musoq.Converter;
using Musoq.Evaluator.IR.Physical;

Musoq.Schema.ISchemaProvider provider = new FixtureProvider(1000);
void Verify(string sql, int expected, bool indexed = true)
{
    if (sql.Contains("inner join", StringComparison.Ordinal))
    {
        var analysis = InstanceCreator.CreateForAnalyze(sql, Guid.NewGuid().ToString("N"), provider, new Logger());
        var plan = PhysicalPlanPrinter.Print(analysis.PhysicalPlan!);
        if (plan.Contains("[paired:", StringComparison.Ordinal) != indexed)
            throw new InvalidOperationException(plan);
    }
    using var compiled = InstanceCreator.CompileForExecution(
        sql,
        Guid.NewGuid().ToString("N"),
        provider,
        new Logger(),
        CancellationToken.None
    );
    var count = compiled.Run().Count();
    if (count != expected)
        throw new InvalidOperationException($"Expected {expected}, got {count}");
    Console.WriteLine($"{expected} rows | {sql}");
}
const string join = "select a.Id,b.Id from bench.rows() a inner join bench.rows() b on ";
Verify("select a.Id from bench.rows() a where Interval(a.Id,a.Id+2) overlaps Interval(6,8)", 3);
Verify(
    "with E as (select a.Id, Interval(a.Id,a.Id+2) as Period from bench.rows() a) select e.Id from E e where e.Period overlaps (6,8)",
    3
);
Verify("select a.Id from bench.rows() a where Duration(Intersection(Interval(a.Id,a.Id+2),Interval(6,8)))>0L", 3);
Verify(
    "with Stats as (select CoveredDuration(Interval(a.Id,a.Id+2)) as Busy,PeakConcurrency(Interval(a.Id,a.Id+2)) as Peak from bench.rows() a) select s.Busy from Stats s where s.Busy=1001L and s.Peak=2L",
    1
);
Verify(
    "with Coverage as (select IntervalUnion(Interval(a.Id,a.Id+2)) as Occupied from bench.rows() a) select Duration(c.Occupied) as Busy from Coverage c where Duration(c.Occupied)=1001L",
    1
);
Verify(join + "a.Id < b.Id + 2 and b.Id < a.Id + 2", 2998);
Verify(join + "a.Key = b.Key and a.Id < b.Id + 2 and b.Id < a.Id + 2", 1000);
Verify(join + "a.Key = b.Key and (a.Id,a.Id+2) overlaps (b.Id,b.Id+2)", 1000);
Verify(join + "(a.Id,a.Id+2) overlaps (b.Id,b.Id+2)", 2998);
Verify("select a.Id from bench.rows() a where (a.Id::double,(a.Id+2)::double) overlaps (6::double,8::double)", 3);
Verify("select a.Id from bench.rows() a where (a.Id,a.Id+2) overlaps (6,8)", 3);
Verify(
    "select a.Id from bench.rows() a where OverlapStart(a.Id,a.Id+2,6,8) = 6 and OverlapEnd(a.Id,a.Id+2,6,8) = 8 and OverlapDuration(a.Id,a.Id+2,6,8) = 2L",
    1
);

Verify(join + "(a.Id,a.Id+2) overlaps (b.Id,b.Id+2) and a.Key=b.Key", 1000);
Verify(join + "a.Amount=b.Amount and a.Key=b.Key and (a.Id,a.Id+2) overlaps (b.Id,b.Id+2)", 1000);
Verify(join + "a.Id<b.Id and (a.Id,a.Id+2) overlaps (b.Id,b.Id+2)", 999);
#if LEGACY_FIXTURE
provider = new LegacyProvider();
Verify(
    "select a.Id from legacy.rows() a where Interval(a.Id,2)=104 and Duration(a.Id)=105 and Intersection(a.Id,2)=106 and Difference(a.Id,2)=107 and IsEmpty(a.Id)",
    64
);
Verify("select a.Id from legacy.rows() a where Duration(Interval(a.StartTime,a.EndTime))=ToTimeSpan('2.00:00:00')", 64);
Verify(
    "select a.Id from legacy.rows() a where OverlapStart(a.Id,2,1,3)=101 and OverlapEnd(a.Id,2,1,3)=102 and OverlapDuration(a.Id,2,1,3)=103",
    64
);
Verify("select a.Id from legacy.rows() a where (a.Optional,a.Optional+2) overlaps (1,4)", 2);
Verify(
    "select a.Id from legacy.rows() a where OverlapStart(a.StartTime,a.EndTime,a.StartTime,a.EndTime)=a.StartTime",
    64
);
Verify(
    "select a.Id from legacy.rows() a inner join legacy.rows() b on (a.StartTime,a.EndTime) overlaps (b.StartTime,b.EndTime) where a.Id<b.Id",
    63,
    indexed: false
);
#endif

sealed class Logger : ILoggerResolver
{
    public ILogger ResolveLogger() => NullLogger.Instance;

    public ILogger<T> ResolveLogger<T>() => NullLogger<T>.Instance;
}
