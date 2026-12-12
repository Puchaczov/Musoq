using System.Diagnostics;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Musoq.Benchmarks.Scenarios;
using Musoq.Converter;
using Musoq.Schema;

using var process = Process.GetCurrentProcess();
var start = Stopwatch.GetTimestamp();
using var query = InstanceCreator.CompileForExecution(
    "select r.Id as Id from bench.rows() r order by r.Id",
    "RuntimeProbeQuery",
    new FixtureProvider(1000),
    new Logger()
);
var compiled = Stopwatch.GetTimestamp();
Run();
var first = Stopwatch.GetTimestamp();
for (var i = 0; i < 10; i++)
    Run();
var allocated = GC.GetTotalAllocatedBytes(true);
var warmed = Stopwatch.GetTimestamp();
const int iterations = 1000;
for (var i = 0; i < iterations; i++)
    Run();
var elapsed = Stopwatch.GetElapsedTime(warmed);
var bytes = GC.GetTotalAllocatedBytes(true) - allocated;
process.Refresh();

// Assembly names must be read from the loader to count actual loads, including dynamic query assemblies.
// No types are discovered or invoked dynamically. Keep this outside timed iterations.
var assemblies = System
    .Runtime.Loader.AssemblyLoadContext.All.SelectMany(context => context.Assemblies)
    .Select(assembly => assembly.GetName().Name)
    .Order(StringComparer.Ordinal)
    .ToArray();
Console.WriteLine(
    JsonSerializer.Serialize(
        new
        {
            compileMs = Stopwatch.GetElapsedTime(start, compiled).TotalMilliseconds,
            firstRunMs = Stopwatch.GetElapsedTime(compiled, first).TotalMilliseconds,
            warmUs = elapsed.TotalMicroseconds / iterations,
            bytesPerRun = (double)bytes / iterations,
            process.WorkingSet64,
            process.PeakWorkingSet64,
            assemblies,
        }
    )
);

void Run()
{
    using var table = query.Run();
    if (table.Count != 1000)
        throw new InvalidOperationException("Unexpected row count.");
    var expected = 0;
    foreach (IReadOnlyRow row in table)
        if (row.GetValue<int>(0) != expected++)
            throw new InvalidOperationException("Unexpected row order.");
}

sealed class Logger : ILoggerResolver
{
    public ILogger ResolveLogger() => NullLogger.Instance;

    public ILogger<T> ResolveLogger<T>() => NullLogger<T>.Instance;
}
