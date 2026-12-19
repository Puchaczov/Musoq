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
                new(typeof(QueryExecutionBenchmark), "execution", "Stream"),
                new(typeof(FirstRowBenchmark), "first-row", "Stream"),
                new(typeof(FirstHundredBenchmark), "first-100", "Stream"),
                new(typeof(ColdCompilationBenchmark), "compilation-cold", "Stream"),
                new(typeof(WarmCompilationBenchmark), "compilation-warm", "Stream"),
                new(typeof(ArtifactLoadBenchmark), "artifact-load", "Stream"),
                new(typeof(TypedProjectionBenchmark), "execution", "Typed", "B01_Scan", typeof(ProjectionOutput)),
                new(typeof(TypedGroupBenchmark), "execution", "Typed", "B14_Group", typeof(GroupOutput)),
                new(typeof(TypedWindowBenchmark), "execution", "Typed", "B16_RowsFrame", typeof(WindowOutput)),
            }
        );

    internal static BenchmarkRegistration[] AsyncQueries { get; } =
    [
        new(typeof(AsyncQueryBenchmark), "execution", "StreamAsync"),
        new(typeof(AsyncFirstRowBenchmark), "first-row", "StreamAsync"),
        new(typeof(AsyncFirstHundredBenchmark), "first-100", "StreamAsync"),
    ];

    internal static BenchmarkRegistration Vectorization { get; } =
        new(typeof(VectorizationBenchmark), "execution", "Stream");

    internal static BenchmarkRegistration[] IntervalControls { get; } =
    [
        new(typeof(IntervalColdBenchmark), "compilation-cold", "Stream"),
        new(typeof(IntervalWarmBenchmark), "compilation-warm", "Stream"),
        new(typeof(IntervalFailureBenchmark), "diagnostic", "Stream"),
    ];

    internal static BenchmarkRegistration ExecutionPlans { get; } =
        new(typeof(ExecutionPlanBenchmark), "execution", "Stream");

    internal static BenchmarkRegistration BasicQueries { get; } =
        new(typeof(BasicQueryBenchmark), "execution", "Stream");
    internal static BenchmarkRegistration BasicTyped { get; } =
        new(typeof(BasicTypedProjectionBenchmark), "execution", "Typed");

    public static BenchmarkRegistration For(Type type) =>
        type == ExecutionPlans.Type ? ExecutionPlans
        : type == BasicQueries.Type ? BasicQueries
        : type == BasicTyped.Type ? BasicTyped
        : type == Vectorization.Type ? Vectorization
        : AsyncQueries.FirstOrDefault(item => item.Type == type)
            ?? IntervalControls.FirstOrDefault(item => item.Type == type)
            ?? All.Single(item => item.Type == type);

    public static string TypedScenario<T>() => All.Single(item => item.OutputType == typeof(T)).ScenarioId!;
}
