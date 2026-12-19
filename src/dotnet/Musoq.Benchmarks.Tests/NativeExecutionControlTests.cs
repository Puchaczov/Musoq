using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Benchmarks.Scenarios;
using Musoq.Converter;
using Musoq.Schema;

namespace Musoq.Benchmarks.Tests;

// This file also builds against the unmodified 17.1.0 benchmark projects.
// Validate the actual Large inputs independently of the timed consumers.
[TestClass]
public sealed class NativeExecutionControlTests
{
    private const int Size = 100_000;

    [TestMethod]
    [DataRow("BQ_Project", 100, true)]
    [DataRow("BQ_Filter0", 0, false)]
    [DataRow("BQ_Filter1", 1, false)]
    [DataRow("BQ_Filter50", 50, false)]
    [DataRow("BQ_Filter100", 100, false)]
    [DataRow("B01_Scan", 100, true)]
    public void ProjectionPreservesEveryExpectedIdAndName(string scenario, int selectivity, bool typed)
    {
        var expected = Enumerable
            .Range(0, Size)
            .Where(id => id % 100 < selectivity)
            .Select(id => new ProjectionOutput(id, $"item-{id % 4}"));
        Check(scenario, expected, row => new ProjectionOutput(row.GetValue<int>(0), row.GetValue<string>(1)), typed);
    }

    [TestMethod]
    public void GroupsPreserveTotalsAndFilteredCounts()
    {
        var expected = Enumerable
            .Range(0, Size)
            .GroupBy(id => id % 4)
            .Select(group => new GroupOutput(
                group.Key,
                group.Sum(id => (decimal)id + 1),
                group.LongCount(id => id % 2 == 0 && id % 3 != 0)
            ));
        Check(
            "B14_Group",
            expected,
            row => new GroupOutput(row.GetValue<int>(0), row.GetValue<decimal?>(1), row.GetValue<long>(2)),
            true
        );
    }

    [TestMethod]
    public void SlidingFramePreservesEveryTotalAndFirstValue()
    {
        var expected = Enumerable.Range(0, Size).Select(id => new WindowOutput(id, 2m * id + 1, Math.Max(1, id)));
        Check(
            "B16_RowsFrame",
            expected,
            row => new WindowOutput(row.GetValue<int>(0), row.GetValue<decimal?>(1), row.GetValue<decimal?>(2)),
            true
        );
    }

    private static void Check<T>(string id, IEnumerable<T> expected, Func<IReadOnlyRow, T> project, bool typed)
        where T : struct
    {
        var scenario = ScenarioCatalog.Get(id);
        var provider = FixtureCatalog.Prepare(scenario, Size).CreateSchemaProvider();
        var options = ExecutionSettings.Create(scenario, Size);
        var log = BenchmarkLogger.Instance;
        using var query = InstanceCreator.CompileForExecution(scenario.Sql, "benchmark", provider, log, options);
        IEnumerable<IReadOnlyRow> rows = query.Run();
        using var owned = rows as IDisposable;
        CheckRows(rows.Select(project), "dynamic");
        if (!typed)
            return;
        var bound = InstanceCreator.CompileForTypedExecution<T>(scenario.Sql, "typed", provider, log, options);
        CheckRows(bound.Run(), "typed");

        void CheckRows(IEnumerable<T> actual, string binding)
        {
            var message = $"Unexpected {binding} output for {id}.";
            if (scenario.Ordered)
                Assert.IsTrue(expected.SequenceEqual(actual), message);
            else
                CollectionAssert.AreEquivalent(expected.ToArray(), actual.ToArray(), message);
        }
    }
}
