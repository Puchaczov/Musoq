using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Engines;
using Musoq.Schema;

namespace Musoq.Benchmarks;

[MemoryDiagnoser]
public class AsyncQueryBenchmark : DynamicQueryFixture
{
    internal static IReadOnlyList<string> Workloads { get; } =
    [.. PreviewBenchmark.Workloads, "B14_Group", "B16_RowsFrame"];

    public override IEnumerable<string> Scenarios => Workloads;
    protected virtual int Limit => int.MaxValue;

    internal IAsyncEnumerable<IReadOnlyRow> ReadAsync() => Query.RunAsync();

    [Benchmark]
    public Task<long> Execute() => Consume(ReadAsync(), Limit, Output);

    internal static async Task<long> Consume(IAsyncEnumerable<IReadOnlyRow> rows, int limit, Consumer output)
    {
        var visitor = new ValueConsumer(output);
        long count = 0;
        await foreach (var row in rows.ConfigureAwait(false))
        {
            row.VisitColumns(ref visitor);
            if (++count == limit)
                break;
        }
        return count;
    }
}

public class AsyncFirstRowBenchmark : AsyncQueryBenchmark
{
    public override IEnumerable<string> Scenarios => PreviewBenchmark.Workloads;
    protected override int Limit => 1;
}

public class AsyncFirstHundredBenchmark : AsyncQueryBenchmark
{
    public override IEnumerable<string> Scenarios => PreviewBenchmark.Workloads;
    protected override int Limit => 100;
}
