using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter;
using Musoq.Evaluator.Tests.Schema.Generic;

namespace Musoq.Evaluator.Tests;

public sealed partial class PartitionedAggregateTests
{
    private static PartitionedSalesSource Inventory() =>
        new(
            [new("north", null, 2m), new("west", 2, null)],
            [],
            [new("east", null, 3m), new("west", 2, 1m), new("north", -3, 5m)]
        );

    [TestMethod]
    [DataRow("inner", "", "CreateMatchCounts", 5L)]
    [DataRow("left", "where r.Product is null", "CreateKeySet", 2L)]
    public void CountJoinSummarizesBuildKeysAndKeepsNullsUnmatched(
        string kind,
        string filter,
        string operation,
        long expected
    )
    {
        var sql =
            $"select Count(*) as N from #schema.sales() l {kind} join #schema.sales() r on l.Product=r.Product {filter}";
        foreach (
            var mode in new[]
            {
                QueryInstrumentationMode.Disabled,
                QueryInstrumentationMode.SourceBoundaries,
                QueryInstrumentationMode.Full,
            }
        )
        {
            var source = Inventory();
            var provider = source.Provider();
            var options = new CompilationOptions(usePrimitiveTypeValidation: false, instrumentationMode: mode);
            var plan = InstanceCreator.CompileForInspection(sql, "inspect", provider, _logger, options);
            using var query = InstanceCreator.CompileForExecution(sql, "execute", provider, _logger, options);
            using var table = query.RunTable(TestContext.CancellationToken);

            Assert.AreEqual(expected, table.Single().GetValue<long>(0));
            Assert.AreEqual(2, source.Enumerations);
            if (mode == QueryInstrumentationMode.Full)
                Assert.Contains("HashAdd [", plan.ExecutionPlanText);
            else
            {
                Assert.Contains(operation, plan.ExecutionPlanText, plan.PhysicalPlanText);
                Assert.DoesNotContain("HashAdd [", plan.ExecutionPlanText);
            }
        }
    }

    [TestMethod]
    public void CountJoinAddsLargeMultiplicitiesWithoutExpandingPairs()
    {
        const string sql =
            "select Count(*) as N from #schema.sales() l inner join #schema.sales() r on r.Product=l.Product";
        var source = new PartitionedSalesSource(Enumerable.Repeat(new Sale("north", 7, null), 50_000).ToArray());
        var provider = source.Provider();
        var plan = InstanceCreator.CompileForInspection(sql, "inspect", provider, _logger, Options);
        Assert.Contains("AddCount(", plan.ExecutionPlanText);

        using var query = InstanceCreator.CompileForExecution(sql, "execute", provider, _logger, Options);
        using var table = query.RunTable(TestContext.CancellationToken);
        Assert.AreEqual(2_500_000_000L, table.Single().GetValue<long>(0));
    }

    [TestMethod]
    [DataRow("inner", "")]
    [DataRow("left", "where r.Product is null")]
    public void EmptyJoinCountKeepsOneZeroResult(string kind, string filter)
    {
        var sql =
            $"select Count(*) as N from #schema.sales() l {kind} join #schema.sales() r on l.Product=r.Product {filter}";
        var source = new PartitionedSalesSource();
        using var query = InstanceCreator.CompileForExecution(sql, "empty", source.Provider(), _logger, Options);
        using var table = query.RunTable(TestContext.CancellationToken);
        Assert.AreEqual(0L, table.Single().GetValue<long>(0));
    }

    [TestMethod]
    [DataRow("left", "where r.Amount is null", 4L)]
    [DataRow("left", "and r.Amount>2 where r.Product is null", 4L)]
    [DataRow("inner", "where l.Amount>2", 1L)]
    [DataRow("left", "", 7L)]
    public void JoinCountRetainsResidualAndOtherColumnFilters(string kind, string filter, long expected)
    {
        var sql =
            $"select Count(*) as N from #schema.sales() l {kind} join #schema.sales() r on l.Product=r.Product {filter}";
        var provider = Inventory().Provider();
        var plan = InstanceCreator.CompileForInspection(sql, "inspect", provider, _logger, Options);
        using var query = InstanceCreator.CompileForExecution(sql, "execute", provider, _logger, Options);
        using var table = query.RunTable(TestContext.CancellationToken);

        Assert.AreEqual(expected, table.Single().GetValue<long>(0));
        Assert.DoesNotContain("CreateMatchCounts", plan.ExecutionPlanText);
        Assert.DoesNotContain("CreateKeySet", plan.ExecutionPlanText);
    }
}
