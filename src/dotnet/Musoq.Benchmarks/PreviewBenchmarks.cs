using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Engines;
using Musoq.Schema;

namespace Musoq.Benchmarks;

public abstract class PreviewBenchmark(int limit) : DynamicQueryFixture
{
    internal static IReadOnlyList<string> Workloads { get; } = ["BQ_Project", "BQ_Filter1", "B01_Scan"];

    public override IEnumerable<string> Scenarios => Workloads;

    [Benchmark]
    public long Execute() => Consume(ReadRows(), limit, Output);

    internal static long Consume(IEnumerable<IReadOnlyRow> rows, int limit, Consumer output)
    {
        var visitor = new ValueConsumer(output);
        long count = 0;
        foreach (var row in rows)
        {
            row.VisitColumns(ref visitor);
            if (++count == limit)
                break;
        }
        return count;
    }
}

[MemoryDiagnoser]
public class FirstRowBenchmark() : PreviewBenchmark(1) { }

[MemoryDiagnoser]
public class FirstHundredBenchmark() : PreviewBenchmark(100) { }
