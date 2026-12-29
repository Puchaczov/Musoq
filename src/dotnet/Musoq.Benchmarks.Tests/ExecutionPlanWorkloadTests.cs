using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Benchmarks.Scenarios;
using Musoq.Converter;

namespace Musoq.Benchmarks.Tests;

[TestClass]
public sealed class ExecutionPlanWorkloadTests
{
    public static IEnumerable<object[]> Cases =>
        ExecutionPlanScenarios
            .All.Where(s => s.FixtureId is not ("observations" or "text-events" or "binary-events" or "search-events"))
            .Select(scenario => new object[] { scenario.Id });

    [TestMethod]
    [DynamicData(nameof(Cases))]
    public void LocalWorkloadReturnsExpectedRows(string id)
    {
        var scenario = ScenarioCatalog.Get(id);
        using var query = InstanceCreator.CompileForExecution(
            scenario.Sql,
            "execution-plan-test",
            FixtureCatalog.Prepare(scenario, 4).CreateSchemaProvider(),
            BenchmarkLogger.Instance,
            ExecutionSettings.Create(scenario, 4)
        );
        ExpectedResult expected;
        if (scenario.FixtureId == "aggregation")
            expected = AggregationExpected(scenario.DataProfileId.Replace("Parallel", "", StringComparison.Ordinal));
        else if (id.StartsWith("EP_Interval", StringComparison.Ordinal))
            expected = IntervalExpected(id);
        else if (id.StartsWith("EP_ReuseScalar", StringComparison.Ordinal))
            expected = new(
                [("Id", typeof(int)), ("Match", typeof(int?))],
                [
                    [0, 0],
                    [1, 1],
                    [2, 2],
                    [3, 2],
                ]
            );
        else if (id.StartsWith("EP_ReuseAll", StringComparison.Ordinal))
            expected = new(
                [("Id", typeof(int)), ("Larger", typeof(bool?))],
                [
                    [0, false],
                    [1, false],
                    [2, false],
                    [3, true],
                ]
            );
        else
            expected = Expected(scenario.DataProfileId);
        ResultAssertions.Execution(expected, query, scenario);
    }

    [TestMethod]
    [DataRow("EP_ReuseScalarAllowed", "LazyAsOfScalar")]
    [DataRow("EP_ReuseScalarFallback", "ApplyScalar")]
    [DataRow("EP_ReuseAllAllowed", "LazyExtremaAll")]
    [DataRow("EP_ReuseAllFallback", "ApplyAll")]
    public void ReuseFixtureSelectsExpectedSubqueryStrategy(string id, string strategy)
    {
        var scenario = ScenarioCatalog.Get(id);
        var inspection = InstanceCreator.CompileForInspection(
            scenario.Sql,
            "subquery-reuse-test",
            FixtureCatalog.Prepare(scenario, 4).CreateSchemaProvider(),
            BenchmarkLogger.Instance,
            ExecutionSettings.Create(scenario, 4)
        );
        Assert.Contains(strategy, inspection.ExecutionPlanText);
    }

    [TestMethod]
    public void MalformedInterval_ShouldProduceExpectedDiagnostic()
    {
        var control = new IntervalFailureBenchmark { ScenarioId = ExecutionPlanScenarios.Malformed.Id };
        control.Setup();
        try
        {
            Assert.AreEqual("MQ7021", control.Execute());
        }
        finally
        {
            control.Cleanup();
        }
    }

    private static ExpectedResult AggregationExpected(string profile)
    {
        var number = profile switch
        {
            "Double" => typeof(double?),
            "Single" => typeof(float?),
            _ => typeof(decimal?),
        };
        (string, Type)[] values =
        [
            ("Low", number),
            ("MeanValue", number),
            ("High", number),
            ("Total", number),
            ("Present", typeof(long)),
            ("Samples", typeof(long)),
        ];
        (string, Type)[] keyed = [("Zone", typeof(int)), .. values];
        (string, Type)[] pair = [("Zone", typeof(int)), ("Device", typeof(int)), .. values];
        // The four readings are -0.5, 0, missing, 1. Skew routes the first three to zone zero.
        return profile switch
        {
            "Global" => new(
                values,
                [
                    [-0.5m, 0.5m / 3m, 1m, 0.5m, 3L, 4L],
                ]
            ),
            "Mixed" => new(
                [.. keyed, ("PeakUnits", typeof(int?))],
                [
                    [0, -0.5m, -0.5m, -0.5m, -0.5m, 1L, 2L, -1],
                    [1, 0m, 0.5m, 1m, 1m, 2L, 2L, 2],
                ]
            ),
            "Skew" => new(
                keyed,
                [
                    [0, -0.5m, -0.25m, 0m, -0.5m, 2L, 3L],
                    [1, 1m, 1m, 1m, 1m, 1L, 1L],
                ]
            ),
            "Double" => new(
                keyed,
                [
                    [0, -0.5d, -0.5d, -0.5d, -0.5d, 1L, 2L],
                    [1, 0d, 0.5d, 1d, 1d, 2L, 2L],
                ]
            ),
            "Single" => new(
                pair,
                [
                    [0, 0, -0.5f, -0.5f, -0.5f, -0.5f, 1L, 2L],
                    [1, 0, 0f, 0.5f, 1f, 1f, 2L, 2L],
                ]
            ),
            "Composite" => new(
                pair,
                [
                    [0, 0, -0.5m, -0.5m, -0.5m, -0.5m, 1L, 2L],
                    [1, 0, 0m, 0.5m, 1m, 1m, 2L, 2L],
                ]
            ),
            "Decimal" or "Many" => new(
                keyed,
                [
                    [0, -0.5m, -0.5m, -0.5m, -0.5m, 1L, 2L],
                    [1, 0m, 0.5m, 1m, 1m, 2L, 2L],
                ]
            ),
            _ => throw new ArgumentOutOfRangeException(nameof(profile)),
        };
    }

    private static ExpectedResult IntervalExpected(string id)
    {
        var ids = Enumerable.Range(0, 4);
        var pairs = from l in ids from r in ids where Matches(id, l, r) select new object?[] { l, r };
        return id switch
        {
            "EP_IntervalTemporal" => new(
                [("LeftId", typeof(int))],
                [
                    [0],
                    [1],
                ]
            ),
            "EP_IntervalMixedProjection" => new(
                [("LeftId", typeof(int)), ("Lo", typeof(int?)), ("Hi", typeof(int?)), ("D", typeof(long?))],
                [
                    [0, null, null, 0L],
                    [1, 1, 2, 1L],
                    [2, null, null, 0L],
                    [3, null, null, 0L],
                ]
            ),
            "EP_IntervalScalarReuse" => new(
                [
                    ("LeftId", typeof(int)),
                    ("RightId", typeof(int)),
                    ("Lo", typeof(int?)),
                    ("Hi", typeof(int?)),
                    ("D", typeof(long?)),
                ],
                (
                    from l in ids
                    from r in ids
                    where Math.Abs(l - r) <= 1
                    select new object?[] { l, r, Math.Max(l, r) * 4, Math.Min(l, r) * 4 + 6, 6L - 4 * Math.Abs(l - r) }
                ).ToArray()
            ),
            "EP_IntervalSemi" => new(
                [("LeftId", typeof(int))],
                [
                    [0],
                    [1],
                    [2],
                    [3],
                ]
            ),
            "EP_IntervalAnti" => new(
                [("LeftId", typeof(int))],
                [
                    [0],
                ]
            ),
            _ => new([("LeftId", typeof(int)), ("RightId", typeof(int))], pairs.ToArray()),
        };
    }

    private static bool Matches(string id, int l, int r) =>
        id switch
        {
            "EP_IntervalAllEmpty" or "EP_IntervalEmptyHeavy" => false,
            "EP_IntervalDecimal" or "EP_IntervalCompositePartition" => l == r,
            "EP_IntervalNativeResidual" => l + 1 == r,
            "EP_IntervalLongLived" => r >= l && r < l + 128,
            "EP_IntervalSparse" => l == r,
            "EP_IntervalDisjoint" => false,
            "EP_IntervalDense" => Math.Abs(l - r) <= 8,
            "EP_IntervalNested" => r <= l && r < 3,
            "EP_IntervalTouching" => Math.Abs(l - r) <= 1,
            "EP_IntervalPartition" => l % 4 == r % 4 && Math.Abs(l - r) < 5,
            "EP_IntervalSkew" => Math.Abs(l - r) < 2,
            "EP_IntervalPoint" => l >= r && l < r + 2,
            "EP_IntervalContains" => l >= r && l + 2 <= r + 4,
            "EP_IntervalDistance" => Math.Abs(l - r) <= 2,
            "EP_IntervalComputed" => Math.Abs(l - r) <= 1,
            "EP_IntervalNullable" => l % 3 != 0 && Math.Abs(l - r) < 2,
            _ => throw new ArgumentOutOfRangeException(nameof(id)),
        };

    private static ExpectedResult Expected(string profile) =>
        profile switch
        {
            "AllPass" => new(
                [("Id", typeof(int))],
                [
                    [0],
                    [1],
                    [2],
                    [3],
                ]
            ),
            "AllFirstFails" => new([("Id", typeof(int))], []),
            "JoinSparse" => new(
                [("LeftId", typeof(int?)), ("RightId", typeof(int?))],
                [
                    [0, null],
                    [1, null],
                    [2, null],
                    [3, null],
                    [null, 0],
                    [null, 1],
                    [null, 2],
                    [null, 3],
                ]
            ),
            "JoinDense" => new(
                [("LeftId", typeof(int?)), ("RightId", typeof(int?))],
                (
                    from left in Enumerable.Range(0, 4)
                    from right in Enumerable.Range(0, 8)
                    select new object?[] { left, right }
                ).ToArray()
            ),
            "FramePeers" => new(
                [("Id", typeof(int)), ("Total", typeof(int?)), ("Present", typeof(long))],
                [
                    [0, 4, 4L],
                    [1, 4, 4L],
                    [2, 4, 4L],
                    [3, 4, 4L],
                ]
            ),
            "FrameSpaced" => new(
                [("Id", typeof(int)), ("Total", typeof(int?)), ("Present", typeof(long))],
                [
                    [0, 0, 1L],
                    [1, 4, 1L],
                    [2, 8, 1L],
                    [3, 12, 1L],
                ]
            ),
            "RankOne" => new(
                [("Id", typeof(int)), ("Ordinal", typeof(long))],
                [
                    [3, 1L],
                    [2, 2L],
                ]
            ),
            "RankMany" => new(
                [("Id", typeof(int)), ("Ordinal", typeof(long))],
                [
                    [0, 2L],
                    [1, 1L],
                    [2, 2L],
                    [3, 1L],
                ]
            ),
            _ => throw new ArgumentOutOfRangeException(nameof(profile)),
        };
}
