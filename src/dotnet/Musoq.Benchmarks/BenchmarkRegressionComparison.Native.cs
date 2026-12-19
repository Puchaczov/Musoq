namespace Musoq.Benchmarks;

internal sealed record NativeComparisonInput(BenchmarkRunPair[] Runs);

internal sealed record NativeComparisonPair(
    int Pair,
    string BaselineSuite,
    ComparedRun Baseline,
    string CandidateSuite,
    ComparedRun Candidate,
    string? Incompatibility,
    NativeCaseComparison[] Cases
);

internal sealed record NativeCaseComparison(
    string? BaselineCaseId,
    string? CandidateCaseId,
    string Status,
    string? Reason,
    TimingComparison? Timing = null,
    AllocationComparison? Allocations = null,
    string? AllocationUnavailableReason = null
);

// This is an explicit bridge for the native full-read contract of the released 17.1.0 runner.
// Snapshot-based comparisons continue to require identical case definitions and suites.
internal static partial class BenchmarkRegressionComparison
{
    internal const string Release17 = "f1b3d965f4ddb19a5c0856472862481010363615";
    private const string LegacyConsumption =
        "Enumerate every row and consume typed projected values; dispose table results.";

    internal static NativeComparisonPair[] ReadNative(string inputPath)
    {
        var path = Path.GetFullPath(inputPath);
        var directory = Path.GetDirectoryName(path)!;
        var input = ArtifactJson.Read<NativeComparisonInput>(path);
        if (input.Runs is not { Length: > 0 })
            throw new ArgumentException("CompareNative requires at least one pair of run directories.");
        return input.Runs.Select((pair, index) => ReadNativePair(directory, pair, index + 1)).ToArray();
    }

    private static NativeComparisonPair ReadNativePair(string directory, BenchmarkRunPair pair, int index)
    {
        if (string.IsNullOrWhiteSpace(pair?.Baseline) || string.IsNullOrWhiteSpace(pair.Candidate))
            throw new ArgumentException("Each run pair requires baseline and candidate directories.");
        var before = ReadRun(Path.GetFullPath(pair.Baseline, directory));
        var after = ReadRun(Path.GetFullPath(pair.Candidate, directory));
        if (before.Reference.Error is not null || after.Reference.Error is not null)
            throw new InvalidDataException(
                $"Pair {index} failed verification. {before.Reference.Error ?? after.Reference.Error}"
            );
        var reason = NativeRunDifference(
            before.SuiteVersion!,
            before.Reference.Provenance!,
            after.SuiteVersion!,
            after.Reference.Provenance!
        );
        var results = new List<NativeCaseComparison>();
        var unmatched = new Dictionary<string, CaseDefinition>(after.Cases, StringComparer.Ordinal);
        foreach (var old in before.Cases.Values.OrderBy(item => item.Id, StringComparer.Ordinal))
        {
            var key = CandidateId(old);
            unmatched.Remove(key, out var current);
            var difference =
                reason
                ?? (
                    current == null
                        ? "No corresponding native full read in the candidate run."
                        : NativeWorkloadDifference(old, current)
                );
            if (difference is not null)
            {
                results.Add(new(old.Id, current?.Id, "unavailable", difference));
                continue;
            }

            var measurement = CompareNativeMeasurements(before.Measurements[old.Id], after.Measurements[key], index);
            results.Add(
                new(
                    old.Id,
                    key,
                    measurement.Status,
                    measurement.Reason,
                    measurement.Timing,
                    measurement.Allocations,
                    measurement.AllocationUnavailableReason
                )
            );
        }
        foreach (var current in unmatched.Values.OrderBy(item => item.Id, StringComparer.Ordinal))
        {
            var detail =
                current.Phase == "execution" && current.ResultApi is "Stream" or "Typed"
                    ? "No corresponding native full read in the baseline run."
                    : "Only synchronous full reads have historical comparisons.";
            results.Add(new(null, current.Id, "unavailable", reason ?? detail));
        }
        return new(
            index,
            before.SuiteVersion!,
            before.Reference,
            after.SuiteVersion!,
            after.Reference,
            reason,
            results.ToArray()
        );
    }

    internal static ComparedBenchmarkCase CompareNativeMeasurements(Measurement before, Measurement after, int pair)
    {
        var result = CompareMeasurements(before, after, "execution", pair);
        if (result.Allocations is null || (!SuspiciousZero(before) && !SuspiciousZero(after)))
            return result;

        // Preserve the receipt. A rounded zero alongside GC activity needs an independent check.
        var side = (SuspiciousZero(before), SuspiciousZero(after)) switch
        {
            (true, true) => "Both runs",
            (true, false) => "The baseline",
            _ => "The candidate",
        };
        return result with
        {
            Allocations = null,
            AllocationUnavailableReason =
                $"{side} recorded zero bytes per operation with GC activity. Repeat or check process-wide allocations.",
        };

        static bool SuspiciousZero(Measurement measurement) =>
            measurement.AllocatedBytesPerOperation == 0
            && (measurement.Gen0Collections > 0 || measurement.Gen1Collections > 0 || measurement.Gen2Collections > 0);
    }

    internal static string? NativeRunDifference(
        string oldSuite,
        RunProvenance before,
        string newSuite,
        RunProvenance after
    )
    {
        if (
            oldSuite != "engine-v3"
            || newSuite != "engine-v4"
            || before.Build.EngineVersion != "17.1.0"
            || before.Source.Commit != Release17
            || !after.Build.EngineVersion.StartsWith("18.", StringComparison.Ordinal)
        )
            return "Expected released 17.1.0 on engine-v3 and an 18.x build on engine-v4.";
        if (!NativeSourceMatches(before) || !NativeSourceMatches(after))
            return "Clean sources and matching engine and suite build revisions are required.";
        if (
            before.Environment.InProcess
            || after.Environment.InProcess
            || before.Environment.Job == "Dry"
            || after.Environment.Job == "Dry"
        )
            return "In-process and Dry runs have no comparable performance evidence.";
        return CampaignComparison.SameMeasurementEnvironment(before, after)
            ? null
            : "Measurement hardware, runtime, SDK, GC, workers, BenchmarkDotNet or job settings differ.";
    }

    private static bool NativeSourceMatches(RunProvenance run) =>
        !run.Source.Dirty
        && run.Source.Commit is { Length: 40 } commit
        && commit.All(char.IsAsciiHexDigit)
        && run.Build.SuiteRevision == run.Source.Commit
        && run.Build.EngineInformationalVersion == run.Build.EngineVersion + "+" + commit
        && BuildIdentifiesSource(run);

    private static string CandidateId(CaseDefinition old) =>
        old.Phase == "execution" && old.ResultApi == "Table" ? $"{old.ScenarioId}-execution-Stream-{old.Size}" : old.Id;

    internal static string? NativeWorkloadDifference(CaseDefinition old, CaseDefinition current)
    {
        if (old.Phase != "execution" || current.Phase != "execution" || old.ResultApi is not ("Table" or "Typed"))
            return "Only synchronous full reads have historical comparisons.";
        var typed = old.ResultApi == "Typed";
        var api = typed ? "Typed" : "Stream";
        var expectedConsumption = typed
            ? "Read each typed row once and consume the complete projected value."
            : "Read each row once and consume every projected column.";
        if (
            old.Id != $"{old.ScenarioId}-execution-{old.ResultApi}-{old.Size}"
            || current.Id != CandidateId(old)
            || current.ResultApi != api
            || old.Consumption != LegacyConsumption
            || current.Consumption != expectedConsumption
        )
            return "Unexpected case identity, native API or consumption contract.";
        var mapped = old with { Id = current.Id, ResultApi = api, Consumption = expectedConsumption };
        return CampaignComparison.WorkloadDifference(mapped, current);
    }
}
