using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Engines;
using Musoq.Benchmarks.Scenarios;
using Musoq.Converter;
using Musoq.Runtime;
using Musoq.Schema;

namespace Musoq.Benchmarks;

public abstract class DynamicQueryFixture
{
    protected CompiledQuery Query { get; private set; } = null!;
    protected Consumer Output { get; } = new();
    public virtual IEnumerable<string> Scenarios => ScenarioCatalog.All.Select(scenario => scenario.Id);

    [ParamsSource(nameof(Scenarios))]
    public string ScenarioId { get; set; } = "B01_Scan";
    public IEnumerable<string> Sizes => BenchmarkSizes.Labels;

    [ParamsSource(nameof(Sizes))]
    public string Size { get; set; } = "Small";

    [GlobalSetup]
    public void Setup()
    {
        using var setupTiming = MeasuredProcess.TrackSetup();
        var scenario = ScenarioCatalog.Get(ScenarioId);
        var count = BenchmarkSizes.Count(Size);
        MeasuredProcess.Record(scenario, count);
        Prepare(scenario, count);
    }

    internal void Prepare(Scenario scenario, int count)
    {
        Query = InstanceCreator.CompileForExecution(
            scenario.Sql,
            "benchmark",
            FixtureCatalog.Prepare(scenario, count).CreateSchemaProvider(),
            BenchmarkLogger.Instance,
            ExecutionSettings.Create(scenario, count)
        );
        if (scenario is { DataProfileId: "Long", MembershipIds: { } integers })
            Query.TypedParameters.SetCollection("ids", integers.Select(i => (long)i).ToArray());
        else if (scenario.MembershipIds is { } keys)
            Query.TypedParameters.SetCollection("ids", keys);
    }

    public IQueryResult<IReadOnlyRow> ReadRows() => Query.Run();

    [GlobalCleanup]
    public void Cleanup() => Query.Dispose();

    internal readonly struct ValueConsumer(Consumer consumer) : IColumnValueVisitor
    {
        public void Visit<T>(int columnIndex, in T value) => consumer.Consume(value);
    }
}
