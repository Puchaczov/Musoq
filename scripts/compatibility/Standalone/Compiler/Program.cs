using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Musoq.Benchmarks.Scenarios;
using Musoq.Converter;
using Musoq.Evaluator;
using Musoq.Schema.Optimization;

var output = args[0];
var logger = new Logger();
var source = new StringBuilder("internal static class Queries { internal static void Run() {\n");
if (args is [_, "--probe"])
{
    const string name = "RuntimeProbeQuery";
    var provider = new FixtureProvider(Probe.RowCount);
    var result = InstanceCreator.CompileArtifactWithDiagnostics(Probe.Sql, name, provider, logger);
    var artifact = result.Artifact ?? throw new InvalidOperationException(string.Join("\n", result.Diagnostics));
    var analysis = InstanceCreator.CreateForAnalyze(Probe.Sql, name, provider, logger);
    Save("Probe", artifact.AssemblyBytes, analysis.SourcePlanRequestsPerSchema.Values.Select(r => r.Identity));
    source.AppendLine($"Check.Measure(() => new global::{artifact.RunnableTypeName}());");
    File.WriteAllText(Path.Combine(output, "Queries.g.cs"), source.AppendLine("} }").ToString());
    return;
}
string[] ids =
[
    "B01_Scan",
    "B03_StableScalarReuse",
    "B04_Patterns",
    "B05_Membership",
    "B06_Distinct",
    "B07_EqualityJoin",
    "B09_AsOf",
    "B13_Apply",
    "B14_Group",
    "B16_RangeFrame",
    "B19_Intersect",
    "B22_Recursive",
    "B23_Parameters",
    "B23_StructuredInput",
    "B27_BinaryHeader",
    "B31_TextCaptures",
    "B34_FloatingInterval",
    "B34_IntervalValueJoin",
    "B34_IntervalCte",
    "B34_IntervalIntersection",
    "B34_IntervalCoverage",
    "B34_UnorderedCoverage",
    "B34_TemporalDuration",
    "B34_GapExpansion",
    "B34_GroupedPeakConcurrency",
    "B34_IntervalSetCte",
    "B34_EndpointCte",
    "B34_FragmentedCoverage",
];
var cases = ids.ToDictionary(id => id, id => ScenarioCatalog.Get(id).Sql);
cases.Add("MissingParameter", "param(requiredId: int) select r.Id as Id from bench.rows() r where r.Id = $requiredId");
cases.Add("Profile", cases["B01_Scan"]);
cases.Add(
    "Range",
    "select a.Id as Id, b.Id as OtherId from bench.rows() a inner join bench.rows() b on a.Id < b.Id + 2 and b.Id < a.Id + 2 order by a.Id, b.Id"
);
cases.Add(
    "Structural",
    "param(items: (Id: int, Amount: decimal)[]) select s.Id as Id from bench.structured(items: $items) s"
);
cases.Add("Description", "desc bench.rows()");
cases.Add("ColumnDescription", "desc bench.rows() column Items");
cases.Add("ScalarDescriptionFailure", "desc bench.rows() column Name");
cases.Add("RecursiveLimit", cases["B22_Recursive"]);
cases.Add(
    "NullableResult",
    "select case when r.Id = 0 then null else r.Id end as Value from bench.rows() r order by r.Id"
);
foreach (var (id, sql) in cases)
{
    Console.WriteLine(id);
    var provider = Results.Provider(id);
    var name = "Fixture_" + id;
    var options = new CompilationOptions(
        instrumentationMode: id == "Profile" ? QueryInstrumentationMode.Full : QueryInstrumentationMode.Disabled
    );
    if (id == "RecursiveLimit")
        options = options.WithRecursiveCteLimits(new(2, 100));
    var built = InstanceCreator.CompileArtifactWithDiagnostics(sql, name, provider, logger, options);
    var artifact = built.Artifact ?? throw new InvalidOperationException(string.Join("\n", built.Diagnostics));
    var analysis = InstanceCreator.CreateForAnalyze(sql, name, provider, logger, options);
    Save(id, artifact.AssemblyBytes, analysis.SourcePlanRequestsPerSchema.Values.Select(r => r.Identity));
    using var normal = InstanceCreator.CompileForExecution(sql, name, provider, logger, options);
    File.WriteAllText(Path.Combine(output, id + ".txt"), Results.Read(id, normal));
    source.AppendLine($"Check.Table(\"{id}\", new global::{artifact.RunnableTypeName}());");
}
var typed = InstanceCreator.CompileForTypedArtifact<(int Id, string Name)>(
    cases["B01_Scan"],
    "Fixture_Typed",
    new FixtureProvider(32),
    logger
);
Save("Typed", typed.DllFile, typed.SourceExecutionPlans.Values.Select(s => s.Identity));
var expected = InstanceCreator.LoadTypedArtifact<(int Id, string Name)>(typed, new FixtureProvider(32), logger).Run();
File.WriteAllLines(Path.Combine(output, "Typed.txt"), expected.Select(row => $"{row.Id}:{row.Name}"));
source.AppendLine($"Check.Typed(new global::{typed.RunnableTypeName}());");
File.WriteAllText(Path.Combine(output, "Queries.g.cs"), source.AppendLine("} }").ToString());

void Save(string id, byte[] image, IEnumerable<SourceIdentity> identities)
{
    using var stream = new MemoryStream(image, false);
    using var pe = new PEReader(stream);
    var metadata = pe.GetMetadataReader();
    var name = metadata.GetString(metadata.GetAssemblyDefinition().Name);
    var references = metadata
        .AssemblyReferences.Select(h => metadata.GetString(metadata.GetAssemblyReference(h).Name))
        .ToArray();
    if (!references.Contains("Musoq.Runtime") || references.Any(Forbidden))
        throw new InvalidOperationException($"{name}: {string.Join(", ", references)}");
    File.WriteAllBytes(Path.Combine(output, name + ".dll"), image);
    File.WriteAllText(Path.Combine(output, id + ".json"), JsonSerializer.Serialize(identities));
    File.WriteAllLines(Path.Combine(output, id + ".refs"), references);
}

static bool Forbidden(string name) =>
    name is "Musoq.Evaluator" or "Musoq.Converter" or "Musoq.Parser" or "Musoq.Formatter"
    || name.StartsWith("Musoq.Targets.", StringComparison.Ordinal)
    || name.StartsWith("Microsoft.CodeAnalysis", StringComparison.Ordinal);

sealed class Logger : ILoggerResolver
{
    public ILogger ResolveLogger() => NullLogger.Instance;

    public ILogger<T> ResolveLogger<T>() => NullLogger<T>.Instance;
}
