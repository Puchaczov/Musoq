using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter;
using Musoq.Runtime.Exceptions;

namespace Musoq.Evaluator.Tests;

public sealed partial class PartitionedAggregateTests
{
    [TestMethod]
    [DataRow(1)]
    [DataRow(10)]
    [DataRow(23)]
    [DataRow(24)]
    [DataRow(100)]
    public void OffsetSumsKeepEveryOutputAndNullRowAcrossChunks(int width)
    {
        var source = new Ledger([
            [new(1, -22), new(1, null)],
            [],
            [new(2, 1), new(3, 5)],
        ]);
        var terms = Enumerable.Range(0, width).Select(i => $"Sum(Change + {7 * i}) as S{i}");
        var sql = $"select {string.Join(", ", terms)} from #schema.entries()";
        var plan = InstanceCreator.CompileForInspection(sql, "inspect", source.Provider(), _logger, Options);
        using var query = InstanceCreator.CompileForExecution(sql, "sample", source.Provider(), _logger, Options);
        for (var run = 0; run < 2; run++)
        {
            using var table = query.RunTable(TestContext.CancellationToken);
            var row = table.Single();
            for (var i = 0; i < width; i++)
                Assert.AreEqual(-16L + 21L * i, row.GetValue<long?>(i));
        }
        Assert.AreEqual(2, source.Enumerations);
        if (width < 24)
            Assert.DoesNotContain("IntegralOffsetSums", plan.ExecutionPlanText);
        else
            Assert.Contains("IntegralOffsetSums", plan.ExecutionPlanText);
    }

    private static readonly string OtherOffsets = string.Join(
        ", ",
        Enumerable.Range(6, 21).Select(i => $"Sum(Change + {i})")
    );

    private static readonly string MultipleOffsets =
        $"select Sum(Change + 5), Sum(Change + 0), Sum(Change + 3), {OtherOffsets} from #schema.entries()";

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void OffsetSumsPreserveNullForEmptyAndAbsentValues(bool empty)
    {
        var source = new Ledger(
            empty
                ? []
                :
                [
                    [new(2, null)],
                    [new(3, null)],
                ]
        );
        using var query = InstanceCreator.CompileForExecution(
            MultipleOffsets,
            "absent",
            source.Provider(),
            _logger,
            Options
        );
        using var table = query.RunTable(TestContext.CancellationToken);
        var row = table.Single();
        for (var i = 0; i < 24; i++)
            Assert.IsNull(row.GetValue<long?>(i));
    }

    [TestMethod]
    public void OffsetSumsPreserveTheRowExpressionAtTheIntegerLimit()
    {
        var source = new Ledger([
            [new(3, -5)],
            [new(2, long.MaxValue)],
            [new(1, -1)],
        ]);
        using var query = InstanceCreator.CompileForExecution(
            MultipleOffsets,
            "limit",
            source.Provider(),
            _logger,
            Options
        );
        using var table = query.RunTable(TestContext.CancellationToken);
        var row = table.Single();
        Assert.AreEqual(long.MinValue + 8, row.GetValue<long?>(0));
        Assert.AreEqual(long.MaxValue - 6, row.GetValue<long?>(1));
        Assert.AreEqual(long.MinValue + 2, row.GetValue<long?>(2));
    }

    [TestMethod]
    public void OffsetSumsFailAtIntermediateOverflowEvenWhenTheFinalValueWouldFit()
    {
        var source = new Ledger([
            [new(1, long.MaxValue - 27)],
            [new(2, 0), new(3, -100)],
        ]);
        using var query = InstanceCreator.CompileForExecution(
            MultipleOffsets,
            "prefix",
            source.Provider(),
            _logger,
            Options
        );
        var failure = Assert.ThrowsExactly<QueryExecutionException>(() =>
            query.RunTable(TestContext.CancellationToken)
        );
        Assert.IsInstanceOfType<OverflowException>(failure.GetBaseException());
    }

    [TestMethod]
    [DataRow("Sum(Change + 1), Sum(Account + 3)")]
    [DataRow("Sum(Change + 1), Sum(Change + Account)")]
    [DataRow("Sum(Change + 1), Count(*)")]
    [DataRow("Sum(Change + 1) filter (where Account>0), Sum(Change + 3)")]
    public void OffsetSumsDeclineOtherInputsAndFilteredAggregates(string terms)
    {
        var sql = $"select {terms}, Sum(Change + 5), {OtherOffsets} from #schema.entries()";
        var plan = InstanceCreator.CompileForInspection(sql, "guard", new Ledger([]).Provider(), _logger, Options);
        Assert.DoesNotContain("IntegralOffsetSums", plan.ExecutionPlanText);
    }

    [TestMethod]
    [DataRow(QueryInstrumentationMode.Disabled, true)]
    [DataRow(QueryInstrumentationMode.SourceBoundaries, true)]
    [DataRow(QueryInstrumentationMode.Full, false)]
    public void OffsetSumsKeepFullOperatorObservation(QueryInstrumentationMode mode, bool shared)
    {
        var source = new Ledger([
            [new(1, 7)],
            [new(2, 2)],
        ]);
        var options = new CompilationOptions(usePrimitiveTypeValidation: false, instrumentationMode: mode);
        var plan = InstanceCreator.CompileForInspection(
            MultipleOffsets,
            "inspect",
            source.Provider(),
            _logger,
            options
        );
        Assert.AreEqual(shared, plan.ExecutionPlanText.Contains("IntegralOffsetSums", StringComparison.Ordinal));
        using var query = InstanceCreator.CompileForExecution(
            MultipleOffsets,
            "observed",
            source.Provider(),
            _logger,
            options
        );
        using var table = query.RunTable(TestContext.CancellationToken);
        var row = table.Single();
        Assert.AreEqual(19L, row.GetValue<long?>(0));
        Assert.AreEqual(61L, row.GetValue<long?>(23));
    }
}
