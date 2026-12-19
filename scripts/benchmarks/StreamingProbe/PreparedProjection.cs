using Microsoft.Extensions.Logging;
using Musoq.Benchmarks;
using Musoq.Runtime;
using Musoq.Schema;
using Musoq.Schema.Optimization;

// Both measurements enumerate this same iterator. The reader path additionally
// owns run state, lazy acquisition, exception handling and cancellation.
internal sealed class PreparedProjection(ProjectionOutput[] input, ISchemaProvider provider)
    : ITypedRunnable<ProjectionOutput>
{
    public ISchemaProvider Provider { get; set; } = provider;
    public ILogger Logger { get; set; } = BenchmarkLogger.Instance.ResolveLogger();
    public IReadOnlyDictionary<
        string,
        IReadOnlyDictionary<string, string>
    > SourceRuntimeSettingsBySourceContextId { get; set; } =
        new Dictionary<string, IReadOnlyDictionary<string, string>>();
    public IReadOnlyDictionary<
        string,
        IReadOnlyList<SourceRuntimeSettingDescription>
    > SourceRuntimeSettingDescriptionsBySourceContextId { get; set; } =
        new Dictionary<string, IReadOnlyList<SourceRuntimeSettingDescription>>();
    public IReadOnlyDictionary<string, SourceExecutionPlan> SourceExecutionPlans { get; set; } =
        new Dictionary<string, SourceExecutionPlan>();

    public event QueryPhaseEventHandler PhaseChanged
    {
        add { }
        remove { }
    }
    public event DataSourceEventHandler DataSourceProgress
    {
        add { }
        remove { }
    }

    public IEnumerable<ProjectionOutput> Stream(QueryRunContext context) => Iterate();

    public IEnumerable<ProjectionOutput> Run(TypedQueryRunOptions options) => Iterate();

    public IEnumerable<ProjectionOutput> Run(CancellationToken token) => Iterate();

    public IEnumerable<ProjectionOutput> Iterate()
    {
        foreach (var row in input)
            yield return row;
    }
}
