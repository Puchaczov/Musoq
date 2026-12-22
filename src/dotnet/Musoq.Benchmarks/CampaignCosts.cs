using BenchmarkDotNet.Engines;
using BenchmarkDotNet.Reports;

namespace Musoq.Benchmarks;

public sealed record BatchCost(string Id, double Seconds, int Executables);

public sealed record CaseCost(
    BatchCost Batch,
    double SetupSeconds,
    double PilotSeconds,
    double WarmupSeconds,
    double ActualSeconds
)
{
    internal static CaseCost Capture(BenchmarkReport report, string directory, BatchCost batch)
    {
        double Seconds(IterationStage stage) =>
            report
                .AllMeasurements.Where(m => m.IterationMode == IterationMode.Workload && m.IterationStage == stage)
                .Sum(m => m.Nanoseconds) / 1e9;
        var setup = Directory.GetFiles(directory, "setup-*.json").Sum(ArtifactJson.Read<double>);
        return new(
            batch,
            setup,
            Seconds(IterationStage.Pilot),
            Seconds(IterationStage.Warmup),
            Seconds(IterationStage.Actual)
        );
    }
}

internal static class CampaignCosts
{
    internal static double Wall(Measurement m) => (m.FinishedUtc - m.StartedUtc).TotalSeconds;

    internal static void Report(CampaignStore store)
    {
        var items = store.Attempts.Where(m => m.Cost != null).ToArray();
        if (items.Length == 0)
            return;
        var batches = items.Select(m => m.Cost!.Batch).DistinctBy(b => b.Id).ToArray();
        var elapsed = ((store.Manifest.FinishedUtc ?? DateTimeOffset.UtcNow) - store.Manifest.StartedUtc).TotalSeconds;
        var remaining = store.Manifest.Cases.Length - store.Attempts.Count(a => a.Status == "complete");
        var estimate =
            remaining * items.Average(Wall)
            + Math.Ceiling((double)(remaining - store.ReadyCases) / BenchmarkMeasurement.BatchSize)
                * batches.Average(b => b.Seconds);
        var report = new
        {
            elapsedSeconds = elapsed,
            estimatedRemainingSeconds = estimate,
            estimatedCompletionUtc = remaining == 0
                ? store.Manifest.FinishedUtc
                : DateTimeOffset.UtcNow.AddSeconds(estimate),
            buildSeconds = batches.Sum(b => b.Seconds),
            executables = batches.Sum(b => b.Executables),
            cases = items
                .OrderByDescending(Wall)
                .Select(m => new
                {
                    m.CaseId,
                    wallSeconds = Wall(m),
                    m.Cost!.SetupSeconds,
                    m.Cost.PilotSeconds,
                    m.Cost.WarmupSeconds,
                    m.Cost.ActualSeconds,
                    otherSeconds = Wall(m)
                        - m.Cost.SetupSeconds
                        - m.Cost.PilotSeconds
                        - m.Cost.WarmupSeconds
                        - m.Cost.ActualSeconds,
                }),
        };
        ArtifactJson.Write(Path.Combine(store.DirectoryPath, "costs.json"), report);
    }

    internal static object Estimate(CampaignOptions options)
    {
        var directory = options.RunDirectory!;
        if (!CampaignInspection.Verify(directory).Verified)
            throw new InvalidDataException("A verified campaign is required.");
        var manifest = CampaignStore.Definition(directory);
        var current = ProvenanceCollector.Collect(ProvenanceCollector.RepositoryRoot(), options);
        if (
            manifest.SuiteVersion != Musoq.Benchmarks.Scenarios.ScenarioCatalog.SuiteVersion
            || !CampaignComparison.SameMeasurementEnvironment(manifest.Provenance, current)
        )
            throw new ArgumentException("Select the same suite, machine, environment and job as the reference.");
        var measurements = ArtifactJson.Read<Measurement[]>(Path.Combine(directory, "measurements.json"));
        var durations = measurements.ToDictionary(m => m.CaseId, Wall);
        var batches = measurements
            .Where(m => m.Cost != null)
            .Select(m => m.Cost!.Batch)
            .DistinctBy(b => b.Id)
            .ToArray();
        var selected = CampaignCases.Create(options, Path.GetTempPath());
        if (selected.Length == 0)
            throw new ArgumentException("Empty estimate selection.");
        var missing = new List<string>();
        var modeled = new List<string>();
        double total = 0;
        foreach (var item in selected)
        {
            var c = item.Definition;
            var exact = manifest.Cases.FirstOrDefault(x => CampaignComparison.SameCase(x, c));
            if (exact != null)
            {
                total += durations[exact.Id];
                continue;
            }
            var group = manifest
                .Cases.Where(x =>
                    x.Size == c.Size
                    && x.Phase == c.Phase
                    && x.ResultApi == c.ResultApi
                    && x.JobSettings == c.JobSettings
                )
                .Select(x => durations[x.Id])
                .Order()
                .ToArray();
            if (group.Length == 0)
            {
                missing.Add(c.Id);
                continue;
            }
            modeled.Add(c.Id);
            total += group[group.Length / 2];
        }
        if (batches.Length > 0)
            total +=
                Math.Ceiling((double)selected.Length / (options.InProcess ? 1 : BenchmarkMeasurement.BatchSize))
                * batches.Average(b => b.Seconds);
        return new
        {
            manifest.RunId,
            count = selected.Length,
            estimatedSeconds = missing.Count == 0 ? (double?)total : null,
            modeled,
            missing,
            legacyBuildIncluded = batches.Length == 0,
        };
    }
}
