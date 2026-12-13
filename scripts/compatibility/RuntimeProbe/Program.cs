using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Musoq.Benchmarks.Scenarios;
using Musoq.Converter;

Probe.Measure(
    "compile",
    () =>
        InstanceCreator.CompileForExecution(
            Probe.Sql,
            "RuntimeProbeQuery",
            new FixtureProvider(Probe.RowCount),
            new Logger()
        )
);

sealed class Logger : ILoggerResolver
{
    public ILogger ResolveLogger() => NullLogger.Instance;

    public ILogger<T> ResolveLogger<T>() => NullLogger<T>.Instance;
}
