global using Musoq.Converter;
global using Musoq.Evaluator;
global using Musoq.Plugins;
global using Musoq.Runtime;
global using Musoq.Schema;
global using Musoq.Schema.DataSources;
global using Musoq.Schema.Managers;
global using Musoq.Schema.Optimization;
using System.Diagnostics;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace CoreProbe;

internal static class Program
{
    internal static readonly ILoggerResolver Logger = new SilentLogger();

    public static void Main(string[] args)
    {
        if (Debugger.IsAttached)
            throw new InvalidOperationException("Run the Release build without a debugger.");
        Console.Error.WriteLine(
            $"Runtime {Environment.Version}, processors {Environment.ProcessorCount}, server GC {System.Runtime.GCSettings.IsServerGC}"
        );
        switch (args)
        {
            case ["binary", var binaryId, var binaryRows, var limit]:
                BinaryProbe.Run(binaryId, int.Parse(binaryRows), int.Parse(limit));
                break;
            case ["text-degree", var textId, var rows, var degree]:
                ObservationProbe.MeasureText(textId, int.Parse(rows), int.Parse(degree));
                break;
            case ["observations", var id, var count, var output, var repeats]:
                ObservationProbe.Run(id, int.Parse(count), output, int.Parse(repeats));
                break;
            case ["compile", var mode, var shape, var setting]:
                ResolverProbe.Run(mode, shape, setting);
                break;
            case ["reuse"]:
                ReuseProbe.Run();
                break;
            case ["group"]:
                GroupProbe.Run();
                break;
            case ["page"]:
                PageProbe.Run();
                break;
            case ["filter"]:
                FilterProbe.Run();
                break;
            case ["size"]:
                SizeProbe.Run();
                break;
            default:
                throw new ArgumentException("Expected compile cold|warm|trace half|page|empty default|custom|declared");
        }
    }

    internal static void Measure(string name, Func<long> run, long expected, int iterations = 1)
    {
        for (int i = 0; i < 6; i++)
            Verify(run(), expected);
        var times = new double[11];
        var bytes = new double[times.Length];
        for (int i = 0; i < times.Length; i++)
        {
            long result = 0;
            var allocated = GC.GetTotalAllocatedBytes(true);
            var start = Stopwatch.GetTimestamp();
            for (int repeat = 0; repeat < iterations; repeat++)
                result += run();
            times[i] = Stopwatch.GetElapsedTime(start).TotalMilliseconds / iterations;
            bytes[i] = (GC.GetTotalAllocatedBytes(true) - allocated) / (double)iterations;
            Verify(result, expected * iterations);
        }
        Console.WriteLine(
            JsonSerializer.Serialize(
                new
                {
                    name,
                    iterations,
                    times,
                    bytes,
                }
            )
        );
    }

    internal static void Verify(long actual, long expected)
    {
        if (actual != expected)
            throw new InvalidOperationException($"Expected {expected}, observed {actual}.");
    }

    internal static MethodsAggregator Library()
    {
        var methods = new MethodsManager();
        methods.RegisterLibraries(new LibraryBase());
        return new MethodsAggregator(methods);
    }

    private sealed class SilentLogger : ILoggerResolver
    {
        public ILogger ResolveLogger() => NullLogger.Instance;

        public ILogger<T> ResolveLogger<T>() => NullLogger<T>.Instance;
    }
}

internal sealed class Table<T>(params ISchemaColumn[] columns) : ISchemaTable
{
    public ISchemaColumn[] Columns { get; } = columns;
    public SchemaTableMetadata Metadata { get; } = new(typeof(T));

    public ISchemaColumn? GetColumnByName(string name) => Columns.SingleOrDefault(c => c.ColumnName == name);

    public ISchemaColumn[] GetColumnsByName(string name) => Columns.Where(c => c.ColumnName == name).ToArray();
}

internal sealed class Rows<T>(T[] data) : RowSource<T>
{
    public override IEnumerable<IReadOnlyList<T>> Chunks { get; } = data.Chunk(4096).ToArray();
}
