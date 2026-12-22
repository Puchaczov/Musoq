using System.Text.RegularExpressions;
using BenchmarkDotNet.Configs;
using BenchmarkDotNet.Engines;
using BenchmarkDotNet.Exporters.Json;
using BenchmarkDotNet.Jobs;
using BenchmarkDotNet.Running;
using BenchmarkDotNet.Toolchains.InProcess.Emit;
using Musoq.Benchmarks.Scenarios;

namespace Musoq.Benchmarks;

public sealed record CampaignCase(CaseDefinition Definition, BenchmarkCase Benchmark);

public static class CampaignCases
{
    private static readonly object EnumerationSync = new();
    public static IReadOnlyList<Type> Types => BenchmarkRegistrations.All.Select(item => item.Type).ToArray();

    public static CampaignCase[] Create(CampaignOptions options, string workingDirectory)
    {
        var complete = CreateComplete(options, workingDirectory);
        var canonical = options.Size is null
            ? complete
            : CreateComplete(options with { Size = null }, workingDirectory);
        var catalog = CaseLifecycleCatalog.Load(canonical.Select(item => item.Definition.Id));
        return Select(complete, options, catalog);
    }

    public static CampaignCase[] Select(
        CampaignCase[] complete,
        CampaignOptions options,
        CaseCatalogSnapshot catalog
    ) =>
        CampaignSelection
            .Resolve(complete, options, catalog)
            .Where(item =>
                (options.IncludeRetired || catalog.Retirement(item.Definition.Id) is null)
                && (
                    Matches(item.Definition.Id, options.Filter)
                    || Matches(item.Benchmark.Descriptor.Type.Name, options.Filter)
                )
            )
            .ToArray();

    public static CampaignCase[] CreateComplete(CampaignOptions options, string workingDirectory)
    {
        lock (EnumerationSync)
            return CreateWithSizeSelection(options, workingDirectory);
    }

    private static CampaignCase[] CreateWithSizeSelection(CampaignOptions options, string workingDirectory)
    {
        var previous = Environment.GetEnvironmentVariable(BenchmarkSizes.SelectionVariable);
        try
        {
            Environment.SetEnvironmentVariable(
                BenchmarkSizes.SelectionVariable,
                options.Size?.ToString(System.Globalization.CultureInfo.InvariantCulture)
            );
            return CreateSelected(options, workingDirectory);
        }
        finally
        {
            Environment.SetEnvironmentVariable(BenchmarkSizes.SelectionVariable, previous);
        }
    }

    private static CampaignCase[] CreateSelected(CampaignOptions options, string workingDirectory)
    {
        var cases = new List<CampaignCase>();
        var types = Types;
        if (
            !options.Official
            && options.Filter.StartsWith(BasicQueryScenarios.Prefix, StringComparison.OrdinalIgnoreCase)
        )
            types = [.. types, BenchmarkRegistrations.BasicQueries.Type, BenchmarkRegistrations.BasicTyped.Type];
        if (
            !options.Official
            && options.Filter.StartsWith(VectorizationScenarios.Prefix, StringComparison.OrdinalIgnoreCase)
        )
            types = [.. types, BenchmarkRegistrations.Vectorization.Type];
        if (
            !options.Official
            && options.Filter.StartsWith(ExecutionPlanScenarios.Prefix, StringComparison.OrdinalIgnoreCase)
        )
            types =
            [
                .. types,
                BenchmarkRegistrations.ExecutionPlans.Type,
                .. BenchmarkRegistrations.IntervalControls.Select(r => r.Type),
            ];
        if (!options.Official && options.Filter.Contains("Async", StringComparison.OrdinalIgnoreCase))
            types = [.. types, .. BenchmarkRegistrations.AsyncQueries.Select(r => r.Type)];
        foreach (var type in types)
        {
            var job = CreateJob(options, type);
            var config = ManualConfig
                .Create(DefaultConfig.Instance)
                .AddJob(job)
                .AddExporter(JsonExporter.Full)
                .WithArtifactsPath(workingDirectory);
            using var run = BenchmarkConverter.TypeToBenchmarks(type, config);
            foreach (var item in run.BenchmarksCases)
            {
                var definition = Describe(item) with { JobSettings = job.DisplayInfo };
                var caseConfig = ManualConfig
                    .Create(item.Config)
                    .WithArtifactsPath(Path.Combine(workingDirectory, definition.Id))
                    .CreateImmutableConfig();
                cases.Add(
                    new CampaignCase(
                        definition,
                        BenchmarkCase.Create(item.Descriptor, job, item.Parameters, caseConfig)
                    )
                );
            }
        }
        if (cases.GroupBy(item => item.Definition.Id).Any(group => group.Count() != 1))
            throw new InvalidOperationException("Duplicate benchmark case registrations.");
        return cases.OrderBy(item => item.Definition.Id, StringComparer.Ordinal).ToArray();
    }

    public static bool Matches(string value, string pattern) =>
        Regex.IsMatch(
            value,
            "^"
                + Regex
                    .Escape(pattern)
                    .Replace("\\*", ".*", StringComparison.Ordinal)
                    .Replace("\\?", ".", StringComparison.Ordinal)
                + "$",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
            TimeSpan.FromSeconds(1)
        );

    public static CaseDefinition Describe(BenchmarkCase item)
    {
        var type = item.Descriptor.Type;
        var parameter = item.Parameters.Items.FirstOrDefault(value => value.Name == "ScenarioId");
        var registration = BenchmarkRegistrations.For(type);
        var id =
            parameter?.Value.ToString()
            ?? registration.ScenarioId
            ?? throw new InvalidOperationException($"No scenario for {type.Name}.");
        var scenario = ScenarioCatalog.Get(id);
        var size =
            item.Parameters.Items.FirstOrDefault(value => value.Name == "Size")?.Value.ToString() ?? "ContractFixture";
        var phase = registration.Phase;
        var api = registration.ResultApi;
        var count = phase switch
        {
            "execution" or "first-row" or "first-100" => BenchmarkSizes.Count(size),
            _ => FixtureData.TestSize,
        };
        var key = $"{scenario.Id}-{phase}-{api}-{size}";
        var consumption = phase switch
        {
            "first-row" => "Open, consume every column of at most one row, and dispose the reader.",
            "first-100" => "Open, consume every column of up to 100 rows, and dispose the reader.",
            "execution" when api == "StreamAsync" => "Await each row once and consume every projected column.",
            "execution" when api == "Stream" => "Read each row once and consume every projected column.",
            "execution" => "Read each typed row once and consume the complete projected value.",
            "diagnostic" => "Execute through the first reversed interval and construct its structured diagnostic.",
            "artifact-load" => "Load a prepared in-memory artifact and dispose the executable; no Run.",
            _ =>
                "Compile and dispose an executable; no Run; provider and inputs prepared outside measurement. Warm means warmed process, not guaranteed cache hit.",
        };
        var arguments = ExecutionSettings.Arguments(scenario, count);
        if (api == "StreamAsync")
        {
            // All selected fixtures supply FixtureRows through the synchronous chunk contract.
            arguments.Add("sourceRead", "synchronous-fallback");
            if (phase != "execution")
                consumption += " Await enumeration and disposal.";
        }
        if (phase is "first-row" or "first-100")
        {
            var limit = phase == "first-row" ? 1 : 100;
            var available = id == "BQ_Filter1" ? 1 + (count - 1) / 100 : count;
            arguments.Add("rowLimit", limit.ToString(System.Globalization.CultureInfo.InvariantCulture));
            arguments.Add(
                "expectedRows",
                Math.Min(limit, available).ToString(System.Globalization.CultureInfo.InvariantCulture)
            );
        }

        return new CaseDefinition(
            key,
            scenario.Id,
            scenario.Category,
            phase,
            api,
            size,
            count,
            scenario.Sql,
            scenario.Specification,
            consumption,
            Distribution: FixtureCatalog.GetDistribution(scenario),
            InputUnit: scenario.InputUnit,
            Arguments: arguments
        );
    }

    private static Job CreateJob(CampaignOptions options, Type type)
    {
        Job job;
        if (type == typeof(ColdCompilationBenchmark) || type == typeof(IntervalColdBenchmark))
        {
            var launches = options.Job switch
            {
                "Default" => 8,
                "Short" => 3,
                _ => 1,
            };
            if (options.Official || options.Job == "Balanced")
                launches = 8;
            job = Job
                .Dry.WithStrategy(RunStrategy.ColdStart)
                .WithLaunchCount(launches)
                .WithWarmupCount(0)
                .WithIterationCount(1)
                .WithInvocationCount(1)
                .WithUnrollFactor(1)
                .WithId("FirstCompilation");
        }
        else if (options.Job == "Balanced" && BenchmarkRegistrations.For(type).Phase == "execution")
            job = Job.Default.WithLaunchCount(2).WithIterationCount(15).WithId("BalancedExecution");
        else if (options.Official || options.Job == "Balanced")
            job = Job.Default.WithLaunchCount(2).WithId("OfficialThroughput");
        else
            job = options.Job switch
            {
                "Dry" => Job.Dry,
                "Short" => Job.ShortRun,
                _ => Job.Default,
            };
        job = job.WithGcServer(true).WithGcConcurrent(true);
        if (options.InProcess)
            job = job.WithToolchain(InProcessEmitToolchain.Instance);
        return job;
    }
}
