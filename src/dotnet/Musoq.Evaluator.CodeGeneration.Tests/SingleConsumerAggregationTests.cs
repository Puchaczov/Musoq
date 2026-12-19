using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Benchmarks;
using Musoq.Benchmarks.Scenarios;
using Musoq.Converter;

namespace Musoq.Evaluator.Tests;

[TestClass]
public sealed class SingleConsumerAggregationTests
{
    [TestMethod]
    [DataRow("cross apply r.Items i", 4, 6L)]
    [DataRow("inner join bench.lookup() d on r.Key = d.Key", 3, 3L)]
    public void CountByStableKey_ConsumesMatchedValuesDirectly(string expansion, int groups, long matches)
    {
        var sql = $"select r.Key as K, Count(1) as Total from bench.rows() r {expansion} group by r.Key order by r.Key";
        var source = new FixtureProvider(12);
        var plan = InstanceCreator.CompileForInspection(
            sql,
            Guid.NewGuid().ToString(),
            source,
            BenchmarkLogger.Instance
        );
        using var query = InstanceCreator.CompileForExecution(
            sql,
            Guid.NewGuid().ToString(),
            source,
            BenchmarkLogger.Instance
        );
        var counts = query.Run().Select(row => (row.GetValue<int>(0), row.GetValue<long>(1))).ToArray();
        CollectionAssert.AreEqual(Enumerable.Range(0, groups).Select(i => (i, matches)).ToArray(), counts);
        Assert.Contains("TypedAggregateSet", plan.ExecutionPlanText);
        Assert.DoesNotContain("StoreTable [", plan.ExecutionPlanText);
        Assert.DoesNotContain("new Statement0Row0(", plan.GeneratedCSharpCode);
    }

    [TestMethod]
    public void FilterOnInterpretedField_UsesTheParsedRowOnce()
    {
        const string sql =
            "text Entry { Level: until '|', Number: until '|', Label: rest }; "
            + "select r.Id as Id, p.Level as Level from bench.rows() r cross apply Parse<Entry>(r.Text) p "
            + "where p.Label = 'item-2' order by r.Id";
        var source = new FixtureProvider(12);
        var plan = InstanceCreator.CompileForInspection(
            sql,
            Guid.NewGuid().ToString(),
            source,
            BenchmarkLogger.Instance
        );
        using var query = InstanceCreator.CompileForExecution(
            sql,
            Guid.NewGuid().ToString(),
            source,
            BenchmarkLogger.Instance
        );
        var rows = query.Run().Select(row => (row.GetValue<int>(0), row.GetValue<string>(1))).ToArray();
        CollectionAssert.AreEqual(new[] { (2, "INFO"), (6, "INFO"), (10, "INFO") }, rows);
        Assert.DoesNotContain("StoreTable [", plan.ExecutionPlanText);
        Assert.DoesNotContain("new Statement0Row0(", plan.GeneratedCSharpCode);
    }
}
