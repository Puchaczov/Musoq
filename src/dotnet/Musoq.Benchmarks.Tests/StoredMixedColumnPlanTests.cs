using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Benchmarks.Scenarios;
using Musoq.Converter;

namespace Musoq.Benchmarks.Tests;

[TestClass]
public sealed class StoredMixedColumnPlanTests
{
    [TestMethod]
    public void StableLabelAndCapturedBoundsUseMasksWithoutVectorizingTextOrDivision()
    {
        var scenario = ScenarioCatalog.Get("V_CpuMixed");
        string Render(string sql) =>
            InstanceCreator
                .CompileForInspection(
                    sql,
                    "mixed",
                    FixtureCatalog.Prepare(scenario, 65).CreateSchemaProvider(),
                    BenchmarkLogger.Instance,
                    ExecutionSettings.Create(scenario, 65)
                )
                .GeneratedCSharpCode;

        StringAssert.Contains(Render(scenario.Sql), "ExtractMostSignificantBits");
        var parameterized =
            "param(lowerBound: int, upperBound: int); "
            + scenario.Sql.Replace(
                "r.P >= 2 and r.P < 16",
                "r.P >= $lowerBound and r.P < $upperBound",
                StringComparison.Ordinal
            );
        StringAssert.Contains(Render(parameterized), "int arg0, int arg1");
        foreach (var filter in new[] { "r.Label = 'test'", "r.P / 2 >= 1" })
        {
            var sql = scenario.Sql.Replace("r.P >= 2 and r.P < 16", filter, StringComparison.Ordinal);
            Assert.DoesNotContain("ExtractMostSignificantBits", Render(sql));
        }
    }
}
