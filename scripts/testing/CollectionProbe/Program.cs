using System.Globalization;
using Musoq.Benchmarks;
using Musoq.Converter;
using Musoq.Testing;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
if (args.Contains("--mode"))
    throw new ArgumentException("The collection probe always measures complete test snapshots. Omit --mode.");

var options = ProbeOptions.Parse(args) with { Mode = "collected" };
Console.WriteLine(ProbeTiming.Header);
foreach (var size in options.Sizes)
{
    var (sql, provider, settings) = FocusedProbe.Prepare(options, size);
    using var query = InstanceCreator.CompileForExecution(sql, "probe", provider, BenchmarkLogger.Instance, settings);
    foreach (var limit in options.Limits)
    {
        ProbeTiming.Measure(
            options,
            size,
            limit,
            () =>
            {
                using var table = query.RunTable();
                return FocusedProbe.Read(table, options.Consumer, limit);
            }
        );
    }
}
