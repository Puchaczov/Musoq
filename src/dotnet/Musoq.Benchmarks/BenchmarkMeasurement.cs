using System.Diagnostics;
using BenchmarkDotNet.Configs;
using BenchmarkDotNet.EventProcessors;
using BenchmarkDotNet.Exporters.Json;
using BenchmarkDotNet.Loggers;
using BenchmarkDotNet.Reports;
using BenchmarkDotNet.Running;
using BenchmarkDotNet.Toolchains.Results;

namespace Musoq.Benchmarks;

internal sealed class BenchmarkMeasurement(string root, CampaignStore store, CancellationToken cancellation)
    : EventProcessor
{
    internal const int BatchSize = 20;
    private readonly string batchId = Guid.NewGuid().ToString("N");
    private readonly Stopwatch build = new();
    private int executables;
    private bool buildFailed;
    private AttemptStart? active;
    private DateTimeOffset started;
    private int finalized;

    internal static void Run(string root, CampaignStore store, CampaignCase[] batch, CancellationToken cancellation)
    {
        var observer = new BenchmarkMeasurement(root, store, cancellation);
        var previousDirectory = Environment.CurrentDirectory;
        var previousMetadata = Environment.GetEnvironmentVariable(MeasuredProcess.OutputVariable);
        try
        {
            Environment.CurrentDirectory = Path.Combine(root, "src", "dotnet", "Musoq.Benchmarks");
            var directory = Path.Combine(
                Path.GetDirectoryName(batch[0].Benchmark.Config.ArtifactsPath)!,
                observer.batchId
            );
            var runs = batch
                .Select(item => new BenchmarkRunInfo(
                    [item.Benchmark],
                    item.Benchmark.Descriptor.Type,
                    ManualConfig
                        .Create(item.Benchmark.Config)
                        .WithArtifactsPath(directory)
                        .AddEventProcessor(observer)
                        .CreateImmutableConfig()
                ))
                .ToArray();
            store.ReadyCases = batch.Length;
            var summaries = BenchmarkRunner.Run(runs);
            if (observer.finalized != batch.Length)
                throw new InvalidDataException(
                    "Incomplete BenchmarkDotNet batch. "
                        + string.Join(" ", summaries.SelectMany(s => s.ValidationErrors).Select(e => e.Message))
                );
        }
        finally
        {
            store.ReadyCases = 0;
            Environment.SetEnvironmentVariable(MeasuredProcess.OutputVariable, previousMetadata);
            Environment.CurrentDirectory = previousDirectory;
        }
    }

    public override void OnStartBuildStage(IReadOnlyList<BuildPartition> partitions)
    {
        executables = store.Manifest.Provenance.Environment.InProcess ? 0 : partitions.Count;
        build.Start();
    }

    public override void OnBuildComplete(BuildPartition partition, BuildResult result)
    {
        if (!result.IsBuildSuccess)
            buildFailed = true;
    }

    public override void OnEndBuildStage()
    {
        build.Stop();
    }

    public override void OnStartRunBenchmarksInType(Type type, IReadOnlyList<BenchmarkCase> benchmarks)
    {
        cancellation.ThrowIfCancellationRequested();
        if (buildFailed)
            throw new InvalidDataException(
                "Benchmark executable build failed. Resume unfinished cases after fixing the build."
            );
        CampaignIntegrity.ValidateSource(root, store.Manifest);
        var id = CampaignCases.Describe(benchmarks.Single()).Id;
        Console.WriteLine($"[{store.Attempts.Count + 1}] {id}");
        active = store.Begin(id);
        Environment.SetEnvironmentVariable(MeasuredProcess.OutputVariable, store.RawDirectory(active));
        started = DateTimeOffset.UtcNow;
    }

    public override void OnEndRunBenchmarksInType(Type type, Summary summary)
    {
        var attempt = active ?? throw new InvalidDataException("Missing active benchmark attempt.");
        var report = summary.Reports.Single();
        var definition = store.Manifest.Cases.Single(item => item.Id == attempt.CaseId);
        if (CampaignCases.Describe(report.BenchmarkCase).Id != definition.Id)
            throw new InvalidDataException("Unexpected case in batch.");
        var directory = store.RawDirectory(attempt);
        var logger = new AccumulationLogger();
        JsonExporter.Full.ExportToLog(summary, logger);
        ArtifactJson.WriteText(Path.Combine(directory, type.FullName + "-report-full.json"), logger.GetLog());
        var reports = Directory
            .GetFiles(directory, "*.json")
            .Select(path => Path.GetRelativePath(store.DirectoryPath, path).Replace('\\', '/'))
            .Order(StringComparer.Ordinal)
            .ToArray();
        var measurement = Result(report, definition, directory, reports);
        CampaignIntegrity.ValidateSource(root, store.Manifest);
        store.ReadyCases--;
        store.Complete(attempt, measurement);
        finalized++;
        active = null;
    }

    private Measurement Result(BenchmarkReport report, CaseDefinition definition, string directory, string[] reports)
    {
        var finished = DateTimeOffset.UtcNow;
        if (
            !report.Success
            || report.ResultStatistics is not { } statistics
            || statistics.N == 0
            || !double.IsFinite(statistics.Mean)
            || statistics.Mean <= 0
        )
            return new(
                definition.Id,
                started,
                finished,
                "failed",
                "BenchmarkDotNet produced no successful samples. Inspect raw reports.",
                RawReports: reports
            );
        CampaignIntegrity.ValidateProcesses(directory, store.Manifest, definition);
        var memory = definition.Phase != "compilation-cold" && report.GcStats.TotalOperations > 0;
        var cost = CaseCost.Capture(report, directory, new BatchCost(batchId, build.Elapsed.TotalSeconds, executables));
        return new(
            definition.Id,
            started,
            finished,
            "complete",
            null,
            statistics.Mean,
            statistics.Median,
            statistics.StandardDeviation,
            Finite(statistics.ConfidenceInterval.Lower),
            Finite(statistics.ConfidenceInterval.Upper),
            statistics.N,
            memory ? report.GcStats.GetBytesAllocatedPerOperation(report.BenchmarkCase) : null,
            memory ? report.GcStats.Gen0Collections : null,
            memory ? report.GcStats.Gen1Collections : null,
            memory ? report.GcStats.Gen2Collections : null,
            memory ? report.GcStats.TotalOperations : null,
            reports,
            Cost: cost
        );
    }

    private static double? Finite(double value) => double.IsFinite(value) ? value : null;
}
