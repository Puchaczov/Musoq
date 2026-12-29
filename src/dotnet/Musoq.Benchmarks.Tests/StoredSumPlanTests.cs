using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Benchmarks.Scenarios;
using Musoq.Converter;

namespace Musoq.Benchmarks.Tests;

[TestClass]
public sealed class StoredSumPlanTests
{
    [TestMethod]
    [DataRow("Int32", "Sum", true)]
    [DataRow("Int64", "Sum", true)]
    [DataRow("NullableInt32", "Sum", false)]
    [DataRow("Double", "Sum", false)]
    [DataRow("Single", "Avg", false)]
    [DataRow("Double", "ParallelSum", true)]
    [DataRow("Single", "ParallelAvg", true)]
    public void OnlyCheckedIntegersAndPermittedFloatingPointReductionsUseVectors(
        string type,
        string function,
        bool expected
    )
    {
        var scenario = ScenarioCatalog.Get("V_NumericStored_" + type);
        var sql = $"""
            with samples as (select a.Id as Id, b.Reading as V from num.rows() a inner join num.right() b on a.Id = b.Id)
            select {function}(r.V) as Total from samples r
            """;
        var code = InstanceCreator
            .CompileForInspection(
                sql,
                "sumcheck",
                FixtureCatalog.Prepare(scenario, 65).CreateSchemaProvider(),
                BenchmarkLogger.Instance,
                ExecutionSettings.Create(scenario, 65)
            )
            .GeneratedCSharpCode;

        Assert.AreEqual(expected, code.Contains("Vector256.Sum", StringComparison.Ordinal));
    }
}
