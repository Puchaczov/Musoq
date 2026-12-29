using System.Globalization;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Benchmarks.Scenarios;
using Musoq.Converter;

namespace Musoq.Benchmarks.Tests;

[TestClass]
public sealed class BinaryEventTests
{
    public static IEnumerable<object[]> Cases =>
        ExecutionPlanScenarios
            .All.Concat(ScenarioCatalog.All)
            .Where(x => x.FixtureId == "binary-events")
            .Select(s => new object[] { s.Id });

    [TestMethod]
    public void BinaryReaderChangesSelectEveryBatchSize()
    {
        var cases = CampaignCases
            .CreateComplete(new CampaignOptions(), Path.GetTempPath())
            .Select(c => c.Definition)
            .Where(c => ScenarioCatalog.Get(c.ScenarioId).FixtureId == "binary-events")
            .ToArray();
        Assert.HasCount(15, cases);
        foreach (var item in cases)
        {
            Assert.IsTrue(
                CampaignSelection.Covers("src/dotnet/Musoq.Schema/Interpreters/BytesInterpreterBase.cs", item)
            );
            Assert.AreEqual(
                item.ScenarioId == "B29_BinaryTolerantBatch",
                CampaignSelection.Covers("src/dotnet/Musoq.Runtime/Runtime/TolerantInterpretation.cs", item)
            );
        }
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void ResultAssertionsCheckBinaryContents(bool ordered)
    {
        object?[][] expected =
        [
            [new byte[] { 1, 2 }],
        ];
        ResultAssertions.Rows(
            expected,
            [
                [new byte[] { 1, 2 }],
            ],
            ordered,
            "payload"
        );
        Assert.Throws<AssertFailedException>(() =>
            ResultAssertions.Rows(
                expected,
                [
                    [new byte[] { 1, 3 }],
                ],
                ordered,
                "payload"
            )
        );
    }

    [TestMethod]
    [DynamicData(nameof(Cases))]
    public void SensorQueriesMatchIndependentValues(string id)
    {
        foreach (var n in new[] { 4, 1000, 10000, 100000 })
        {
            var scenario = ScenarioCatalog.Get(id);
            using var query = InstanceCreator.CompileForExecution(
                scenario.Sql,
                "check",
                FixtureCatalog.Prepare(scenario, n).CreateSchemaProvider(),
                BenchmarkLogger.Instance,
                ExecutionSettings.Create(scenario, n)
            );
            var rows = query.Run().Select(ResultAssertions.Values);
            string name = id switch
            {
                "B29_BinaryBatchAggregate" => "Header",
                "B29_BinaryBatchLength" => "Variable",
                "B29_BinaryNestedBatch" => "Nested",
                "B29_BinaryTolerantBatch" => "Malformed",
                "B29_BinaryBatchFull" => "Full",
                _ => id.Split('_')[^1],
            };
            if (
                id.Contains("_Main_")
                || id.Contains("_Dense_")
                || id.StartsWith("B29_", StringComparison.Ordinal) && name != "Full"
            )
            {
                var expected = Expected(name, n, id.Contains("_Dense_"));
                CollectionAssert.AreEqual(new object[] { expected.Count, expected.Sum }, rows.Single());
            }
            else if (name == "Validate")
                Assert.AreEqual((long)n, rows.Single()[0]);
            else if (name == "Group")
            {
                var groups = rows.ToDictionary(x => (short)x[0]!, x => (long)x[1]!);
                var expected = new Dictionary<short, long>();
                for (int i = 0; i < n; ++i)
                for (short j = 0; j <= i % 7; ++j)
                    if ((11 * i + j) % 257 >= 128)
                    {
                        short key = (short)(j - 3);
                        expected[key] = expected.GetValueOrDefault(key) + 1;
                    }
                Assert.HasCount(expected.Count, groups);
                foreach (var (key, value) in expected)
                    Assert.AreEqual(value, groups[key]);
            }
            else
                CheckRows(n, name, rows);
        }
    }

    private static (long Count, long Sum) Expected(string name, int n, bool dense)
    {
        long count = 0,
            total = 0;
        for (int i = 0; i < (dense ? (n + 999) / 1000 : n); i++)
        {
            if (name == "Malformed" && i % 17 == 0)
                continue;
            int samples = dense ? Math.Min(1000, n - i * 1000) : i % 7 + 1;
            for (int j = 0; j < samples; j++)
            {
                int k = i * 11 + j;
                count++;
                total += name switch
                {
                    "Selective" => j - 3,
                    "Variable" => k * 13 % 32,
                    "Bits" => k % 8,
                    "Conditional" when k % 8 != 3 => 0,
                    _ => k % 257 - 128,
                };
            }
        }
        return (count, total);
    }

    private static void CheckRows(int n, string name, IEnumerable<object?[]> rows)
    {
        var seen = new int[n];
        bool expanded = name is "Full" or "Field" or "Ordinal";
        foreach (var row in rows)
        {
            int i = (int)row[0]!;
            var j = expanded ? (short)row[1]! + 3 : 0;
            Assert.IsTrue(j >= 0 && j <= i % 7);
            Assert.AreEqual(0, seen[i] & (1 << j));
            seen[i] |= 1 << j;
            int k = 11 * i + j;
            if (expanded)
            {
                Assert.AreEqual(name == "Ordinal" ? j : k % 257 - 128, row[2]);
                if (name != "Full")
                    continue;
                Assert.AreEqual((byte)(32 + k % 8), row[3]);
                var length = k * 13 % 32;
                Assert.AreEqual((byte)length, row[4]);
                var bytes = (byte[])row[5]!;
                Assert.HasCount(length, bytes);
                for (int t = 0; t < length; t++)
                    Assert.AreEqual((byte)((k + t) % 256), bytes[t]);
                continue;
            }
            if (name == "Scan")
            {
                var size = Enumerable.Range(i * 11, 1 + i % 7).Sum(key => 8 + key * 13 % 32);
                Assert.AreEqual(size, row[1]);
                continue;
            }
            var expected = name switch
            {
                "Primitives" => (i % 8) * 256 + 9 + (i % 128) + i % 4 + 0.25,
                "Unaligned" => i % 8 * 32,
                "Offset" or "Counted" => i % 8 * 256 + 9,
                "Fixed" => 9,
                "Sentinel" or "Parent" => 2,
                "Lax" => i % 128,
                "Generic" or "Inheritance" => i % 8,
                "Optional" => 11,
                "Partial" => 1,
                "Switch" or "Embedded" or "String" => 0,
                _ => throw new InvalidOperationException(name),
            };
            if (name is "Switch" or "Embedded" or "String")
                Assert.AreEqual(name == "Switch" ? "Normal" : "rpm", row[1]);
            else
                Assert.AreEqual(expected, Convert.ToDouble(row[1], CultureInfo.InvariantCulture), name);
        }
        for (int i = 0; i < n; ++i)
            Assert.AreEqual(expanded ? (1 << (i % 7 + 1)) - 1 : 1, seen[i]);
    }
}
