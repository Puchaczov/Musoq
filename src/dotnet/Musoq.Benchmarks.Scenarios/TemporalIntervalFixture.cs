using Musoq.Schema;
using Musoq.Schema.DataSources;
using Musoq.Schema.Optimization;

namespace Musoq.Benchmarks.Scenarios;

public sealed record TemporalObservation(
    int Id,
    DateTimeOffset Started,
    TimeSpan Elapsed,
    DateTimeOffset WindowStart,
    DateTimeOffset WindowEnd
);

internal sealed class TemporalIntervalFixture : SchemaBase
{
    private readonly Events _events;

    private TemporalIntervalFixture(Events events)
        : base("bench", IntervalSchema.CreateLibrary()) => _events = events;

    internal static PreparedFixture Prepare(Scenario scenario, int count)
    {
        var epoch = DateTimeOffset.UnixEpoch;
        var events = new Events(
            Enumerable
                .Range(0, count)
                .Select(id =>
                {
                    var slot = id % 4;
                    return new TemporalObservation(
                        id,
                        epoch.AddMinutes(slot * 4),
                        TimeSpan.FromMinutes(
                            slot switch
                            {
                                0 => 4,
                                2 => 0,
                                _ => 6,
                            }
                        ),
                        epoch.AddMinutes(4),
                        epoch.AddMinutes(12)
                    );
                })
        );
        return new(
            scenario,
            count,
            StandardFixture.Requirements(scenario, count),
            () => new IntervalFixture.Provider(new TemporalIntervalFixture(events))
        );
    }

    public override ISchemaTable GetTableByName(
        string name,
        SourceMetadataContext context,
        params object?[] parameters
    ) =>
        name == "events"
            ? new FixtureTable(
                typeof(TemporalObservation),
                [
                    new SchemaColumn(nameof(TemporalObservation.Id), 0, typeof(int)),
                    new SchemaColumn(nameof(TemporalObservation.Started), 1, typeof(DateTimeOffset)),
                    new SchemaColumn(nameof(TemporalObservation.Elapsed), 2, typeof(TimeSpan)),
                    new SchemaColumn(nameof(TemporalObservation.WindowStart), 3, typeof(DateTimeOffset)),
                    new SchemaColumn(nameof(TemporalObservation.WindowEnd), 4, typeof(DateTimeOffset)),
                ]
            )
            : throw new ArgumentException(name);

    public override RowSource<T> GetRowSource<T, TArguments>(
        string name,
        SourceExecutionContext context,
        TArguments arguments
    ) => name == "events" ? EnsureSourceType<T, TemporalObservation>(name, _events) : throw new ArgumentException(name);

    private sealed class Events(IEnumerable<TemporalObservation> events) : RowSource<TemporalObservation>
    {
        private readonly TemporalObservation[][] _chunks = events.Chunk(4096).ToArray();
        public override IEnumerable<IReadOnlyList<TemporalObservation>> Chunks => _chunks;
    }
}
