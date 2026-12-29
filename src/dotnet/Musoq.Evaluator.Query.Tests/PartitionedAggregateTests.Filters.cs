using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter;
using Musoq.Evaluator.Tests.Schema.Generic;

namespace Musoq.Evaluator.Tests;

public sealed partial class PartitionedAggregateTests
{
    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void ResidualDecimalFilterRunsBeforeGroupCreation(bool stored)
    {
        var source = new PartitionedSalesSource(
            [new("absent", 1, -3m), new("later", 1, null), new(null, 1, 2m)],
            [],
            [new("later", 2, 1.5m), new("absent", 2, 0m), new(null, 2, 7m)],
            [new(null, 1, -5m), new("later", 1, 2.5m)]
        )
        {
            Stored = stored,
        };
        const string sql = """
            select Region, Min(Amount), Avg(Amount), Max(Amount), Count(*)
            from #schema.sales() where Amount > 0 group by Region
            """;
        var provider = source.Provider();
        var plan = InstanceCreator.CompileForInspection(sql, Guid.NewGuid().ToString("N"), provider, _logger, Options);
        Assert.Contains("PhysicalFilter", plan.PhysicalPlanText);
        Assert.DoesNotContain("PartitionedAggregate", plan.ExecutionPlanText);
        using var query = InstanceCreator.CompileForExecution(
            sql,
            Guid.NewGuid().ToString("N"),
            provider,
            _logger,
            Options
        );
        using var table = query.RunTable(TestContext.CancellationToken);
        var rows = table.ToArray();

        Assert.HasCount(2, rows);
        Assert.IsNull(rows[0].GetValue<string>(0));
        Assert.AreEqual(2m, rows[0].GetValue<decimal?>(1));
        Assert.AreEqual(4.5m, rows[0].GetValue<decimal?>(2));
        Assert.AreEqual(7m, rows[0].GetValue<decimal?>(3));
        Assert.AreEqual(2L, rows[0].GetValue<long>(4));
        Assert.AreEqual("later", rows[1].GetValue<string>(0));
        Assert.AreEqual(1.5m, rows[1].GetValue<decimal?>(1));
        Assert.AreEqual(2m, rows[1].GetValue<decimal?>(2));
        Assert.AreEqual(2.5m, rows[1].GetValue<decimal?>(3));
        Assert.AreEqual(2L, rows[1].GetValue<long>(4));
        Assert.AreEqual(0, source.Attempts);
        Assert.AreEqual(1, source.Enumerations);
    }
}
