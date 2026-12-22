using BenchmarkDotNet.Attributes;
using Musoq.Benchmarks.Scenarios;
using Musoq.Converter;
using Musoq.Evaluator;
using Musoq.Evaluator.Exceptions;
using Musoq.Runtime;
using Musoq.Runtime.Exceptions;

namespace Musoq.Benchmarks;

public class IntervalColdBenchmark : ColdCompilationBenchmark
{
    public override IEnumerable<string> Scenarios => ["EP_IntervalScalarReuse"];
}

public class IntervalWarmBenchmark : WarmCompilationBenchmark
{
    public override IEnumerable<string> Scenarios => ["EP_IntervalScalarReuse"];
}

[MemoryDiagnoser]
public class IntervalFailureBenchmark : CompilationCase
{
    private CompiledQuery _query = null!;
    public override IEnumerable<string> Scenarios => [ExecutionPlanScenarios.Malformed.Id];

    [GlobalSetup]
    public void Setup()
    {
        using var setupTiming = MeasuredProcess.TrackSetup();
        Prepare();
        _query = InstanceCreator.CompileForExecution(
            Scenario.Sql,
            "malformed",
            Provider,
            BenchmarkLogger.Instance,
            Options
        );
        if (Execute() != "MQ7021")
            throw new InvalidOperationException("Unexpected interval diagnostic.");
    }

    [Benchmark]
    public string Execute()
    {
        try
        {
            foreach (var row in _query.Run())
                _ = row.Count;
        }
        catch (Exception ex) when (ex.GetBaseException() is ReversedIntervalException)
        {
            return ((ReversedIntervalException)ex.GetBaseException()).ToDiagnostic().CodeString;
        }
        throw new InvalidOperationException("Expected a reversed interval.");
    }

    [GlobalCleanup]
    public void Cleanup() => _query.Dispose();
}
