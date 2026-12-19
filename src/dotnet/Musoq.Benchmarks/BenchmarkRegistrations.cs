namespace Musoq.Benchmarks;

public sealed record BenchmarkRegistration(
    Type Type,
    string Phase,
    string ResultApi,
    string? ScenarioId = null,
    Type? OutputType = null
);

public static class BenchmarkRegistrations
{
    public static IReadOnlyList<BenchmarkRegistration> All { get; } =
        Array.AsReadOnly(
            new BenchmarkRegistration[]
            {
                new(typeof(QueryExecutionBenchmark), "execution", "Table"),
                new(typeof(ColdCompilationBenchmark), "compilation-cold", "Table"),
                new(typeof(WarmCompilationBenchmark), "compilation-warm", "Table"),
                new(typeof(ArtifactLoadBenchmark), "artifact-load", "Table"),
                new(typeof(TypedProjectionBenchmark), "execution", "Typed", "B01_Scan", typeof(ProjectionOutput)),
                new(typeof(TypedGroupBenchmark), "execution", "Typed", "B14_Group", typeof(GroupOutput)),
                new(typeof(TypedWindowBenchmark), "execution", "Typed", "B16_RowsFrame", typeof(WindowOutput)),
            }
        );

    internal static BenchmarkRegistration Vectorization { get; } =
        new(typeof(VectorizationBenchmark), "execution", "Table");

    internal static BenchmarkRegistration[] IntervalControls { get; } =
    [
        new(typeof(IntervalColdBenchmark), "compilation-cold", "Table"),
        new(typeof(IntervalWarmBenchmark), "compilation-warm", "Table"),
        new(typeof(IntervalFailureBenchmark), "diagnostic", "Table"),
    ];

    internal static BenchmarkRegistration ExecutionPlans { get; } =
        new(typeof(ExecutionPlanBenchmark), "execution", "Table");

    internal static BenchmarkRegistration BasicQueries { get; } =
        new(typeof(BasicQueryBenchmark), "execution", "Table");
    internal static BenchmarkRegistration BasicStreaming { get; } =
        new(typeof(BasicStreamingBenchmark), "execution", "Stream");
    internal static BenchmarkRegistration BasicTyped { get; } =
        new(typeof(BasicTypedProjectionBenchmark), "execution", "Typed");

    public static BenchmarkRegistration For(Type type) =>
        type == ExecutionPlans.Type ? ExecutionPlans
        : type == BasicQueries.Type ? BasicQueries
        : type == BasicStreaming.Type ? BasicStreaming
        : type == BasicTyped.Type ? BasicTyped
        : type == Vectorization.Type ? Vectorization
        : IntervalControls.FirstOrDefault(item => item.Type == type) ?? All.Single(item => item.Type == type);

    public static string TypedScenario<T>() => All.Single(item => item.OutputType == typeof(T)).ScenarioId!;
}
