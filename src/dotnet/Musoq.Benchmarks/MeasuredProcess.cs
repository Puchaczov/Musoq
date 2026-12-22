using System.Reflection;
using System.Runtime;
using System.Runtime.InteropServices;
using Musoq.Benchmarks.Scenarios;
using Musoq.Converter;

namespace Musoq.Benchmarks;

public sealed record MeasuredProcessStamp(
    int ProcessId,
    DateTimeOffset CapturedUtc,
    string Runtime,
    bool ServerGc,
    int EffectiveProcessors,
    string EngineInformationalVersion,
    string SuiteInformationalVersion,
    SourceStamp? Source = null,
    string ScenarioId = "",
    string Sql = "",
    int InputCount = 0
);

public static class MeasuredProcess
{
    public const string OutputVariable = "MUSOQ_BENCHMARK_PROCESS_METADATA";

    internal static IDisposable? TrackSetup() =>
        Environment.GetEnvironmentVariable(OutputVariable) is { Length: > 0 } directory
            ? new SetupTimer(directory)
            : null;

    private sealed class SetupTimer(string directory) : IDisposable
    {
        private readonly System.Diagnostics.Stopwatch clock = System.Diagnostics.Stopwatch.StartNew();

        public void Dispose() =>
            ArtifactJson.Write(Path.Combine(directory, $"setup-{Guid.NewGuid():N}.json"), clock.Elapsed.TotalSeconds);
    }

    public static void Record(Scenario scenario, int inputCount)
    {
        var directory = Environment.GetEnvironmentVariable(OutputVariable);
        if (string.IsNullOrEmpty(directory))
            return;
        var stamp = Capture() with { ScenarioId = scenario.Id, Sql = scenario.Sql, InputCount = inputCount };
        ArtifactJson.Write(
            Path.Combine(directory, $"measured-process-{stamp.ProcessId}-{Guid.NewGuid():N}.json"),
            stamp
        );
    }

    public static MeasuredProcessStamp Capture()
    {
        var root = ProvenanceCollector.RepositoryRoot();
        return new(
            Environment.ProcessId,
            DateTimeOffset.UtcNow,
            RuntimeInformation.FrameworkDescription,
            GCSettings.IsServerGC,
            Environment.ProcessorCount,
            InformationalVersion(typeof(InstanceCreator).Assembly),
            ScenarioCatalog.InformationalVersion,
            ProvenanceCollector.Source(root)
        );
    }

    private static string InformationalVersion(Assembly assembly) =>
        assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
        ?? assembly.GetName().Version!.ToString();
}
