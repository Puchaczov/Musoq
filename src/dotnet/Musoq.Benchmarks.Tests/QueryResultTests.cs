using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Benchmarks.Scenarios;
using Musoq.Converter;
using Musoq.Schema;

namespace Musoq.Benchmarks.Tests;

[TestClass]
public sealed class QueryResultTests
{
    public static IEnumerable<object[]> Cases => ScenarioCatalog.All.Select(scenario => new object[] { scenario.Id });

    [TestMethod]
    [DynamicData(nameof(Cases))]
    public void SharedQuery_ReturnsExpectedColumnsAndRows(string id) =>
        CheckScenario(id, FixtureData.TestSize, Expectations.Get(id));

    [TestMethod]
    public void GapExpansion_RepeatedPauseLeavesOneLongerGap()
    {
        const string id = "B34_GapExpansion";
        CheckScenario(
            id,
            9,
            Expectations.Get(id) with
            {
                Rows =
                [
                    [4, 5, 1],
                    [8, 9, 1],
                    [12, 13, 1],
                    [16, 17, 1],
                    [20, 21, 1],
                    [24, 25, 1],
                    [28, 33, 5],
                ],
            }
        );
    }

    [TestMethod]
    public void GroupedPeak_OverlappingExecutionsOfOneProcessCountOnce()
    {
        const string id = "B34_GroupedPeakConcurrency";
        CheckScenario(
            id,
            3,
            Expectations.Get(id) with
            {
                Rows =
                [
                    [14L, 1L],
                ],
            }
        );
    }

    [TestMethod]
    public void ShuffledCoverage_MatchesOrderedAcrossChunkBoundary()
    {
        foreach (var id in new[] { "B34_IntervalCoverage", "B34_UnorderedCoverage" })
            CheckScenario(
                id,
                4097,
                Expectations.Get(id) with
                {
                    Rows =
                    [
                        [16390L, 2L],
                    ],
                }
            );
    }

    private static void CheckScenario(string id, int count, ExpectedResult expected)
    {
        var scenario = ScenarioCatalog.Get(id);
        using var query = InstanceCreator.CompileForExecution(
            scenario.Sql,
            "correctness",
            FixtureCatalog.Prepare(scenario, count).CreateSchemaProvider(),
            BenchmarkLogger.Instance,
            ExecutionSettings.Create(scenario)
        );
        ResultAssertions.Execution(expected, query, scenario);
        ResultAssertions.Execution(expected, query, scenario);
    }

    [TestMethod]
    public void Catalog_HasUniqueIdsAndCompleteExpectationsAndRegistration()
    {
        var ids = ScenarioCatalog.All.Select(scenario => scenario.Id).ToArray();
        Assert.AreEqual(ids.Length, ids.Distinct(StringComparer.Ordinal).Count());
        CollectionAssert.AreEquivalent(ids, new QueryExecutionBenchmark().Scenarios.ToArray());
        CollectionAssert.AreEquivalent(ids, Expectations.Ids.ToArray());
    }
}

public sealed record ExpectedResult((string Name, Type Type)[] Columns, object?[][] Rows);

public static partial class Expectations
{
    private static readonly Dictionary<string, ExpectedResult> Results = Create();
    public static IEnumerable<string> Ids => Results.Keys;

    public static ExpectedResult Get(string id) => Results[id];

    private static Dictionary<string, ExpectedResult> Create()
    {
        Dictionary<string, ExpectedResult> results = new()
        {
            ["B01_Scan"] = new(
                [("Id", typeof(int)), ("Name", typeof(string))],
                [
                    [0, "item-0"],
                    [1, "item-1"],
                    [2, "item-2"],
                    [3, "item-3"],
                ]
            ),
        };
        AddRelational(results);
        AddAnalytics(results);
        results.Add(
            "B14_Skewed",
            new(
                [("Id", typeof(int)), ("Count", typeof(long)), ("Total", typeof(decimal?))],
                [
                    [0, 4L, 10m],
                ]
            )
        );
        AddInterpretation(results);
        AddComposed(results);
        results.Add(
            "B01_Wide",
            new(
                new[] { ("Id", typeof(int)) }
                    .Concat(Enumerable.Range(0, 64).Select(index => ($"C{index}", typeof(decimal))))
                    .ToArray(),
                Enumerable
                    .Range(0, 4)
                    .Select(row =>
                        new object?[] { row }
                            .Concat(Enumerable.Range(0, 64).Select(column => (object?)(row + 1m + column)))
                            .ToArray()
                    )
                    .ToArray()
            )
        );
        AddBinaryBatches(results);
        // The four-row fixture ends before the first rare line or the first marked file.
        results.Add(
            "B35_SearchRareCount",
            new(
                [("Total", typeof(long))],
                [
                    [0L],
                ]
            )
        );
        results.Add(
            "B35_SearchDenseCount",
            new(
                [("Total", typeof(long))],
                [
                    [4L],
                ]
            )
        );
        results.Add(
            "B35_SearchLineTotal",
            new(
                [("Total", typeof(int?))],
                [
                    [0],
                ]
            )
        );
        results.Add("B35_SearchFirstLine", new([("Total", typeof(int))], []));
        AddProfiles(results);
        AddCosts(results);
        return results;
    }
}

public static class ResultAssertions
{
    public static void Execution(ExpectedResult expected, Musoq.Runtime.CompiledQuery query, Scenario scenario)
    {
        var rows = query.Run();
        Check(expected, rows.Columns, rows, scenario);
    }

    public static void Table(ExpectedResult expected, Musoq.Testing.Results.Table table, Scenario scenario) =>
        Check(expected, table.Columns, table, scenario);

    private static void Check(
        ExpectedResult expected,
        IEnumerable<ISchemaColumn> metadata,
        IEnumerable<IReadOnlyRow> rows,
        Scenario scenario
    )
    {
        var columns = metadata.OrderBy(column => column.ColumnIndex).ToArray();
        Assert.HasCount(expected.Columns.Length, columns, scenario.Id);
        for (var index = 0; index < columns.Length; index++)
        {
            Assert.AreEqual(index, columns[index].ColumnIndex, scenario.Id);
            Assert.AreEqual(expected.Columns[index].Name, columns[index].ColumnName, scenario.Id);
            Assert.AreEqual(expected.Columns[index].Type, columns[index].ColumnType, scenario.Id);
        }
        Rows(expected.Rows, rows.Select(Values).ToArray(), scenario.Ordered, scenario.Id);
    }

    public static object?[] Values(IReadOnlyRow row)
    {
        var values = new object?[row.Count];
        var visitor = new AssertionVisitor(values);
        row.VisitColumns(ref visitor);
        Assert.AreEqual(values.Length, visitor.VisitedCount, "The row must visit every declared column exactly once.");
        return values;
    }

    private struct AssertionVisitor(object?[] values) : IColumnValueVisitor
    {
        private readonly bool[] _visited = new bool[values.Length];
        public int VisitedCount { get; private set; }

        public void Visit<T>(int columnIndex, in T value)
        {
            Assert.IsTrue((uint)columnIndex < (uint)values.Length, "The row visited an undeclared column.");
            Assert.IsFalse(_visited[columnIndex], "The row visited a column more than once.");
            values[columnIndex] = value;
            _visited[columnIndex] = true;
            VisitedCount++;
        }
    }

    private static bool SameRow(object?[] left, object?[] right)
    {
        if (left.Length != right.Length)
            return false;
        for (var i = 0; i < left.Length; i++)
        {
            if (left[i] is byte[] a && right[i] is byte[] b)
            {
                if (!a.AsSpan().SequenceEqual(b))
                    return false;
            }
            else if (!Equals(left[i], right[i]))
                return false;
        }
        return true;
    }

    public static void Rows(object?[][] expected, object?[][] actual, bool ordered, string id)
    {
        Assert.HasCount(expected.Length, actual, id);
        var remaining = actual.ToList();
        for (var index = 0; index < expected.Length; index++)
        {
            var match = ordered ? 0 : remaining.FindIndex(row => SameRow(row, expected[index]));
            Assert.IsTrue(match >= 0, $"{id}: missing row {index}.");
            Assert.IsTrue(SameRow(expected[index], remaining[match]), $"{id}: row {index}.");
            remaining.RemoveAt(match);
        }
    }
}
