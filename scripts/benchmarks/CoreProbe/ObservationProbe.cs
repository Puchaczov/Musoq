using System.Diagnostics.Tracing;
using System.Security.Cryptography;
using System.Text.Json;
using Musoq.Benchmarks.Scenarios;

namespace CoreProbe;

internal static class ObservationProbe
{
    internal static void MeasureText(string id, int count, int degree)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(degree);
        var scenario = ScenarioCatalog.Get(id);
        if (scenario.FixtureId != "text-events" || count is not (1000 or 10000 or 100000))
            throw new ArgumentException("Expected a text event scenario and supported size.");

        var fixture = FixtureCatalog.Prepare(scenario, count);
        using var serial = Compile(1);
        using var candidate = Compile(degree);
        var expected = Read(serial);
        Check();
        Program.Measure($"{id}/{count}/degree-{degree}", () => candidate.Run().ToList().Count, expected.Length, 5);
        Check();

        CompiledQuery Compile(int limit) =>
            InstanceCreator.CompileForExecution(
                scenario.Sql,
                Guid.NewGuid().ToString(),
                fixture.CreateSchemaProvider(),
                Program.Logger,
                new CompilationOptions(maxDegreeOfParallelismOverride: limit)
            );

        void Check()
        {
            if (!expected.SequenceEqual(Read(candidate)))
                throw new InvalidDataException("Text results differ from the single-worker execution.");
        }
    }

    internal static void Run(string id, int count, string output, int repeats)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(repeats);
        var scenario = ScenarioCatalog.Get(id);
        var valid = scenario.FixtureId switch
        {
            "observations" => count is 100 or 10000 or 100000,
            "text-events" or "binary-events" or "search-events" => count is 1000 or 10000 or 100000,
            _ => false,
        };
        if (!valid)
            throw new ArgumentException(
                "Expected an observation, binary, search or text event scenario and supported size."
            );
        var fixture = FixtureCatalog.Prepare(scenario, count);
        var options = new CompilationOptions(
            usePrimitiveTypeValidation: scenario.ValidatePrimitiveTypes,
            maxDegreeOfParallelismOverride: Environment.ProcessorCount
        );
        var provider = fixture.CreateSchemaProvider();
        var built = InstanceCreator.CompileArtifactWithDiagnostics(scenario.Sql, id, provider, Program.Logger, options);
        var artifact =
            built.Artifact ?? throw new InvalidOperationException(string.Join(Environment.NewLine, built.Diagnostics));
        var loaded = InstanceCreator.CreateExecutableFromArtifactWithDiagnostics(
            scenario.Sql,
            artifact,
            provider,
            Program.Logger,
            options
        );
        using var query =
            loaded.CompiledQuery
            ?? throw new InvalidOperationException(string.Join(Environment.NewLine, loaded.Diagnostics));
        var bytes = artifact.AssemblyBytes;
        Directory.CreateDirectory(output);
        File.WriteAllBytes(Path.Combine(output, "query.dll"), bytes);
        using var ordinary = InstanceCreator.CompileForExecution(
            scenario.Sql,
            "reference",
            fixture.CreateSchemaProvider(),
            Program.Logger,
            options
        );
        var expected = Read(ordinary);
        if (!expected.SequenceEqual(Read(query)))
            throw new InvalidDataException("Reloaded query result differs.");
        using var pe = new System.Reflection.PortableExecutable.PEReader(new MemoryStream(bytes));
        var metadata = System.Reflection.Metadata.PEReaderExtensions.GetMetadataReader(pe);
        var assembly = metadata.GetString(metadata.GetAssemblyDefinition().Name);
        var manifest = new
        {
            id,
            count,
            repeats,
            scenario.Sql,
            assembly,
            artifact.RunnableTypeName,
            sha256 = Convert.ToHexString(SHA256.HashData(bytes)),
            runtime = Environment.Version.ToString(),
            processors = Environment.ProcessorCount,
        };
        File.WriteAllText(Path.Combine(output, "query.json"), JsonSerializer.Serialize(manifest));
        for (var i = 0; i < 8; i++)
            _ = query.Run().ToList();
        Phase.Log.ExecutionStart();
        for (var i = 0; i < repeats; i++)
        {
            var rows = query.Run().ToList();
            if (rows.Count != expected.Length)
                throw new InvalidDataException("Incomplete execution.");
        }
        Phase.Log.ExecutionStop();
        if (!expected.SequenceEqual(Read(query)))
            throw new InvalidDataException("Repeated execution changed values.");
    }

    [EventSource(Name = "Musoq-Observation-Probe")]
    private sealed class Phase : EventSource
    {
        internal static readonly Phase Log = new();

        [Event(1)]
        public void ExecutionStart() => WriteEvent(1);

        [Event(2)]
        public void ExecutionStop() => WriteEvent(2);
    }

    private static string[] Read(CompiledQuery query) =>
        query
            .Run()
            .Select(row =>
            {
                var values = new object?[row.Count];
                var visitor = new Writer(values);
                row.VisitColumns(ref visitor);
                return JsonSerializer.Serialize(values);
            })
            .ToArray();

    private readonly struct Writer(object?[] values) : IColumnValueVisitor
    {
        public void Visit<T>(int columnIndex, in T value) => values[columnIndex] = value;
    }
}
