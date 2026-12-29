using System.Globalization;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Benchmarks.Scenarios;
using Musoq.Converter;

namespace Musoq.Benchmarks.Tests;

[TestClass]
public sealed class ObservationTests
{
    public static IEnumerable<object[]> Cases =>
        ExecutionPlanScenarios.All.Where(s => s.FixtureId == "observations").Select(s => new object[] { s.Id });

    [TestMethod]
    public void DiagnosticCasesStayLocal()
    {
        Assert.AreEqual(84, Cases.Count());
        Assert.IsFalse(
            CampaignCases
                .CreateComplete(new CampaignOptions(Mode: "Official"), Path.GetTempPath())
                .Any(c => c.Definition.Id.StartsWith("EP_P1_", StringComparison.Ordinal))
        );
    }

    [TestMethod]
    [DynamicData(nameof(Cases))]
    public void ResultsMatchIndependentGroups(string id)
    {
        var scenario = ScenarioCatalog.Get(id);
        foreach (var size in new[] { 100, 10000, 100000 })
        {
            using var query = InstanceCreator.CompileForExecution(
                scenario.Sql,
                "observations-test",
                FixtureCatalog.Prepare(scenario, size).CreateSchemaProvider(),
                BenchmarkLogger.Instance,
                ExecutionSettings.Create(scenario, size)
            );
            var actual = query.Run().Select(ResultAssertions.Values).ToArray();
            var groups = Enumerable
                .Range(0, size)
                .Select(i => (Key: i % 413, Value: ((i * 97) % 1999 - 999) / 10m))
                .Where(r => !id.Contains("Positive", StringComparison.Ordinal) || r.Value > 0)
                .GroupBy(r => r.Key, r => r.Value)
                .OrderBy(g => g.Key)
                .ToArray();
            Assert.AreEqual(groups.Length, actual.Length, id);
            for (var i = 0; i < groups.Length; i++)
            {
                var g = groups[i];
                var values = Expected(id.Split('_')[2], g.ToArray());
                Assert.AreEqual("S" + g.Key.ToString("D3", CultureInfo.InvariantCulture), actual[i][0]);
                Assert.AreEqual(values.Length + 1, actual[i].Length);
                for (var j = 0; j < values.Length; j++)
                {
                    var value = actual[i][j + 1];
                    Assert.IsNotNull(value);
                    if (value is double number)
                        Assert.AreEqual((double)values[j], number, 1e-8);
                    else
                        Assert.AreEqual(values[j], Convert.ToDecimal(value, CultureInfo.InvariantCulture));
                }
            }
        }
    }

    private static decimal[] Expected(string shape, decimal[] values) =>
        shape switch
        {
            "A01" => [values.Length],
            "A02" or "A11" => [values.Sum()],
            "A03" or "A10" => [values.Average()],
            "A04" => [values.Min()],
            "A05" => [values.Max()],
            "A06" => [values.Min(), values.Max()],
            "A07" => [values.Sum(), values.Length],
            "A08" or "A12" => [values.Min(), values.Average(), values.Max(), values.Length],
            "A09" => [values.Min(), values.Average(), values.Max(), values.Sum(), values.Length],
            _ => throw new ArgumentException(shape),
        };
}
