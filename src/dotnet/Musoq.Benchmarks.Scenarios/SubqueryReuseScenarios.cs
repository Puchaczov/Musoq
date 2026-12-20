using Musoq.Plugins;
using Musoq.Schema;
using Musoq.Schema.DataSources;
using Musoq.Schema.Managers;
using Musoq.Schema.Optimization;

namespace Musoq.Benchmarks.Scenarios;

internal static class SubqueryReuseScenarios
{
    public static IEnumerable<Scenario> Cases()
    {
        foreach (var (id, name) in new[] { ("B10_CorrelatedFallback", "Scalar"), ("B12_Quantified", "All") })
        {
            var original = ScenarioCatalog.All.Single(scenario => scenario.Id == id);
            foreach (var permission in new[] { "Allowed", "Fallback" })
                yield return original with
                {
                    Id = $"EP_Reuse{name}{permission}",
                    Category = "Execution plans",
                    Description =
                        $"{name} against three replayable rows with IDs 0 to 2. Reuse policy is {permission}.",
                    FixtureId = "subquery-reuse",
                    DataProfileId = permission,
                };
        }
    }

    public static PreparedFixture Prepare(Scenario scenario, int count)
    {
        var rows = new FixtureRows(FixtureData.Rows(count));
        var lookup = new FixtureRows(FixtureData.Rows(3));
        return new(
            scenario,
            count,
            ExecutionPlanScenarios.Requirements(scenario, count),
            () => new Provider(rows, lookup, scenario.DataProfileId == "Allowed")
        );
    }

    private sealed class Provider(FixtureRows rows, FixtureRows lookup, bool allowed)
        : SchemaBase("bench", Library()),
            ISchemaProvider
    {
        public ISchema GetSchema(string schema) => this;

        public override ISchemaTable GetTableByName(
            string name,
            SourceMetadataContext context,
            params object?[] parameters
        ) => FixtureTable.Rows();

        public override SourcePlanResult TryPlanSource(
            string name,
            SourcePlanRequest request,
            params object?[] parameters
        )
        {
            var result = SourcePlanResult.RejectAll(request);
            return result with
            {
                Replayability = RowStreamReplayability.Replayable,
                ExecutionPlan = result.ExecutionPlan with { Replayability = RowStreamReplayability.Replayable },
                EnumerationReuseKey = allowed && name == "lookup" ? name : null,
            };
        }

        public override RowSource<T> GetRowSource<T, TArguments>(
            string name,
            SourceExecutionContext context,
            TArguments arguments
        ) => EnsureSourceType<T, FixtureRow>(name, name == "rows" ? rows : lookup);

        private static MethodsAggregator Library()
        {
            var manager = new MethodsManager();
            manager.RegisterLibraries(new LibraryBase());
            return new MethodsAggregator(manager);
        }
    }
}
