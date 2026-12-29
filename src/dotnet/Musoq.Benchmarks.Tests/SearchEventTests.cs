using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Benchmarks.Scenarios;
using Musoq.Converter;
using Musoq.Evaluator;
using Musoq.Runtime;
using Musoq.Schema.DataSources;
using Musoq.Schema.Exceptions;
using Musoq.Schema.Optimization;

namespace Musoq.Benchmarks.Tests;

[TestClass]
public sealed class SearchEventTests
{
    [TestMethod]
    [DataRow("select Count(*) from hits.rows() r", QueryInstrumentationMode.Disabled, true)]
    [DataRow("select Count(*) from hits.rows() r", QueryInstrumentationMode.Full, false)]
    [DataRow("select Count(*) from hits.rows() r", QueryInstrumentationMode.SourceBoundaries, true)]
    [DataRow("select Count(*) from hits.rows() r where r.Id > 2", QueryInstrumentationMode.Disabled, false)]
    [DataRow("select Count(*) from hits.rows() r group by r.Id", QueryInstrumentationMode.Disabled, false)]
    [DataRow("select Count(r.Subkey) from hits.rows() r", QueryInstrumentationMode.Disabled, false)]
    [DataRow("select Sum(r.Id), Count(*) from hits.rows() r", QueryInstrumentationMode.Disabled, false)]
    public void CountOfferRequiresSingleGlobalCounter(string sql, QueryInstrumentationMode mode, bool selected)
    {
        var scenario = ScenarioCatalog.Get("EP_Search_S04");
        var plan = InstanceCreator.CompileForInspection(
            sql,
            "count",
            FixtureCatalog.Prepare(scenario, 1000).CreateSchemaProvider(),
            BenchmarkLogger.Instance,
            ExecutionSettings.Create(scenario, 1000).WithInstrumentationMode(mode)
        );
        Assert.AreEqual(selected, plan.ExecutionPlanText.Contains("ExactCount [provider or enumerate]"));
        Assert.AreEqual(selected, plan.GeneratedCSharpCode.Contains("QueryProgressRuntime.TryGetExactCount("));
    }

    [TestMethod]
    [DataRow("EP_Search_S01", 0L)]
    [DataRow("EP_Search_S04", 999L)]
    [DataRow("EP_Search_S17", 12L)]
    public void CountReportsAcceptedMultiplicityOnce(string scenarioId, long expected)
    {
        var scenario = ScenarioCatalog.Get(scenarioId);
        using var query = InstanceCreator.CompileForExecution(
            scenario.Sql,
            "count",
            FixtureCatalog.Prepare(scenario, 1000).CreateSchemaProvider(),
            BenchmarkLogger.Instance,
            ExecutionSettings.Create(scenario, 1000).WithInstrumentationMode(QueryInstrumentationMode.SourceBoundaries)
        );
        var snapshots = new List<QueryProgressEventArgs>();
        query.QueryProgress += (_, args) => snapshots.Add(args);

        var result = query.RunWithProfile(new QueryProgressOptions { RowsPerUpdate = 1 });
        Assert.AreEqual(expected, result.Rows.Single().GetValue<long>(0));
        Assert.AreEqual(expected, result.Profile.Sources.Single().RowsRead);
        Assert.AreEqual(expected, snapshots.Single(e => e.IsFinal).QueryRowsProcessed);
        Assert.AreEqual(expected == 0 ? 0 : 1, snapshots.Count(e => !e.IsFinal));
    }

    [TestMethod]
    public void LifecycleSupportsDeclineCancellationAndInvalidCounts()
    {
        var context = new SourceExecutionContext(
            "id",
            SourceExecutionPlan.Empty(SourceIdentity.Empty),
            default,
            [],
            new Dictionary<string, string>(),
            BenchmarkLogger.Instance.ResolveLogger()
        );
        var source = DataSourceLifecycle.OpenTypedRowSource<CountProbe, int>(
            new SearchFixtureSchema([]),
            "rows",
            new CountProbe(),
            context,
            "hits",
            "h",
            "id"
        );
        var counter = (IExactCountSource)source;
        Assert.Throws<OperationCanceledException>(() => counter.TryGetExactCount(new CancellationToken(true), out _));
        Assert.IsFalse(counter.TryGetExactCount(default, out _));
        Assert.AreEqual(42, source.Chunks.Single().Single());
        Assert.Throws<DataSourceLifecycleException>(() => counter.TryGetExactCount(default, out _));
    }

    private sealed class CountProbe : RowSource<int>, IExactCountSource
    {
        private int _offers;
        public override IEnumerable<IReadOnlyList<int>> Chunks =>
            [
                [42],
            ];

        public bool TryGetExactCount(CancellationToken token, out long count)
        {
            count = -1;
            return ++_offers == 2;
        }
    }

    [TestMethod]
    [DataRow(1000)]
    [DataRow(10000)]
    [DataRow(100000)]
    public void ClassifiedInputsPreserveLineAndOccurrenceCounts(int n)
    {
        var scenarios = ExecutionPlanScenarios.All.Where(s => s.FixtureId == "search-events").ToArray();
        Assert.HasCount(12, scenarios);
        var rare = (n - 17) / 997 + 1;
        var marked = (n / 25 + 6) / 7;
        foreach (var scenario in scenarios)
        {
            using var query = InstanceCreator.CompileForExecution(
                scenario.Sql,
                "check",
                FixtureCatalog.Prepare(scenario, n).CreateSchemaProvider(),
                BenchmarkLogger.Instance,
                ExecutionSettings.Create(scenario, n)
            );
            var expected = scenario.DataProfileId switch
            {
                "S01" => 0,
                "S02" or "S05" or "S06" => rare,
                "S03" => n / 2 - rare / 2,
                "S04" => n - rare,
                "S11" => n,
                "S13" or "S15" or "S16" => marked,
                "S17" => 2 * marked,
                "S18" => 17,
                _ => throw new AssertFailedException(scenario.Id),
            };
            var value = ResultAssertions.Values(query.Run().Single()).Single();
            Assert.AreEqual((long)expected, Convert.ToInt64(value), scenario.Id);
        }
    }
}
