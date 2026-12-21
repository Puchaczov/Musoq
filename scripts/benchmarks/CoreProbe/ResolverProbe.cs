using System.Diagnostics;
using System.Diagnostics.Tracing;
using System.Text.Json;

namespace CoreProbe;

public sealed record Number(int Value);

public sealed class RangeProvider(bool declared, bool trace)
    : SchemaBase("bench", Program.Library()),
        ICompilationDependencyProvider,
        ISourceRuntimeSettingsResolver
{
    private static readonly Rows<Number> Data = new(Enumerable.Range(0, 100000).Select(i => new Number(i)).ToArray());
    private static readonly Dictionary<string, string> Empty = [];
    private static readonly Dictionary<string, string> Values = new() { ["option"] = "enabled" };
    public CompilationDependencyIdentity? CompilationIdentity { get; } = new("range", declared ? 1 : 0);
    public int MetadataCalls { get; private set; }
    public int Resolutions { get; private set; }

    public ISchema GetSchema(string schema) => this;

    internal static void Prepare() => GC.KeepAlive(Data);

    public override ISchemaTable GetTableByName(string name, SourceMetadataContext context, params object?[] parameters)
    {
        if (trace)
            MetadataCalls++;
        return new Table<Number>(new SchemaColumn(nameof(Number.Value), 0, typeof(int)));
    }

    public override IReadOnlyList<SourceRuntimeSettingRequirement> DescribeSourceRuntimeSettings(
        string name,
        SourceRuntimeSettingsDescribeContext context,
        params object?[] parameters
    ) => declared ? [new("option", true, false, SourceRuntimeSettingPhase.Execution, "Execution option")] : [];

    public IReadOnlyDictionary<string, string> Resolve(SourceRuntimeSettingsResolutionRequest request)
    {
        if (trace)
            Resolutions++;
        return declared ? Values : Empty;
    }

    public override RowSource<T> GetRowSource<T, TArguments>(
        string name,
        SourceExecutionContext context,
        TArguments arguments
    ) => EnsureSourceType<T, Number>(name, Data);
}

internal static class ResolverProbe
{
    internal static void Run(string mode, string shape, string setting)
    {
        var (suffix, first, count) = shape switch
        {
            "half" => ("where r.Value >= 50000", 50000, 50000),
            "page" => ("order by r.Value desc take 16", 99984, 16),
            "empty" => ("where r.Value >= 100000", 0, 0),
            _ => throw new ArgumentException(nameof(shape)),
        };
        var sql = "select r.Value from bench.rows() r " + suffix;
        var name = shape + "-" + setting;
        RangeProvider.Prepare();
        var provider = new RangeProvider(setting == "declared", mode == "trace");
        var options = new CompilationOptions(sourceRuntimeSettingsResolver: setting == "default" ? null : provider);
        const string assembly = "ResolverFixture";
        CompiledQuery Compile() =>
            InstanceCreator.CompileForExecution(sql, assembly, provider, Program.Logger, options);
        void Check(CompiledQuery query)
        {
            var result = query.Run();
            var values = result.Select(row => row.GetValue<int>(0)).ToArray();
            var expected = Enumerable.Range(first, count);
            if (!(shape == "page" ? values.SequenceEqual(expected.Reverse()) : values.Order().SequenceEqual(expected)))
                throw new InvalidOperationException(name);
        }
        using var listener = mode == "trace" ? new CompileTrace() : null;
        var start = Stopwatch.GetTimestamp();
        using var prepared = Compile();
        var cold = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        Check(prepared);
        if (mode == "cold")
        {
            Console.WriteLine(JsonSerializer.Serialize(new { name, cold }));
            return;
        }
        if (listener != null)
        {
            for (int i = 0; i < 8; i++)
            {
                using var repeated = Compile();
                Check(repeated);
            }
            Console.WriteLine(
                JsonSerializer.Serialize(
                    new
                    {
                        name,
                        provider.MetadataCalls,
                        provider.Resolutions,
                    }
                )
            );
            return;
        }
        Program.Measure(
            name + "-prepare",
            () =>
            {
                using var query = Compile();
                return 1;
            },
            1,
            setting == "default" ? 100 : 2
        );
        var package = InstanceCreator.CompileArtifactWithDiagnostics(sql, assembly, provider, Program.Logger, options);
        CompiledQuery Load() =>
            InstanceCreator
                .CreateExecutableFromArtifactWithDiagnostics(sql, package.Artifact!, provider, Program.Logger, options)
                .CompiledQuery!;
        using var loaded = Load();
        Check(loaded);
        Program.Measure(
            name + "-load",
            () =>
            {
                using var query = Load();
                return 1;
            },
            1,
            4
        );
        Program.Measure(
            name + "-execute",
            () =>
            {
                var result = prepared.Run();
                long sum = 0;
                foreach (var row in result)
                    sum += row.GetValue<int>(0) + 1;
                return sum;
            },
            (2L * first + count + 1) * count / 2,
            10
        );
        Program.Measure(
            name + "-provider",
            () =>
            {
                GC.KeepAlive(new RangeProvider(setting == "declared", false));
                return 1;
            },
            1,
            10
        );
    }

    private sealed class CompileTrace : EventListener
    {
        private readonly Dictionary<Guid, long> _starts = [];

        protected override void OnEventSourceCreated(EventSource source)
        {
            if (source.Name == "Musoq-Execution")
                EnableEvents(source, EventLevel.Informational);
        }

        protected override void OnEventWritten(EventWrittenEventArgs data)
        {
            if (data.Payload is not { Count: >= 3 } payload)
                return;
            if (data.EventId == 5)
                _starts[(Guid)payload[0]!] = Stopwatch.GetTimestamp();
            if (data.EventId == 6 && _starts.Remove((Guid)payload[0]!, out var start))
                Console.WriteLine(
                    JsonSerializer.Serialize(
                        new { phase = payload[2], ms = Stopwatch.GetElapsedTime(start).TotalMilliseconds }
                    )
                );
            if (data.EventId == 2)
                Console.WriteLine(JsonSerializer.Serialize(new { outcome = payload[1], cache = payload[2] }));
        }
    }
}
