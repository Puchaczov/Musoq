using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Benchmarks;
using Musoq.Benchmarks.Scenarios;
using Musoq.Tests.Common;

namespace Musoq.Evaluator.Tests;

[TestClass]
[DoNotParallelize]
public sealed class ObservationSampleTests
{
    [TestMethod]
    public void GeneratedObservationPlansAndCodeMatch()
    {
        string[] names =
        [
            "A01_DecimalAll",
            "A02_DecimalAll",
            "A03_DecimalAll",
            "A03_DoubleAll",
            "A06_DoubleAll",
            "A08_DecimalAll",
            "A08_DecimalPositive",
            "A08_DoubleAll",
            "A12_DoubleAll",
        ];
        VerifyCollection(
            names.Select(name => "EP_P1_" + name + "Partitions"),
            "observations",
            "MUSOQ_OBSERVATION_PREVIEW",
            "p1"
        );
    }

    [TestMethod]
    public void GeneratedTextPlansAndCodeMatch()
    {
        var ids = ExecutionPlanScenarios
            .All.Where(s =>
                s.Id.StartsWith("EP_Text_Main_", StringComparison.Ordinal)
                || s.Id.StartsWith("EP_Text_Feature_", StringComparison.Ordinal)
                || s.Id.StartsWith("EP_Text_Project_", StringComparison.Ordinal)
                || s.Id.StartsWith("EP_Text_Full_", StringComparison.Ordinal)
            )
            .Select(s => s.Id)
            .ToArray();
        Assert.HasCount(28, ids);
        VerifyCollection(ids, "text", "MUSOQ_TEXT_PREVIEW", "txt");
    }

    [TestMethod]
    public void GeneratedBinaryPlansAndCodeMatch()
    {
        var ids = ExecutionPlanScenarios
            .All.Where(s => s.FixtureId == "binary-events" && s.Id != "EP_Binary_Scan")
            .Select(s => s.Id)
            .ToArray();
        Assert.HasCount(28, ids);
        VerifyCollection(ids, "binary", "MUSOQ_BINARY_PREVIEW", "b28");
    }

    [TestMethod]
    public void GeneratedSearchPlansAndCodeMatch()
    {
        var ids = ExecutionPlanScenarios.All.Where(s => s.FixtureId == "search-events").Select(s => s.Id).ToArray();
        Assert.HasCount(12, ids);
        VerifyCollection(ids, "search", "MUSOQ_SEARCH_PREVIEW", "s28");
    }

    private static void VerifyCollection(
        IEnumerable<string> scenarioIds,
        string collection,
        string previewVariable,
        string outputRoot
    )
    {
        var samples = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var id in scenarioIds)
        foreach (var mode in new[] { QueryInstrumentationMode.Disabled, QueryInstrumentationMode.Full })
        {
            var scenario = ScenarioCatalog.Get(id);
            var sample = BenchmarkSnapshotGenerator.ExecutionSample(scenario, mode).ReplaceLineEndings("\n");
            _ = BenchmarkSnapshotSections.Parse(sample);
            samples.Add($"{scenario.Id}_{mode}.cs", sample);
        }
        var manifest =
            string.Join(
                "\n",
                samples.Select(pair =>
                    Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(pair.Value))) + "  " + pair.Key
                )
            ) + "\n";
        samples.Add("manifest.sha256", manifest);
        var directory = Path.Combine(RepositoryPaths.FindRoot(), "src", "dotnet", "generated-code-samples", collection);
        if (Environment.GetEnvironmentVariable(previewVariable) == "1")
        {
            var output = Path.Combine(RepositoryPaths.FindRoot(), ".artifacts", outputRoot, collection);
            Directory.CreateDirectory(output);
            foreach (var pair in samples)
                File.WriteAllText(Path.Combine(output, pair.Key), pair.Value);
            return;
        }
        CollectionAssert.AreEquivalent(
            samples.Keys.ToArray(),
            Directory.GetFiles(directory).Select(Path.GetFileName).ToArray()
        );
        foreach (var pair in samples)
            Assert.AreEqual(
                pair.Value,
                File.ReadAllText(Path.Combine(directory, pair.Key)).ReplaceLineEndings("\n"),
                pair.Key
            );
    }
}
