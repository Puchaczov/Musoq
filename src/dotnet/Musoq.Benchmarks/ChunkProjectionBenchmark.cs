using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Configs;
using BenchmarkDotNet.Exporters.Json;
using BenchmarkDotNet.Jobs;
using BenchmarkDotNet.Running;
using Musoq.Evaluator.Helpers;
using Perfolizer.Horology;

namespace Musoq.Benchmarks;

[MemoryDiagnoser]
public class ChunkProjectionBenchmark
{
    private IReadOnlyList<int>[] _chunks = [];

    [Params(32, 64)]
    public int ChunkSize { get; set; }

    [Params(2_048, 4_096, 8_192)]
    public int RowCount { get; set; }

    internal static int Run(Job job)
    {
        var config = ManualConfig
            .Create(DefaultConfig.Instance)
            .AddJob(job)
            .AddExporter(JsonExporter.Full)
            .WithArtifactsPath(
                Path.Combine(ProvenanceCollector.RepositoryRoot(), ".artifacts", "chunk-projection", "bdn")
            );
        var summary = BenchmarkRunner.Run<ChunkProjectionBenchmark>(config);
        return summary.Reports.Length == 0 || summary.Reports.Any(report => report.ResultStatistics is null) ? 1 : 0;
    }

    internal static Job ShortJob =>
        Job.ShortRun.WithWarmupCount(6).WithIterationCount(7).WithIterationTime(TimeInterval.FromMilliseconds(200));

    [GlobalSetup]
    public void Setup()
    {
        _chunks = Enumerable.Range(0, RowCount).Chunk(ChunkSize).Select(chunk => (IReadOnlyList<int>)chunk).ToArray();

        foreach (var degree in new[] { 1, 2, 4 })
        {
            var index = 0;
            foreach (var value in Project(degree))
            {
                if (value != index * 3 + 1)
                    throw new InvalidOperationException(
                        $"Degree {degree} returned an unexpected value at row {index}."
                    );

                index++;
            }

            if (index != RowCount)
                throw new InvalidOperationException($"Degree {degree} returned {index} rows; expected {RowCount}.");
        }
    }

    [Benchmark(Baseline = true)]
    public long Serial() => Consume(1);

    [Benchmark]
    public long Degree2() => Consume(2);

    [Benchmark]
    public long Degree4() => Consume(4);

    private IEnumerable<int> Project(int degree) =>
        TypedProjectionRows.ProjectChunkedValuesParallel(
            _chunks,
            degree,
            static _ => true,
            static value => value * 3 + 1,
            CancellationToken.None
        );

    private long Consume(int degree)
    {
        long sum = 0;
        foreach (var value in Project(degree))
            sum += value;

        return sum;
    }
}
