using System.Text.Json;

namespace CoreProbe;

public sealed record LogEvent(int Id, int? ServiceId, string Body);

public sealed record Service(int Id, string Name, bool Active);

internal sealed class FilterProbe : SchemaBase, ISchemaProvider
{
    private const int Size = 50000;
    private const int Domain = 1000;
    private readonly string _mode;
    private readonly Service[] _build;
    private readonly Rows<Service> _services;
    private bool _count;
    private int _examined;
    private int _decoded;
    private int Offers { get; set; }

    private FilterProbe(string mode, int matches)
        : base("bench", Program.Library())
    {
        _mode = mode;
        _build = Enumerable
            .Range(0, matches)
            .Select(i => new Service(i, $"name-{i}", true))
            .Append(new Service(2, "duplicate", true))
            .Append(new Service(1, "disabled", false))
            .ToArray();
        _services = new Rows<Service>(_build);
    }

    public ISchema GetSchema(string name) => this;

    public override ISchemaTable GetTableByName(
        string name,
        SourceMetadataContext context,
        params object?[] parameters
    ) =>
        name == "events"
            ? new Table<LogEvent>(
                new SchemaColumn("Id", 0, typeof(int)),
                new SchemaColumn("ServiceId", 1, typeof(int?)),
                new SchemaColumn("Body", 2, typeof(string))
            )
            : new Table<Service>(
                new SchemaColumn("Id", 0, typeof(int)),
                new SchemaColumn("Name", 1, typeof(string)),
                new SchemaColumn("Active", 2, typeof(bool))
            );

    public override SourcePlanResult TryPlanSource(string name, SourcePlanRequest request, params object?[] parameters)
    {
        var result = SourcePlanResult.RejectAll(request);
#if PROBE_FILTER
        if (_mode != "disabled" && name == "events")
            return result with { Int32ProbeFilterColumn = "ServiceId" };
#endif
        return result;
    }

    public override RowSource<T> GetRowSource<T, TArguments>(
        string name,
        SourceExecutionContext context,
        TArguments arguments
    ) =>
        name == "events"
            ? EnsureSourceType<T, LogEvent>(name, new Events(this))
            : EnsureSourceType<T, Service>(name, _services);

    private static int? Key(int id) => id % 1021 == 0 ? null : id % Domain;

    private sealed class Events(FilterProbe owner) : RowSource<LogEvent>
#if PROBE_FILTER
            , IInt32ProbeFilterSource
#endif
    {
#if PROBE_FILTER
        private Int32ProbeFilter? _filter;

        public bool TryAccept(Int32ProbeFilter filter)
        {
            if (owner._count)
                owner.Offers++;
            if (owner._mode != "accepted" || filter.ColumnName != "ServiceId")
                return false;
            _filter = filter;
            return true;
        }
#endif

        public override IEnumerable<IReadOnlyList<LogEvent>> Chunks
        {
            get
            {
                for (int start = 0; start < Size; start += 256)
                {
                    var chunk = new List<LogEvent>();
                    for (int i = start; i < Math.Min(start + 256, Size); i++)
                    {
                        var key = Key(i);
                        if (owner._count)
                            owner._examined++;
#if PROBE_FILTER
                        if (_filter != null && !_filter.MayContain(key))
                            continue;
#endif
                        if (owner._count)
                            owner._decoded++;
                        chunk.Add(new LogEvent(i, key, new string((char)('a' + i % 26), 256)));
                    }
#if PROBE_FILTER
                    // A dense first chunk makes another hash lookup per row unprofitable.
                    // Further rows still pass through the original join and residual checks.
                    if (start == 0 && chunk.Count >= 250)
                        _filter = null;
#endif
                    if (chunk.Count > 0)
                        yield return chunk;
                }
            }
        }
    }

    public static void Run()
    {
        foreach (var matches in new[] { 10, 1000 })
        {
            foreach (var mode in new[] { "disabled", "declined", "accepted" })
                new FilterProbe(mode, matches).Compare($"{matches}-{mode}");
        }
    }

    private void Compare(string name)
    {
        const string sql =
            "select e.Id,e.Body,s.Name from bench.events() e inner join bench.services() s on e.ServiceId=s.Id where s.Active=true";
        var inspect = InstanceCreator.CompileForInspection(sql, "InspectJoin", this, Program.Logger);
        var plan = inspect.PhysicalPlanText;
        if (!plan.Contains("[build: s.Id]", StringComparison.Ordinal))
            throw new InvalidOperationException(plan);
        using var query = InstanceCreator.CompileForExecution(sql, "Filter", this, Program.Logger);
        var lookup = _build.Where(s => s.Active).ToLookup(s => (int?)s.Id);
        var expected = Enumerable
            .Range(0, Size)
            .SelectMany(i => lookup[Key(i)].Select(s => (i, s.Name)))
            .Order()
            .ToArray();
        _count = true;
        var actual = query
            .Run()
            .Select(r =>
            {
                var i = r.GetValue<int>(0);
                if (r.GetValue<string>(1) != new string((char)('a' + i % 26), 256))
                    throw new InvalidOperationException("Bad body");
                return (i, r.GetValue<string>(2)!);
            })
            .Order()
            .ToArray();
        if (!expected.SequenceEqual(actual))
            throw new InvalidOperationException(name);
        Console.WriteLine(
            JsonSerializer.Serialize(
                new
                {
                    name,
                    plan,
                    examined = _examined,
                    decodes = _decoded,
                    pairs = actual.Length,
                    offers = Offers,
                    keys = _build.Length - 2,
                }
            )
        );
        _count = false;
        long Read(bool first)
        {
            long total = 0;
            foreach (var row in query.Run())
            {
                total += row.GetValue<int>(0) + row.GetValue<string>(1)!.Length + row.GetValue<string>(2)!.Length;
                if (first)
                    return 1;
            }
            return total;
        }
        Program.Measure(name + "-first", () => Read(true), 1, 16);
        Program.Measure(name + "-full", () => Read(false), expected.Sum(r => (long)r.i + 256 + r.Name.Length));
    }
}
