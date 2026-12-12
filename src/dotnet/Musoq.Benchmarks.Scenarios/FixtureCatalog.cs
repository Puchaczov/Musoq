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
        ["standard"] = new(StandardFixture.Prepare, StandardFixture.Requirements, StandardDataProfiles.Distribution),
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
