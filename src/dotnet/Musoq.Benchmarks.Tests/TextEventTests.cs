using System.Globalization;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Benchmarks.Scenarios;
using Musoq.Converter;

namespace Musoq.Benchmarks.Tests;

[TestClass]
public sealed class TextEventTests
{
    [TestMethod]
    public void TextHelpersSelectAllCanonicalEventSizes()
    {
        var cases = CampaignCases
            .CreateComplete(new CampaignOptions(), Path.GetTempPath())
            .Select(c => c.Definition)
            .Where(c => ScenarioCatalog.Get(c.ScenarioId).FixtureId == "text-events")
            .ToArray();
        Assert.HasCount(27, cases);
        foreach (var item in cases)
        {
            Assert.IsTrue(
                CampaignSelection.Covers("src/dotnet/Musoq.Schema/Interpreters/PreparedTextPattern.cs", item),
                item.Id
            );
            Assert.IsTrue(
                CampaignSelection.Covers("src/dotnet/Musoq.Schema/Interpreters/TextInterpreterBase.cs", item),
                item.Id
            );
        }
    }

    [TestMethod]
    [DataRow("B30_TextFixed")]
    [DataRow("B31_TextPattern")]
    [DataRow("B32_TextOptional")]
    [DataRow("B32_TextPartial")]
    [DataRow("B32_TextNested")]
    [DataRow("B32_TextRepeatChild")]
    [DataRow("B32_TextInheritance")]
    [DataRow("B32_TextChained")]
    [DataRow("B32_TextEscaped")]
    public void EventScale(string id)
    {
        var scenario = ScenarioCatalog.Get(id);
        foreach (var count in new[] { 1000, 10000, 100000 })
        {
            using var query = InstanceCreator.CompileForExecution(
                scenario.Sql,
                "canonical-events",
                FixtureCatalog.Prepare(scenario, count).CreateSchemaProvider(),
                BenchmarkLogger.Instance,
                ExecutionSettings.Create(scenario, count)
            );
            if (id == "B32_TextEscaped")
            {
                var seen = new bool[count];
                foreach (var row in query.Run())
                {
                    var values = ResultAssertions.Values(row);
                    var index = (int)values[0]!;
                    Assert.IsFalse(seen[index]);
                    seen[index] = true;
                    CheckRow(index, "Full", "Escaped", values);
                }
                for (var index = 0; index < count; index++)
                    Assert.AreEqual(index % 17 != 0 && index % 4 != 3, seen[index]);
            }
            else if (id is "B32_TextNested" or "B32_TextRepeatChild" or "B32_TextInheritance" or "B32_TextChained")
                Assert.AreEqual((count + 1L) / 2, ResultAssertions.Values(query.Run().Single())[0]);
            else if (id == "B32_TextPartial")
            {
                var i = 0;
                foreach (var row in query.Run())
                {
                    var values = ResultAssertions.Values(row);
                    Assert.AreEqual(i, values[0]);
                    CheckRow(i++, "Feature", "Partial", values);
                }
                Assert.AreEqual(count, i);
            }
            else
            {
                var hits = Enumerable
                    .Range(0, count)
                    .LongCount(i => i % 17 != 0 && (id == "B32_TextOptional" ? i % 4 == 1 : i % 2 == 0));
                Assert.AreEqual(hits, ResultAssertions.Values(query.Run().Single())[0]);
            }
        }
    }

    public static IEnumerable<object[]> Cases =>
        ExecutionPlanScenarios.All.Where(s => s.FixtureId == "text-events").Select(s => new object[] { s.Id });

    [TestMethod]
    [DynamicData(nameof(Cases))]
    public void ReadsIndependentEventValues(string id)
    {
        var scenario = ScenarioCatalog.Get(id);
        foreach (var count in new[] { 4, 1000, 10000, 100000 })
        {
            using var query = InstanceCreator.CompileForExecution(
                scenario.Sql,
                "event-check",
                FixtureCatalog.Prepare(scenario, count).CreateSchemaProvider(),
                BenchmarkLogger.Instance,
                ExecutionSettings.Create(scenario, count)
            );
            var parts = id.Split('_');
            var name = parts[^1];
            var stage = parts[2];
            if (stage is "Main" or "Validate" || stage == "Feature" && name != "Partial")
            {
                var expected = Enumerable.Range(0, count).Count(i => Matches(name, stage, i));
                Assert.AreEqual(
                    expected,
                    Convert.ToInt32(
                        ResultAssertions.Values(query.Run().Single()).Single(),
                        CultureInfo.InvariantCulture
                    ),
                    id
                );
                continue;
            }
            var ordinal = 0;
            var seen = new bool[count];
            foreach (var row in query.Run())
            {
                var values = ResultAssertions.Values(row);
                var index = (int)values[stage == "Scan" ? 1 : 0]!;
                Assert.IsFalse(seen[index]);
                seen[index] = true;
                if (name == "Partial")
                    Assert.AreEqual(ordinal, index);
                CheckRow(index, stage, name, values);
                ordinal++;
            }
            Assert.AreEqual(
                stage == "Scan" || name == "Partial"
                    ? count
                    : Enumerable.Range(0, count).Count(i => Matches(name, "Validate", i)),
                ordinal,
                id
            );
        }
    }

    private static bool Matches(string name, string stage, int i)
    {
        if (stage == "Feature")
            return i % 2 == 0;
        if (i % 17 == 0 || name == "Escaped" && i % 4 == 3)
            return false;
        if (stage == "Validate")
            return true;
        return name switch
        {
            "Escaped" => i % 4 == 0,
            "Optional" => i % 4 == 1,
            "Unicode" => i % 3 == 0,
            "Malformed" => true,
            _ => i % 2 == 0,
        };
    }

    private static void CheckRow(int i, string stage, string name, object?[] values)
    {
        string?[] encoded = [@"<a\>b>", "<ok>", @"<a\\b>", null];
        string?[] tags = ["a>b", "ok", @"a\b", null];
        var channel = i % 2 == 0 ? "HEAT" : "COOL";
        var text =
            i.ToString("000000", CultureInfo.InvariantCulture)
            + new string('~', 19 * i % 101)
            + (i % 3 == 0 ? "Ω🌿京都" : "e\u0301Bergen");
        var suffix = encoded[i % 4] + text;
        if (stage == "Scan")
        {
            Assert.AreEqual(i % 17 == 0 ? "!" : channel + "::" + suffix, values[0]);
            return;
        }
        if (stage == "Project")
        {
            if (name == "Partial")
            {
                Assert.AreEqual(i % 17 == 0 ? null : channel, values[1]);
                Assert.AreEqual(i % 17 == 0 ? "Channel" : null, values[2]);
            }
            else
            {
                Assert.AreNotEqual(0, i % 17);
                Assert.AreEqual(channel, values[1]);
            }
            return;
        }
        if (name == "Partial")
        {
            Assert.AreEqual(i % 17 == 0 ? 0 : 6 + suffix.Length, values[1]);
            Assert.AreEqual(i % 17 == 0 ? "Channel" : null, values[2]);
            return;
        }
        Assert.AreNotEqual(0, i % 17);
        var tag = name switch
        {
            "Escaped" => tags[i % 4],
            "Optional" => i % 4 == 0 ? @"a\" : encoded[i % 4]?[1..^1],
            _ => channel,
        };
        var body = name switch
        {
            "Fixed" or "Regex" => "::" + suffix,
            "Delimiter" => ":" + suffix,
            "Optional" when i % 4 == 0 => "b>" + text,
            "Optional" or "Escaped" => text,
            _ => suffix,
        };
        if (stage == "Field")
            Assert.AreEqual(tag, values[1]);
        else
        {
            if (name is "Escaped" or "Optional")
                Assert.AreEqual(channel, values[1]);
            Assert.AreEqual(tag, values[^2]);
            Assert.AreEqual(body, values[^1]);
        }
    }
}
