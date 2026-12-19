using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Engines;
using Musoq.Benchmarks.Scenarios;
using Musoq.Converter;
using Musoq.Runtime;

namespace Musoq.Benchmarks;

[MemoryDiagnoser]
public class BasicStreamingBenchmark
{
    private CompiledQuery _query = null!;
    private readonly Consumer _consumer = new();

    public IEnumerable<string> Scenarios => BasicQueryScenarios.Projections.Select(scenario => scenario.Id);

    [ParamsSource(nameof(Scenarios))]
    public string ScenarioId { get; set; } = "BQ_Project";

    public IEnumerable<string> Sizes => BenchmarkSizes.Labels;

    [ParamsSource(nameof(Sizes))]
    public string Size { get; set; } = "Small";

    [GlobalSetup]
    public void Setup()
    {
        var scenario = ScenarioCatalog.Get(ScenarioId);
        var count = BenchmarkSizes.Count(Size);
        MeasuredProcess.Record(scenario, count);
        Prepare(scenario, count);
    }

    internal void Prepare(Scenario scenario, int count)
    {
        _query = InstanceCreator.CompileForExecution(
            scenario.Sql,
            "stream",
            FixtureCatalog.Prepare(scenario, count).CreateSchemaProvider(),
            BenchmarkLogger.Instance,
            ExecutionSettings.Create(scenario, count)
        );
    }

    public IQueryResult<Musoq.Schema.IReadOnlyRow> ReadRows() => _query.Run();

    [Benchmark]
    public long Execute()
    {
        long count = 0;
        var visitor = new QueryExecutionBenchmark.ValueConsumer(_consumer);
        foreach (var row in ReadRows())
        {
            row.VisitColumns(ref visitor);
            count++;
        }
        return count;
    }

    [GlobalCleanup]
    public void Cleanup() => _query.Dispose();
}
