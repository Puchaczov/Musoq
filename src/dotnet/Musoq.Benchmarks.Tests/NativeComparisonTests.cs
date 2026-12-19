using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Musoq.Benchmarks.Tests;

[TestClass]
public sealed class NativeComparisonTests
{
    private static CaseDefinition Historical =>
        CampaignTests.Manifest().Cases[0] with
        {
            Id = "B01_Scan-execution-Table-Small",
            Consumption = "Enumerate every row and consume typed projected values; dispose table results.",
        };

    private static CaseDefinition Current =>
        Historical with
        {
            Id = "B01_Scan-execution-Stream-Small",
            ResultApi = "Stream",
            Consumption = "Read each row once and consume every projected column.",
        };

    [TestMethod]
    public void NativeMappingOnlyBridgesTheTwoFullConsumptionContracts()
    {
        Assert.IsNotNull(CampaignComparison.WorkloadDifference(Historical, Current));
        Assert.IsNull(BenchmarkRegressionComparison.NativeWorkloadDifference(Historical, Current));
        var typed = Historical with { Id = "B01_Scan-execution-Typed-Small", ResultApi = "Typed" };
        Assert.IsNull(
            BenchmarkRegressionComparison.NativeWorkloadDifference(
                typed,
                typed with
                {
                    Consumption = "Read each typed row once and consume the complete projected value.",
                }
            )
        );
        Assert.IsNotNull(BenchmarkRegressionComparison.NativeWorkloadDifference(typed, Current));
        Assert.IsNotNull(
            BenchmarkRegressionComparison.NativeWorkloadDifference(Historical with { Consumption = "Count" }, Current)
        );
        foreach (
            var changed in new[]
            {
                Current with
                {
                    Sql = "select different",
                },
                Current with
                {
                    InputCount = 8,
                },
                Current with
                {
                    InputUnit = "elements",
                },
                Current with
                {
                    ScenarioId = "B01_Wide",
                },
                Current with
                {
                    Phase = "first-row",
                },
                Current with
                {
                    Phase = "first-100",
                },
                Current with
                {
                    ResultApi = "StreamAsync",
                },
                Current with
                {
                    Consumption = "Count",
                },
                Current with
                {
                    Distribution = "shuffled",
                },
                Current with
                {
                    Arguments = new() { ["workers"] = "1" },
                },
                Current with
                {
                    JobSettings = "different",
                },
            }
        )
            Assert.IsNotNull(BenchmarkRegressionComparison.NativeWorkloadDifference(Historical, changed));
    }

    [TestMethod]
    public void NativeComparisonRequiresTheCorrectBuildAndMatchingMeasuredEnvironment()
    {
        var before = Provenance("17.1.0", BenchmarkRegressionComparison.Release17);
        var after = Provenance("18.0.0-alpha.1", new string('b', 40));
        Assert.IsNull(Difference(after));
        Assert.IsNotNull(BenchmarkRegressionComparison.NativeRunDifference("engine-v3", before, "engine-v3", after));
        Assert.IsNotNull(BenchmarkRegressionComparison.NativeRunDifference("engine-v3", after, "engine-v4", before));
        foreach (
            var changed in new[]
            {
                after with
                {
                    Source = after.Source with { Dirty = true },
                },
                after with
                {
                    Build = after.Build with { SuiteRevision = "different" },
                },
                after with
                {
                    Build = after.Build with { EngineInformationalVersion = "different" },
                },
                after with
                {
                    Build = after.Build with { EngineVersion = "18.1.0" },
                },
                after with
                {
                    Hardware = after.Hardware with { CpuModel = "different" },
                },
                after with
                {
                    Environment = after.Environment with { InProcess = true },
                },
                after with
                {
                    Environment = after.Environment with { Job = "Dry" },
                },
                after with
                {
                    Environment = after.Environment with { MaxDegreeOfParallelism = 1 },
                },
                after with
                {
                    Environment = after.Environment with { ServerGc = false },
                },
                after with
                {
                    Environment = after.Environment with { Sdk = "different" },
                },
            }
        )
            Assert.IsNotNull(Difference(changed));

        string? Difference(RunProvenance candidate) =>
            BenchmarkRegressionComparison.NativeRunDifference("engine-v3", before, "engine-v4", candidate);
    }

    [TestMethod]
    public void MissingEvidenceIsRejectedBeforeComparison()
    {
        using var temp = new TemporaryDirectory();
        var input = Path.Combine(temp.Path, "native.json");
        ArtifactJson.Write(input, new NativeComparisonInput([new("missing", "candidate")]));
        Assert.Throws<InvalidDataException>(() => BenchmarkRegressionComparison.ReadNative(input));
    }

    [TestMethod]
    public void VerifiedCampaignsPreserveUnmatchedCasesAndWithholdUnsupportedMeasurements()
    {
        using var temp = new TemporaryDirectory();
        var input = Path.Combine(temp.Path, "pairs.json");
        var old = Provenance("17.1.0", BenchmarkRegressionComparison.Release17);
        var current = Provenance("18.0.0-alpha.1", new string('b', 40));
        var typed = Historical with { Id = "B01_Scan-execution-Typed-Small", ResultApi = "Typed" };
        var preview = Current with { Id = "B01_Scan-first-row-Stream-Small", Phase = "first-row" };
        var asyncCase = Current with { Id = "B01_Scan-execution-StreamAsync-Small", ResultApi = "StreamAsync" };
        Save("before", "engine-v3", old, Historical, typed);
        Save("after", "engine-v4", current, Current, preview, asyncCase);
        ArtifactJson.Write(input, new NativeComparisonInput([new("before", "after")]));

        var pair = BenchmarkRegressionComparison.ReadNative(input).Single();
        Assert.IsNull(pair.Incompatibility);
        Assert.HasCount(4, pair.Cases);
        var mapped = pair.Cases.Single(item => item.BaselineCaseId == Historical.Id);
        Assert.AreEqual(Current.Id, mapped.CandidateCaseId);
        StringAssert.Contains(mapped.Reason!, "native timing");
        Assert.IsNull(pair.Cases.Single(item => item.BaselineCaseId == typed.Id).CandidateCaseId);
        foreach (var id in new[] { preview.Id, asyncCase.Id })
        {
            var result = pair.Cases.Single(item => item.CandidateCaseId == id);
            Assert.IsNull(result.BaselineCaseId);
            StringAssert.Contains(result.Reason!, "synchronous full reads");
        }
        Assert.IsTrue(
            pair.Cases.All(item => item.Status == "unavailable" && item.Timing is null && item.Allocations is null)
        );

        File.WriteAllText(Path.Combine(temp.Path, "after", "measurements.json"), "[]");
        Assert.Throws<InvalidDataException>(() => BenchmarkRegressionComparison.ReadNative(input));

        void Save(string directory, string suite, RunProvenance provenance, params CaseDefinition[] cases)
        {
            var manifest = new RunManifest
            {
                RunId = directory,
                SuiteVersion = suite,
                Provenance = provenance,
                Cases = cases,
            };
            var store = new CampaignStore(Path.Combine(temp.Path, directory), manifest);
            foreach (var item in cases)
                store.Save(CampaignTests.Success() with { CaseId = item.Id });
            store.Finish();
        }
    }

    [TestMethod]
    public void ZeroBytesWithGcActivityPreservesTimingAndWithholdsTheAllocationDelta()
    {
        var zero = CampaignTests.Success() with
        {
            AllocatedBytesPerOperation = 0,
            Gen0Collections = 0,
            RawReports = ["raw/benchmark-report-full.json", "raw/measured-process-fixture.json"],
        };
        var measured = zero with { AllocatedBytesPerOperation = 1024, Gen0Collections = 1 };
        var suspect = zero with { Gen0Collections = 28 };
        Assert.IsNotNull(BenchmarkRegressionComparison.CompareNativeMeasurements(zero, measured, 1).Allocations);
        foreach (var (before, after) in new[] { (suspect, measured), (measured, suspect), (suspect, suspect) })
        {
            var result = BenchmarkRegressionComparison.CompareNativeMeasurements(before, after, 1);
            Assert.AreEqual("comparable", result.Status);
            Assert.IsNotNull(result.Timing);
            Assert.IsNull(result.Allocations);
            StringAssert.Contains(result.AllocationUnavailableReason!, "GC activity");
        }
    }

    private static RunProvenance Provenance(string version, string commit)
    {
        var stamp = CampaignTests.Manifest().Provenance;
        return stamp with
        {
            Source = stamp.Source with { Commit = commit },
            Build = new(version, commit, version + "+" + commit, version + "+" + commit),
            Environment = stamp.Environment with { Job = "Short" },
        };
    }
}
