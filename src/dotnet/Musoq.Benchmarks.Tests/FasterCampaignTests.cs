using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Benchmarks.Scenarios;

namespace Musoq.Benchmarks.Tests;

[TestClass]
public sealed class FasterCampaignTests
{
    [TestMethod]
    public void Quick_selects_mixed_short_cases()
    {
        var cases = CampaignCases.Create(CampaignOptions.Parse(["--preset", "Quick"]), Path.GetTempPath());
        Assert.HasCount(14, cases);
        Assert.AreEqual(10, cases.Count(c => c.Definition.ScenarioId.StartsWith('X')));
        Assert.IsTrue(cases.All(c => c.Benchmark.Job.Run.IterationCount == 3));
        Assert.AreEqual(1, cases.Count(c => c.Definition.Phase == "first-row"));
        Assert.AreEqual(1, cases.Count(c => c.Definition.ResultApi == "Typed"));
        Assert.AreEqual(1, cases.Count(c => c.Definition.Phase == "compilation-warm"));
    }

    [TestMethod]
    public void Balanced_preserves_other_phases()
    {
        var cases = CampaignCases.Create(CampaignOptions.Parse(["--job", "Balanced"]), Path.GetTempPath());
        var official = CampaignCases.Create(new(Mode: "Official"), Path.GetTempPath());
        Assert.IsTrue(
            cases
                .Where(c => c.Definition.Phase == "execution")
                .All(c => c.Benchmark.Job.Run is { LaunchCount: 2, IterationCount: 15 })
        );
        static CaseDefinition[] Other(CampaignCase[] all) =>
            all.Select(c => c.Definition).Where(c => c.Phase != "execution").ToArray();
        Assert.IsTrue(CampaignComparison.SameCases(Other(official), Other(cases)));
    }

    [TestMethod]
    public void Selection_merges_explicit_and_runtime_even_for_unchanged_snapshots()
    {
        var defs = CampaignCases.Create(new(), Path.GetTempPath()).Select(c => c.Definition).ToArray();
        var diff = new BenchmarkSnapshotDiff(
            ScenarioCatalog.SuiteVersion,
            "baseline",
            CampaignTests.Manifest().Provenance.Source,
            true,
            [],
            []
        );
        var receipt = CampaignSelection.Select(
            diff,
            defs,
            ["src/dotnet/Musoq.Runtime/Helpers/WindowPartitionBuilder.cs", "other.cs"],
            [defs[0].Id]
        );
        CollectionAssert.Contains(receipt.CaseIds, "B16_RowsFrame-execution-Typed-Large");
        CollectionAssert.Contains(receipt.CaseIds, defs[0].Id);
        CollectionAssert.AreEqual(new[] { "other.cs" }, receipt.ReviewPaths);
    }

    [TestMethod]
    public void Selection_freezes_on_resume()
    {
        using var temp = new TemporaryDirectory();
        var manifest = CampaignTests.Manifest();
        var options = new CampaignOptions { SelectedIds = [manifest.Cases[0].Id] };
        var path = Path.Combine(temp.Path, "definition.json");
        ArtifactJson.Write(
            path,
            new RunManifest
            {
                Invocation = options,
                SuiteVersion = manifest.SuiteVersion,
                RunId = manifest.RunId,
                Provenance = manifest.Provenance,
                Cases = manifest.Cases,
            }
        );
        CollectionAssert.AreEqual(options.SelectedIds, CampaignOptions.Parse(["--resume", temp.Path]).SelectedIds);
    }

    [TestMethod]
    public void Shared_build_counted_once()
    {
        using var temp = new TemporaryDirectory();
        var manifest = CampaignTests.Manifest();
        var original = manifest.Cases[0];
        var store = new CampaignStore(
            temp.Path,
            new RunManifest
            {
                SuiteVersion = manifest.SuiteVersion,
                RunId = manifest.RunId,
                Provenance = manifest.Provenance,
                Cases = [original, original with { Id = "second" }],
            }
        );
        var first = CampaignTests.Success() with { CaseId = original.Id, Cost = new(new("batch", 20, 1), 1, 2, 3, 4) };
        store.Save(first);
        store.Save(first with { CaseId = "second" });
        store.Finish();
        var costs = ArtifactJson.Read<System.Text.Json.JsonElement>(Path.Combine(temp.Path, "costs.json"));
        Assert.AreEqual(20, costs.GetProperty("buildSeconds").GetDouble());
        Assert.AreEqual(1, costs.GetProperty("executables").GetInt32());
        Assert.IsTrue(CampaignInspection.Verify(temp.Path).Verified);
    }

    [TestMethod]
    public void Remaining_cases_in_current_batch_need_no_extra_build()
    {
        using var temp = new TemporaryDirectory();
        var original = CampaignTests.Manifest();
        var store = new CampaignStore(
            temp.Path,
            new RunManifest
            {
                SuiteVersion = original.SuiteVersion,
                RunId = original.RunId,
                Provenance = original.Provenance,
                Cases = [original.Cases[0], original.Cases[0] with { Id = "second" }],
            }
        )
        {
            ReadyCases = 1,
        };
        var attempt = CampaignTests.Success();
        store.Save(
            attempt with
            {
                FinishedUtc = attempt.StartedUtc.AddSeconds(12),
                Cost = new(new("batch", 20, 1), 1, 2, 3, 4),
            }
        );
        var costs = ArtifactJson.Read<System.Text.Json.JsonElement>(Path.Combine(temp.Path, "costs.json"));
        Assert.AreEqual(12d, costs.GetProperty("estimatedRemainingSeconds").GetDouble());
    }

    [TestMethod]
    [DataRow("AsOfJoinIndex.Builders", "B09_AsOf")]
    [DataRow("HashJoinBucket", "B07_EqualityJoin")]
    [DataRow("IntervalOperations.Values", "B34_FloatingInterval")]
    [DataRow("TableRowOrdering", "B01_Scan")]
    [DataRow("DenseGroupMap", "B14_Group")]
    [DataRow("CompiledQuery.Streaming", "B01_Scan")]
    public void Shared_helpers_cover_related_execution(string helper, string scenario)
    {
        var c = CampaignCases.Create(new(Filter: scenario + "-execution-Stream-Large"), Path.GetTempPath()).Single();
        Assert.IsTrue(CampaignSelection.Covers("src/dotnet/Musoq.Runtime/Helpers/" + helper + ".cs", c.Definition));
    }

    [TestMethod]
    public void ExactCountContractCoversSearchExecutionAtEverySize()
    {
        var cases = CampaignCases.CreateComplete(new CampaignOptions(), Path.GetTempPath());
        var covered = cases
            .Where(item =>
                CampaignSelection.Covers("src/dotnet/Musoq.Schema/DataSources/IExactCountSource.cs", item.Definition)
            )
            .ToArray();
        Assert.HasCount(12, covered);
        foreach (var group in covered.GroupBy(item => item.Definition.ScenarioId))
        {
            StringAssert.StartsWith(group.Key, "B35_Search");
            CollectionAssert.AreEquivalent(
                new[] { 1000, 10000, 100000 },
                group.Select(item => item.Definition.InputCount).ToArray()
            );
        }
    }

    [TestMethod]
    public void Empty_selection_never_expands()
    {
        Assert.Throws<ArgumentException>(() => CampaignCases.Create(new() { SelectedIds = [] }, Path.GetTempPath()));
    }

    [TestMethod]
    public void Cancelled_batch_does_not_create_attempt()
    {
        using var temp = new TemporaryDirectory();
        var store = new CampaignStore(temp.Path, CampaignTests.Manifest());
        var observer = new BenchmarkMeasurement(temp.Path, store, new CancellationToken(true));
        Assert.Throws<OperationCanceledException>(() =>
            observer.OnStartRunBenchmarksInType(typeof(QueryExecutionBenchmark), [])
        );
        Assert.IsFalse(Directory.Exists(Path.Combine(temp.Path, "attempts")));
    }

    [TestMethod]
    public void Official_rejects_local_profiles()
    {
        Assert.Throws<ArgumentException>(() =>
            CampaignOptions.Parse(["--mode", "Official", "--machine-profile", "test", "--preset", "Quick"])
        );
        Assert.Throws<ArgumentException>(() =>
            CampaignOptions.Parse(["--mode", "Official", "--machine-profile", "test", "--job", "Balanced"])
        );
    }
}
