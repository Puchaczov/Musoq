using Musoq.Plugins;
using Musoq.Schema;
using Musoq.Schema.DataSources;
using Musoq.Schema.Managers;
using Musoq.Schema.Optimization;

namespace Musoq.Benchmarks.Scenarios;

public readonly record struct Observation(
    int Zone,
    int Device,
    decimal? Amount,
    double? Voltage,
    float? Load,
    int? Units
);

internal static class AggregationScenarios
{
    internal static IEnumerable<Scenario> Cases()
    {
        foreach (var delivery in new[] { "Resident", "Partitions" })
        {
            yield return Case(delivery, "Global", "Amount", "");
            yield return Case(delivery, "Decimal", "Amount", "Zone");
            yield return Case(delivery, "Double", "Voltage", "Zone");
            yield return Case(delivery, "Single", "Load", "Zone, Device");
            yield return Case(delivery, "ParallelDouble", "Voltage", "Zone");
            yield return Case(delivery, "ParallelSingle", "Load", "Zone, Device");
            yield return Case(delivery, "Composite", "Amount", "Zone, Device");
            yield return Case(delivery, "Skew", "Amount", "Zone");
            yield return Case(delivery, "Mixed", "Amount", "Zone", ", Max(Units) as PeakUnits");
            yield return Case(delivery, "Many", "Amount", "Zone");
        }
    }

    private static Scenario Case(string delivery, string profile, string column, string keys, string extra = "")
    {
        var prefix = profile.StartsWith("Parallel", StringComparison.Ordinal) ? "Parallel" : "";
        var projection = keys.Length == 0 ? "" : keys + ", ";
        var grouping = keys.Length == 0 ? "" : $" group by {keys} order by {keys}";
        var distribution = profile switch
        {
            "Many" => "8192 zones.",
            "Skew" => "Seven of every eight observations go to zone zero.",
            _ => "64 zones with eight devices each.",
        };
        return new(
            $"EP_Agg{profile}{delivery}",
            "Execution plans",
            $"{delivery} with nullable measurements. {distribution}",
            $"select {projection}Min({column}) as Low, {prefix}Avg({column}) as MeanValue, Max({column}) as High, "
                + $"{prefix}Sum({column}) as Total, Count({column}) as Present, Count(*) as Samples{extra} from sensors.rows(){grouping}",
            "core/10",
            FixtureId: "aggregation",
            DataProfileId: profile
        );
    }

    internal static PreparedFixture Prepare(Scenario scenario, int count)
    {
        var partitions = scenario.Id.EndsWith("Partitions", StringComparison.Ordinal);
        var batches = Enumerable
            .Range(0, count)
            .Select(i => CreateRow(i, scenario.DataProfileId))
            .Chunk(16384)
            .ToArray();
        return new(
            scenario,
            count,
            ExecutionPlanScenarios.Requirements(scenario, count),
            () => new Provider(batches, partitions)
        );
    }

    private static Observation CreateRow(int id, string profile)
    {
        var index = id / 4 * 2 + id % 2;
        var zone = profile switch
        {
            "Many" => index % 8192,
            "Skew" => id % 8 == 3 ? 1 + id / 8 % 63 : 0,
            _ => index % 64,
        };
        int? units = id % 13 == 2 ? null : id % 31 - 1;
        return new(zone, id / 128 % 8, units / 2m, units / 2d, units / 2f, units);
    }

    private sealed class Provider(Observation[][] batches, bool partitions)
        : SchemaBase("sensors", Library()),
            ISchemaProvider
    {
        private readonly Rows _rows = new(batches);

        public ISchema GetSchema(string schema) => this;

        public override ISchemaTable GetTableByName(
            string name,
            SourceMetadataContext context,
            params object?[] parameters
        ) =>
            new FixtureTable(
                typeof(Observation),
                [
                    new SchemaColumn(nameof(Observation.Zone), 0, typeof(int)),
                    new SchemaColumn(nameof(Observation.Device), 1, typeof(int)),
                    new SchemaColumn(nameof(Observation.Amount), 2, typeof(decimal?)),
                    new SchemaColumn(nameof(Observation.Voltage), 3, typeof(double?)),
                    new SchemaColumn(nameof(Observation.Load), 4, typeof(float?)),
                    new SchemaColumn(nameof(Observation.Units), 5, typeof(int?)),
                ]
            );

        public override RowSource<T> GetRowSource<T, TArguments>(
            string name,
            SourceExecutionContext context,
            TArguments arguments
        ) => EnsureSourceType<T, Observation>(name, _rows);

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

    private sealed class Rows(Observation[][] batches) : RowSource<Observation>, IPartitionedRowSource<Observation>
    {
        public override IEnumerable<IReadOnlyList<Observation>> Chunks => batches;

        public bool TryConsumePartitions(
            IOrderedPartitionConsumer<Observation> consumer,
            int maximumParallelism,
            CancellationToken token
        )
        {
            var options = new ParallelOptions
            {
                CancellationToken = token,
                MaxDegreeOfParallelism = maximumParallelism,
            };
            var window = new IRowPartition<Observation>[maximumParallelism];
            for (var start = 0; start < batches.Length; start += maximumParallelism)
            {
                var count = Math.Min(batches.Length - start, maximumParallelism);
                Parallel.For(
                    0,
                    count,
                    options,
                    i =>
                    {
                        var worker = window[i] = consumer.CreatePartition();
                        foreach (ref readonly var row in batches[start + i].AsSpan())
                            if (!worker.TryAdd(in row))
                                break;
                    }
                );
                for (var i = 0; i < count; i++)
                {
                    token.ThrowIfCancellationRequested();
                    if (consumer.TryCommit(window[i]))
                        continue;
                    for (var index = start + i; index < batches.Length; index++)
                    {
                        token.ThrowIfCancellationRequested();
                        foreach (ref readonly var row in batches[index].AsSpan())
                            consumer.ConsumeSerial(in row);
                    }
                    return true;
                }
            }
            return true;
        }
    }
}
