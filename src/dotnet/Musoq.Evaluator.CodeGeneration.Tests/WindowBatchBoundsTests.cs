using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Benchmarks;
using Musoq.Benchmarks.Scenarios;
using Musoq.Converter;

namespace Musoq.Evaluator.Tests;

[TestClass]
public sealed class WindowBatchBoundsTests
{
    [TestMethod]
    [DataRow("B16_RowsFrame")]
    [DataRow("B16_PartitionedRowsFrame")]
    public void PositionalFrames_ComputeBatchBoundsFromTheCurrentPosition(string scenario)
    {
        var query = ScenarioCatalog.Get(scenario);
        var plan = InstanceCreator.CompileForInspection(
            query.Sql,
            Guid.NewGuid().ToString(),
            FixtureCatalog.Prepare(query, 12).CreateSchemaProvider(),
            BenchmarkLogger.Instance
        );
        Assert.Contains("computed row bounds", plan.ExecutionPlanText);
        Assert.Contains(".ForRows(", plan.GeneratedCSharpCode);
        Assert.DoesNotContain("BatchStarts", plan.GeneratedCSharpCode);
        Assert.DoesNotContain("BatchEnds", plan.GeneratedCSharpCode);
    }
}
