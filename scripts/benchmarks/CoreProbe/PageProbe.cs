using System.Text.Json;

namespace CoreProbe;

public sealed record Ranked(int Id, int Score, string Text);

internal sealed class PageProbe : SchemaBase, ISchemaProvider
{
    private readonly Ranked[] _rows = Enumerable
        .Range(0, 100000)
        .Select(i => new Ranked(i, i % 127, $"item-{i:D6}-" + new string('x', 245)))
        .ToArray();
    private readonly Rows<Ranked> _source;
    private readonly Ranked[] _ordered;
    private bool _sampling;
    private long _peak;
    private int _opens;

    private PageProbe()
        : base("bench", Program.Library())
    {
        new Random(244).Shuffle(_rows);
        _source = new Rows<Ranked>(_rows);
        _ordered = _rows.OrderByDescending(r => r.Score).ThenBy(r => r.Id).ToArray();
    }

    public ISchema GetSchema(string name) => this;

    public override ISchemaTable GetTableByName(
        string name,
        SourceMetadataContext context,
        params object?[] parameters
    ) =>
        new Table<Ranked>(
            new SchemaColumn("Id", 0, typeof(int)),
            new SchemaColumn("Score", 1, typeof(int)),
            new SchemaColumn("Text", 2, typeof(string))
        );

    public override RowSource<T> GetRowSource<T, TArguments>(
        string name,
        SourceExecutionContext context,
        TArguments arguments
    )
    {
        _opens++;
        return EnsureSourceType<T, Ranked>(name, _sampling ? new SampledRows(this) : _source);
    }

    private sealed class SampledRows(PageProbe owner) : RowSource<Ranked>
    {
        public override IEnumerable<IReadOnlyList<Ranked>> Chunks
        {
            get
            {
                int index = 0;
                foreach (var chunk in owner._source.Chunks)
                {
                    yield return chunk;
                    if (++index % 6 == 0 || index == 25)
                        owner.Sample();
                }
            }
        }
    }

    private void Sample() => _peak = Math.Max(_peak, GC.GetTotalMemory(true));

    public static void Run()
    {
        var provider = new PageProbe();
        provider.Compare("take", 0, 10);
        provider.Compare("offset", 20, 10);
        provider.Compare("large", 20, 50000);
        provider.Compare("cheap", 20, 10);
        provider.Compare("full", 0, 100000);
    }

    private void Compare(string name, int skip, int take)
    {
        var cheap = name == "cheap";
        var value = cheap ? "r.Text" : "r.ToUpperInvariant(r.Text)";
        var suffix = name == "full" ? "" : (skip == 0 ? "" : $" skip {skip}") + $" take {take}";
        var sql = $"select r.Id as Id, {value} as Payload from bench.rows() r order by r.Score desc, r.Id asc{suffix}";
        var inspect = InstanceCreator.CompileForInspection(sql, "InspectPage", this, Program.Logger);
        var plan = inspect.PhysicalPlanText;
        var site = inspect
            .GeneratedCSharpCode.Split('\n')
            .Where(l => l.Contains("ToUpperInvariant(", StringComparison.Ordinal))
            .Select(l => l.Trim())
            .Distinct()
            .ToArray();
        using var query = InstanceCreator.CompileForExecution(sql, "Page", this, Program.Logger);
        var expected = _ordered
            .Skip(skip)
            .Take(take)
            .Select(r => (r.Id, Payload: cheap ? r.Text : r.Text.ToUpperInvariant()))
            .ToArray();
        _opens = 0;
        var calls = 0;
        var diagnostic = Environment.GetEnvironmentVariable("MUSOQ_PAGE_DIAGNOSTIC") == "1";
        if (diagnostic)
            AppContext.SetData("Musoq.PageCounter", (Action)(() => calls++));
        var actual = query.Run().Select(r => (r.GetValue<int>(0), r.GetValue<string>(1))).ToArray();
        if (!expected.SequenceEqual(actual))
            throw new InvalidOperationException(name);
        Program.Verify(_opens, 1);
        if (diagnostic)
        {
            AppContext.SetData("Musoq.PageCounter", null);
            Console.WriteLine(
                JsonSerializer.Serialize(
                    new
                    {
                        name,
                        calls,
                        site,
                    }
                )
            );
            return;
        }
        _opens = 0;
        long Read(bool first)
        {
            long total = 0;
            foreach (var r in query.Run())
            {
                total += r.GetValue<int>(0) + r.GetValue<string>(1)!.Length;
                if (first)
                    break;
            }
            return total;
        }
        foreach (var first in new[] { true, false })
        {
            var checksum = expected.Take(first ? 1 : take).Sum(r => (long)r.Id + r.Payload.Length);
            Program.Measure(name + (first ? "-first" : "-full"), () => Read(first), checksum, cheap ? 4 : 1);
        }
        _sampling = true;
        var start = GC.GetTotalMemory(true);
        _peak = start;
        using (var reader = query.Run().GetEnumerator())
        {
            if (!reader.MoveNext())
                throw new InvalidOperationException();
            Sample();
        }
        _sampling = false;
        Console.WriteLine(
            JsonSerializer.Serialize(
                new
                {
                    name,
                    plan,
                    site,
                    sampledPeakBytes = _peak - start,
                }
            )
        );
        GC.KeepAlive(actual);
        GC.KeepAlive(expected);
    }
}
