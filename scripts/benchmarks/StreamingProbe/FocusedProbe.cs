using Musoq.Benchmarks;
using Musoq.Benchmarks.Scenarios;
using Musoq.Converter;
using Musoq.Evaluator;
using Musoq.Runtime;
using Musoq.Schema;

internal static class FocusedProbe
{
    internal static void Run(ProbeOptions options)
    {
        Console.WriteLine(ProbeTiming.Header);
        foreach (var size in options.Sizes)
            MeasureSize(options, size);
    }

    private static void MeasureSize(ProbeOptions options, int size)
    {
        if (options.IsValueProbe)
        {
            ConsumerMeasurements.Run(options, size);
            return;
        }
        var (sql, provider, settings) = Prepare(options, size);
        if (options.Mode is "reader" or "raw")
        {
            MeasurePrepared(options, size, provider);
            return;
        }
        var log = BenchmarkLogger.Instance;
        if (options.Mode == "typed")
        {
            if (options.Scenario == "Q01")
                throw new ArgumentException("Q01 projects Name and Population. Select stream.");
            var typed = InstanceCreator.CompileForTypedExecution<ProjectionOutput>(
                sql,
                "typed",
                provider,
                log,
                settings
            );
            foreach (var limit in options.Limits)
                ProbeTiming.Measure(options, size, limit, () => ReadTyped(typed.Run(), options.Consumer, limit));
            return;
        }
        using var query = InstanceCreator.CompileForExecution(sql, "probe", provider, log, settings);
        foreach (var limit in options.Limits)
            ProbeTiming.Measure(options, size, limit, () => Read(query.Run(), options.Consumer, limit));
    }

    internal static (string Sql, ISchemaProvider Provider, CompilationOptions Settings) Prepare(
        ProbeOptions options,
        int size
    )
    {
        var id = options.Scenario;
        var scenario = ScenarioCatalog.Get(id is "Parallel" or "Q01" ? "BQ_Project" : id);
        if (id == "Q01" && options.Consumer == "sum")
            throw new ArgumentException("ID sums require a projection with an integer ID.");
        if (
            !BasicQueryScenarios.Projections.Any(item => item.Id == scenario.Id)
            && id is not ("BQ_ProjectSmallChunks" or "B01_Scan")
        )
            throw new ArgumentException("Select a basic projection, B01_Scan, Q01 or Parallel.");
        var sql = ProbeQuery.Sql(id, scenario);
        var provider = FixtureCatalog.Prepare(scenario, size).CreateSchemaProvider();
        var settings = new CompilationOptions(
            usePrimitiveTypeValidation: FixtureCatalog.GetRequirements(scenario, size).ValidatePrimitiveTypes,
            maxDegreeOfParallelismOverride: options.Workers
        );
        return (sql, provider, settings);
    }

    private static void MeasurePrepared(ProbeOptions options, int size, ISchemaProvider provider)
    {
        if (options.Scenario != "BQ_Project")
            throw new ArgumentException("Prepared rows are available for BQ_Project only.");

        var data = FixtureData.Rows(size).Select(static row => new ProjectionOutput(row.Id, row.Name)).ToArray();
        var prepared = new PreparedProjection(data, provider);
        var query = new CompiledTypedQuery<ProjectionOutput>(prepared);
        Func<IEnumerable<ProjectionOutput>> open = options.Mode == "raw" ? prepared.Iterate : query.Run;
        foreach (var limit in options.Limits)
            ProbeTiming.Measure(options, size, limit, () => ReadTyped(open(), options.Consumer, limit));
    }

    private static Observation ReadTyped(IEnumerable<ProjectionOutput> rows, string consumer, int limit)
    {
        if (consumer == "count")
            return Count(rows, limit);
        if (consumer == "sum")
            return Sum(rows, limit);
        var hash = new ProbeHash();
        var count = 0;
        foreach (var row in rows)
        {
            hash.Visit(0, row.Id);
            hash.Visit(1, row.Name);
            if (++count == limit)
                break;
        }
        return new(count, hash.Value);
    }

    private static Observation Sum(IEnumerable<ProjectionOutput> rows, int limit)
    {
        long sum = 0;
        var count = 0;
        foreach (var row in rows)
        {
            sum += row.Id;
            if (++count == limit)
                break;
        }
        return new(count, sum);
    }

    internal static Observation Read(IEnumerable<IReadOnlyRow> rows, string consumer, int limit)
    {
        if (consumer == "count")
            return Count(rows, limit);
        var visitor = new ProbeHash();
        var count = 0;
        if (consumer == "sum")
        {
            long sum = 0;
            foreach (var row in rows)
            {
                sum += row.GetValue<int>(0);
                if (++count == limit)
                    break;
            }
            return new(count, sum);
        }
        foreach (var row in rows)
        {
            row.VisitColumns(ref visitor);
            if (++count == limit)
                break;
        }
        return new(count, visitor.Value);
    }

    private static Observation Count<T>(IEnumerable<T> rows, int limit)
    {
        var count = 0;
        foreach (var row in rows)
        {
            _ = row;
            if (++count == limit)
                break;
        }
        return new(count, 0);
    }
}
