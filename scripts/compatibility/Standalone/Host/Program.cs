using System.Runtime.Loader;
using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using Musoq.Benchmarks.Scenarios;
using Musoq.Runtime;
using Musoq.Schema.Optimization;

Check.DirectoryPath = args[0];
try
{
    Queries.Run();
}
catch (FileNotFoundException missing)
{
    Console.Error.WriteLine(missing.FileName);
    return 2;
}

// The loaded assembly inventory is the observed result of this isolated host test.
// Read names only, without dynamically discovering or invoking any query types.
var assemblies = AssemblyLoadContext
    .All.SelectMany(c => c.Assemblies)
    .Select(a => a.GetName().Name!)
    .Order(StringComparer.Ordinal)
    .ToArray();
File.WriteAllLines(Path.Combine(Check.DirectoryPath, "loaded.txt"), assemblies);
if (args is [_, "--probe"] && Check.Measured)
    return 0;
if (Check.Count != 22)
    throw new InvalidOperationException($"Incomplete fixture inventory: {Check.Count}");
Console.WriteLine($"Passed {Check.Count} compiler-free query checks.");

return 0;

internal static class Check
{
    internal static string DirectoryPath { get; set; } = "";
    internal static int Count { get; private set; }
    internal static bool Measured { get; private set; }

    internal static void Measure(Func<ITableRunnable> create)
    {
        Probe.Measure(
            "standalone",
            () =>
            {
                var runnable = create();
                Bind("Probe", runnable);
                return new CompiledQuery(runnable);
            }
        );
        Measured = true;
    }

    internal static void Table(string id, ITableRunnable runnable)
    {
        Bind(id, runnable);
        using var query = new CompiledQuery(runnable);
        if (Results.Read(id, query) != File.ReadAllText(Path.Combine(DirectoryPath, id + ".txt")))
            throw new InvalidOperationException($"Standalone result mismatch for {id}.");
        Count++;
    }

    // The emitted tuple uses System.Private.CoreLib. Cast through the runtime contract inside the host
    // so the SDK reference assemblies do not need an explicit implementation assembly reference.
    internal static void Typed(object instance)
    {
        var runnable = (ITypedRunnable<(int Id, string Name)>)instance;
        Bind("Typed", runnable);
        var query = new CompiledTypedQuery<(int Id, string Name)>(runnable);
        if (
            !query
                .Run()
                .Select(row => $"{row.Id}:{row.Name}")
                .SequenceEqual(File.ReadLines(Path.Combine(DirectoryPath, "Typed.txt")))
        )
            throw new InvalidOperationException("Standalone typed results differ.");
        Count++;
    }

    private static void Bind(string id, IQueryRunnable runnable)
    {
        if (id != "Probe")
            Console.WriteLine(id);
        var identities =
            JsonSerializer.Deserialize<SourceIdentity[]>(File.ReadAllText(Path.Combine(DirectoryPath, id + ".json")))
            ?? throw new InvalidOperationException("Missing fixture source identities.");
        runnable.Provider = id == "Probe" ? new FixtureProvider(Probe.RowCount) : Results.Provider(id);
        runnable.Logger = NullLogger.Instance;
        // These deterministic fixtures reject pushdown and use no runtime settings.
        runnable.SourceExecutionPlans = identities.ToDictionary(i => i.SourceContextId, SourceExecutionPlan.Empty);
        runnable.SourceRuntimeSettingsBySourceContextId = identities.ToDictionary(
            i => i.SourceContextId,
            _ => (IReadOnlyDictionary<string, string>)new Dictionary<string, string>()
        );
        runnable.SourceRuntimeSettingDescriptionsBySourceContextId =
            new Dictionary<string, IReadOnlyList<SourceRuntimeSettingDescription>>();
    }
}
