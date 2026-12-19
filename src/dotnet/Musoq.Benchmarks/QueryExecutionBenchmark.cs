using BenchmarkDotNet.Attributes;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Musoq.Benchmarks.Scenarios;
using Musoq.Converter;

namespace Musoq.Benchmarks;

[MemoryDiagnoser]
public class QueryExecutionBenchmark : DynamicQueryFixture
{
    [Benchmark]
    public long Execute()
    {
        long count = 0;
        var visitor = new ValueConsumer(Output);
        foreach (var row in ReadRows())
        {
            row.VisitColumns(ref visitor);
            count++;
        }
        return count;
    }
}

public class VectorizationBenchmark : QueryExecutionBenchmark
{
    public override IEnumerable<string> Scenarios => VectorizationScenarios.All.Select(scenario => scenario.Id);
}

public class ExecutionPlanBenchmark : QueryExecutionBenchmark
{
    public override IEnumerable<string> Scenarios => ExecutionPlanScenarios.All.Select(scenario => scenario.Id);
}

public class BasicQueryBenchmark : QueryExecutionBenchmark
{
    public override IEnumerable<string> Scenarios => BasicQueryScenarios.All.Select(scenario => scenario.Id);
}

public sealed class BenchmarkLogger : ILoggerResolver
{
    public static BenchmarkLogger Instance { get; } = new();

    public ILogger ResolveLogger() => NullLogger.Instance;

    public ILogger<T> ResolveLogger<T>() => NullLogger<T>.Instance;
}
