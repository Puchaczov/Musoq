using Musoq.Schema;

namespace Musoq.Benchmarks.Scenarios;

public static class FixtureCatalog
{
    private static readonly IReadOnlyDictionary<string, FixtureDefinition> Fixtures = new Dictionary<
        string,
        FixtureDefinition
    >(StringComparer.Ordinal)
    {
        ["intervals"] = new(IntervalFixture.Prepare, StandardFixture.Requirements, IntervalFixture.Distribution),
        ["intervals-unordered"] = new(
            IntervalFixture.PrepareUnordered,
            StandardFixture.Requirements,
            scenario => IntervalFixture.Distribution(scenario) + " Executions are deterministically shuffled."
        ),
        ["intervals-temporal"] = new(
            TemporalIntervalFixture.Prepare,
            StandardFixture.Requirements,
            _ =>
                "N events in repeating groups of four starting 0, 4, 8 and 12 minutes after the Unix epoch, lasting 4, 6, 0 and 6 minutes. Fixed UTC window [4,12) minutes."
        ),
        ["standard"] = new(StandardFixture.Prepare, StandardFixture.Requirements, StandardDataProfiles.Distribution),
        ["subquery-reuse"] = new(
            SubqueryReuseScenarios.Prepare,
            ExecutionPlanScenarios.Requirements,
            s => s.Description
        ),
        ["search-events"] = new(SearchEventScenarios.Prepare, ExecutionPlanScenarios.Requirements, s => s.Description),
        ["binary-events"] = new(
            BinaryEventScenarios.Prepare,
            ExecutionPlanScenarios.Requirements,
            BinaryEventScenarios.Describe
        ),
        ["text-events"] = new(
            TextEventScenarios.Prepare,
            ExecutionPlanScenarios.Requirements,
            TextEventScenarios.Describe
        ),
        ["observations"] = new(ObservationScenarios.Prepare, ExecutionPlanScenarios.Requirements, s => s.Description),
        ["aggregation"] = new(AggregationScenarios.Prepare, ExecutionPlanScenarios.Requirements, s => s.Description),
        ["execution-plans"] = new(
            ExecutionPlanScenarios.Prepare,
            ExecutionPlanScenarios.Requirements,
            s => s.Description
        ),
        ["numeric-batch"] = new(
            NumericBatchWorkloads.Prepare,
            VectorizationScenarios.Requirements,
            s =>
                $"Type {s.DataProfileId}; Id=0..N-1; Reading=Id%64, nullable readings are null every fifth row, bounds 2 and 15; independently shuffled join input."
        ),
        ["cpu"] = new(CpuWorkloads.Prepare, VectorizationScenarios.Requirements, scenario => scenario.Description),
        ["vectorization"] = new(
            VectorizationScenarios.Prepare,
            VectorizationScenarios.Requirements,
            VectorizationScenarios.Distribution
        ),
        ["performance"] = new(
            PerformanceFixture.Prepare,
            PerformanceFixture.Requirements,
            PerformanceFixture.Distribution
        ),
        ["computed"] = new(
            ComputedProjectionFixture.Prepare,
            ComputedProjectionFixture.Requirements,
            ComputedProjectionFixture.Distribution
        ),
    };

    public static PreparedFixture Prepare(Scenario scenario, int inputCount) =>
        Definition(scenario, inputCount).Prepare(scenario, inputCount);

    public static FixtureRequirements GetRequirements(Scenario scenario, int inputCount) =>
        Definition(scenario, inputCount).Requirements(scenario, inputCount);

    public static string GetDistribution(Scenario scenario) => Definition(scenario, 0).Distribution(scenario);

    private static FixtureDefinition Definition(Scenario scenario, int inputCount)
    {
        ArgumentNullException.ThrowIfNull(scenario);
        ArgumentOutOfRangeException.ThrowIfNegative(inputCount);
        ArgumentException.ThrowIfNullOrWhiteSpace(scenario.FixtureId);
        ArgumentException.ThrowIfNullOrWhiteSpace(scenario.DataProfileId);
        return Fixtures.TryGetValue(scenario.FixtureId, out var definition)
            ? definition
            : throw new ArgumentException($"Unknown benchmark fixture '{scenario.FixtureId}'.", nameof(scenario));
    }

    private sealed record FixtureDefinition(
        Func<Scenario, int, PreparedFixture> Prepare,
        Func<Scenario, int, FixtureRequirements> Requirements,
        Func<Scenario, string> Distribution
    );
}

public sealed class PreparedFixture
{
    private readonly Func<ISchemaProvider> _createProvider;

    internal PreparedFixture(
        Scenario scenario,
        int inputCount,
        FixtureRequirements requirements,
        Func<ISchemaProvider> createProvider
    )
    {
        Scenario = scenario;
        InputCount = inputCount;
        Distribution = FixtureCatalog.GetDistribution(scenario);
        Requirements = requirements;
        _createProvider = createProvider;
    }

    public Scenario Scenario { get; }
    public int InputCount { get; }
    public string Distribution { get; }
    public FixtureRequirements Requirements { get; }

    public ISchemaProvider CreateSchemaProvider() => _createProvider();
}
