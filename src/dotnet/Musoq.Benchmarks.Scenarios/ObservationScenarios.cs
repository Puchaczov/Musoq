using System.Globalization;
using Musoq.Plugins;
using Musoq.Schema;
using Musoq.Schema.DataSources;
using Musoq.Schema.Managers;
using Musoq.Schema.Optimization;

namespace Musoq.Benchmarks.Scenarios;

public readonly record struct StationReading<T>(string Station, T Temperature);

internal static class ObservationScenarios
{
    private static readonly string[] Projections =
    [
        "Count(*) as Samples",
        "Sum(Temperature) as Total",
        "Avg(Temperature) as MeanValue",
        "Min(Temperature) as Low",
        "Max(Temperature) as High",
        "Min(Temperature) as Low, Max(Temperature) as High",
        "Sum(Temperature) as Total, Count(*) as Samples",
        "Min(Temperature) as Low, Avg(Temperature) as MeanValue, Max(Temperature) as High, Count(*) as Samples",
        "Min(Temperature) as Low, Avg(Temperature) as MeanValue, Max(Temperature) as High, Sum(Temperature) as Total, Count(*) as Samples",
        "ParallelAvg(Temperature) as MeanValue",
        "ParallelSum(Temperature) as Total",
        "Min(Temperature) as Low, ParallelAvg(Temperature) as MeanValue, Max(Temperature) as High, Count(*) as Samples",
    ];

    internal static IEnumerable<Scenario> Cases()
    {
        foreach (var delivery in new[] { "Resident", "Partitions" })
        foreach (var type in new[] { "Decimal", "Double" })
        foreach (var filtered in new[] { false, true })
            for (var i = 0; i < (type == "Decimal" ? 9 : 12); i++)
            {
                var profile = type + (filtered ? "Positive" : "All") + delivery;
                var where = filtered ? " where Temperature > 0" : "";
                yield return new(
                    $"EP_P1_A{i + 1:D2}_{profile}",
                    "Execution plans",
                    $"{profile} with 413 possible station keys and signed tenths.",
                    $"select Station, {Projections[i]} from observations.rows(){where} group by Station order by Station",
                    "core/10",
                    FixtureId: "observations",
                    DataProfileId: profile
                );
            }
    }

    internal static PreparedFixture Prepare(Scenario scenario, int count) =>
        scenario.DataProfileId.StartsWith("Decimal", StringComparison.Ordinal)
            ? Create(scenario, count, n => n / 10m)
            : Create(scenario, count, n => n / 10d);

    private static PreparedFixture Create<T>(Scenario scenario, int count, Func<int, T> convert)
    {
        var rows = Enumerable
            .Range(0, count)
            .Select(i => new StationReading<T>(
                "S" + (i % 413).ToString("D3", CultureInfo.InvariantCulture),
                convert((int)(i * 97L % 1999) - 999)
            ))
            .Chunk(4096)
            .ToArray();
        return new(
            scenario,
            count,
            ExecutionPlanScenarios.Requirements(scenario, count),
            () => new Provider<T>(rows, scenario.DataProfileId.EndsWith("Partitions", StringComparison.Ordinal))
        );
    }

    private sealed class Provider<T>(StationReading<T>[][] batches, bool partitions)
        : SchemaBase("observations", Library()),
            ISchemaProvider
    {
        private readonly AggregationScenarios.Rows<StationReading<T>> _rows = new(batches);

        public ISchema GetSchema(string schema) => this;

        public override ISchemaTable GetTableByName(
            string name,
            SourceMetadataContext context,
            params object?[] parameters
        ) =>
            new FixtureTable(
                typeof(StationReading<T>),
                [new SchemaColumn("Station", 0, typeof(string)), new SchemaColumn("Temperature", 1, typeof(T))]
            );

        public override RowSource<TRow> GetRowSource<TRow, TArguments>(
            string name,
            SourceExecutionContext context,
            TArguments arguments
        ) => EnsureSourceType<TRow, StationReading<T>>(name, _rows);

        public override SourceDescriptor DescribeSource(
            string name,
            SourceDescribeContext context,
            params object?[] parameters
        ) =>
            base.DescribeSource(name, context, parameters) with
            {
                ExecutionPermissions = partitions
                    ? SourceExecutionPermissions.OrderedPartitions
                    : SourceExecutionPermissions.ConcurrentRowProcessing,
            };

        private static MethodsAggregator Library()
        {
            var manager = new MethodsManager();
            manager.RegisterLibraries(new LibraryBase());
            return new(manager);
        }
    }
}
