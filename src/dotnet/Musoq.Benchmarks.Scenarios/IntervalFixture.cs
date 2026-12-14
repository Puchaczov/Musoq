using Musoq.Plugins;
using Musoq.Schema;
using Musoq.Schema.DataSources;
using Musoq.Schema.Managers;
using Musoq.Schema.Optimization;

namespace Musoq.Benchmarks.Scenarios;

public sealed record IntervalObservation(int Id, int ProcessId, int StartTime, int EndTime);

internal static class IntervalFixture
{
    internal static string Distribution(Scenario scenario) =>
        "N executions at 4*i lasting 6 ticks. N pauses at 4*i+1 lasting 3 ticks. Every eighth pause repeats the preceding range. Three of four observations share process 0, the fourth uses process 1.";

    internal static PreparedFixture Prepare(Scenario scenario, int count) =>
        Prepare(scenario, count, Enumerable.Range(0, count).Select(id => Observation(id, false)));

    internal static PreparedFixture PrepareUnordered(Scenario scenario, int count)
    {
        var observations = Enumerable.Range(0, count).Select(id => Observation(id, false)).ToArray();
        StandardDataProfiles.Shuffle(observations);
        return Prepare(scenario, count, observations);
    }

    private static PreparedFixture Prepare(Scenario scenario, int count, IEnumerable<IntervalObservation> observations)
    {
        var executions = new IntervalRows(observations);
        var pauses = new IntervalRows(Enumerable.Range(0, count).Select(id => Observation(id, true)));
        return new(
            scenario,
            count,
            StandardFixture.Requirements(scenario, count),
            () => new Provider(new IntervalSchema(executions, pauses))
        );
    }

    private static IntervalObservation Observation(int id, bool pause)
    {
        var slot = pause && id % 8 == 7 ? id - 1 : id;
        var start = checked(slot * 4 + (pause ? 1 : 0));
        return new(id, slot % 4 == 3 ? 1 : 0, start, checked(start + (pause ? 3 : 6)));
    }

    internal sealed class Provider(ISchema source) : ISchemaProvider
    {
        public ISchema GetSchema(string schema) =>
            schema.TrimStart('#').Equals("bench", StringComparison.OrdinalIgnoreCase)
                ? source
                : throw new InvalidOperationException($"Unknown interval schema '{schema}'.");
    }
}

public sealed class IntervalRows(IEnumerable<IntervalObservation> observations) : RowSource<IntervalObservation>
{
    private readonly IntervalObservation[][] _chunks = observations.Chunk(4096).ToArray();
    public override IEnumerable<IReadOnlyList<IntervalObservation>> Chunks => _chunks;
}

public sealed class IntervalSchema(IntervalRows executions, IntervalRows pauses) : SchemaBase("bench", CreateLibrary())
{
    internal static MethodsAggregator CreateLibrary()
    {
        var methods = new MethodsManager();
        methods.RegisterLibraries(new LibraryBase());
        return new(methods);
    }

    public override ISchemaTable GetTableByName(string name, SourceMetadataContext context, params object?[] parameters)
    {
        _ = Resolve(name);
        return new FixtureTable(
            typeof(IntervalObservation),
            [
                new SchemaColumn(nameof(IntervalObservation.Id), 0, typeof(int)),
                new SchemaColumn(nameof(IntervalObservation.ProcessId), 1, typeof(int)),
                new SchemaColumn(nameof(IntervalObservation.StartTime), 2, typeof(int)),
                new SchemaColumn(nameof(IntervalObservation.EndTime), 3, typeof(int)),
            ]
        );
    }

    public override RowSource<T> GetRowSource<T, TArguments>(
        string name,
        SourceExecutionContext context,
        TArguments arguments
    ) => EnsureSourceType<T, IntervalObservation>(name, Resolve(name));

    private IntervalRows Resolve(string name) =>
        name switch
        {
            "executions" => executions,
            "pauses" => pauses,
            _ => throw new InvalidOperationException($"Unknown interval source '{name}'."),
        };
}
