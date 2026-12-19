using System.Diagnostics;
using System.Globalization;
using Musoq.Benchmarks;
using Musoq.Benchmarks.Scenarios;
using Musoq.Converter;
using Musoq.Schema;
using Musoq.Testing;

// Exploratory prefix reads are deliberately separate from full-consumption campaign measurements.
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
var size = args.Length == 0 ? 100_000 : int.Parse(args[0], CultureInfo.InvariantCulture);
ArgumentOutOfRangeException.ThrowIfNegativeOrZero(size);
var log = BenchmarkLogger.Instance;
Console.WriteLine("case,mode,limit,rows,openNs,readNs,disposeNs,allocatedBytes,sampledLiveBytes");
foreach (
    var id in new[]
    {
        "Q01",
        "Parallel",
        "BQ_Project",
        "BQ_ProjectSmallChunks",
        "BQ_Filter0",
        "BQ_Filter1",
        "BQ_Filter50",
        "BQ_Filter100",
        "B01_Scan",
        "B14_Group",
        "B07_DuplicateJoin",
        "B20_TopOffset",
        "OrderedCte",
        "PagedCte",
    }
)
{
    var scenario = ScenarioCatalog.Get(id is "Q01" or "Parallel" or "OrderedCte" or "PagedCte" ? "BQ_Project" : id);
    var sql = id switch
    {
        "Q01" => "select r.Name, r.Amount as Population from bench.rows() r where r.Amount > 0",
        "Parallel" => "select r.Id as Id, ToUpper(r.Name) as Name from bench.rows() r",
        "OrderedCte" =>
            "with sorted as (select r.Id as Id from bench.rows() r order by r.Id desc) select sorted.Id from sorted",
        "PagedCte" =>
            "with page as (select r.Id as Id from bench.rows() r order by r.Id desc take 10) select page.Id from page",
        _ => scenario.Sql,
    };
    var provider = FixtureCatalog.Prepare(scenario, size).CreateSchemaProvider();
    var options = ExecutionSettings.Create(scenario, size);
    var start = Stopwatch.GetTimestamp();
    using var query = InstanceCreator.CompileForExecution(sql, "probe", provider, log, options);
    var elapsed = Stopwatch.GetElapsedTime(start);
    var source = InstanceCreator.CompileForInspection(sql, "probe", provider, log, options).GeneratedCSharpCode;
    Console.Error.WriteLine($"{id} compileMs={elapsed.TotalMilliseconds} chars={source.Length}");
    if (id is "OrderedCte" or "PagedCte")
        Console.Error.WriteLine(
            $"{id} cast={source.Contains("CastGeneratedRows", StringComparison.Ordinal)} copied={source.Contains("copiedRow", StringComparison.Ordinal)}"
        );
    Measure<IReadOnlyRow>(id, "stream", () => query.Run());
    if (id == "BQ_Project")
    {
        var typed = InstanceCreator.CompileForTypedExecution<ProjectionOutput>(sql, "typed", provider, log, options);
        var data = FixtureData.Rows(size);
        Measure<ProjectionOutput>(id, "typed", () => typed.Run());
        if (id is "OrderedCte" or "PagedCte")
            Console.Error.WriteLine(
                $"{id} cast={source.Contains("CastGeneratedRows", StringComparison.Ordinal)} copied={source.Contains("copiedRow", StringComparison.Ordinal)}"
            );
        Measure<IReadOnlyRow>(id, "collected", () => query.RunTable());
        Measure<ProjectionOutput>(id, "reference", () => Project(data));
    }
}

static IEnumerable<ProjectionOutput> Project(FixtureRow[] rows)
{
    foreach (var row in rows)
        yield return new ProjectionOutput(row.Id, row.Name);
}

static void Measure<T>(string id, string mode, Func<IEnumerable<T>> open)
{
    foreach (var limit in new[] { 1, 10, int.MaxValue })
    {
        var times = new List<(double Open, double Read, double Dispose, long Bytes)>();
        var count = 0;
        for (var pass = 0; pass < 21; pass++)
        {
            var bytes = GC.GetTotalAllocatedBytes(true);
            var a = Stopwatch.GetTimestamp();
            var reader = open().GetEnumerator();
            var b = Stopwatch.GetTimestamp();
            long c;
            count = 0;
            try
            {
                while (count < limit && reader.MoveNext())
                {
                    _ = reader.Current;
                    count++;
                }
                c = Stopwatch.GetTimestamp();
            }
            finally
            {
                reader.Dispose();
            }
            var d = Stopwatch.GetTimestamp();
            bytes = GC.GetTotalAllocatedBytes(true) - bytes;
            if (pass >= 6)
                times.Add((Ns(a, b), Ns(b, c), Ns(c, d), bytes));
        }
        var live = SampleLive(open, limit, count);
        var median = times.OrderBy(t => t.Open + t.Read + t.Dispose).ElementAt(times.Count / 2);
        Console.WriteLine(
            $"{id},{mode},{limit},{count},{median.Open:F0},{median.Read:F0},{median.Dispose:F0},{times.Select(t => t.Bytes).Order().ElementAt(times.Count / 2)},{live}"
        );
    }
}

static double Ns(long start, long end) => Stopwatch.GetElapsedTime(start, end).TotalNanoseconds;

static long SampleLive<T>(Func<IEnumerable<T>> open, int limit, int expected)
{
    var initial = GC.GetTotalMemory(true);
    using var reader = open().GetEnumerator();
    var peak = initial;
    var index = 0;
    while (index < limit && reader.MoveNext())
    {
        if (++index == 1 || index % Math.Max(1, expected / 4) == 0)
            peak = Math.Max(peak, GC.GetTotalMemory(true));
    }
    GC.KeepAlive(reader);
    if (index != expected)
        throw new InvalidOperationException("The repeat produced a different row count.");
    return peak - initial;
}
