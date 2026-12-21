using System.Text.Json;

namespace CoreProbe;

internal sealed class ReuseProbe(bool permitted) : SchemaBase("bench", Program.Library()), ISchemaProvider
{
    private const int Size = 4096;
    private readonly Rows<Number> _outer = new(Enumerable.Range(0, Size).Select(i => new Number(i)).ToArray());
    private readonly Rows<Number> _lookup = new(Enumerable.Range(0, 6).Select(i => new Number(i)).ToArray());
    private int _opens;
    private long _rows;
    private bool _count;

    public ISchema GetSchema(string name) => this;

    public override ISchemaTable GetTableByName(
        string name,
        SourceMetadataContext context,
        params object?[] parameters
    ) => new Table<Number>(new SchemaColumn(nameof(Number.Value), 0, typeof(int)));

    public override SourcePlanResult TryPlanSource(string name, SourcePlanRequest request, params object?[] parameters)
    {
        var result = SourcePlanResult.RejectAll(request);
        return result with
        {
            EnumerationReuseKey = name == "lookup" && permitted ? "fixed" : null,
            Replayability = RowStreamReplayability.Replayable,
            ExecutionPlan = result.ExecutionPlan with { Replayability = RowStreamReplayability.Replayable },
        };
    }

    public override RowSource<T> GetRowSource<T, TArguments>(
        string name,
        SourceExecutionContext context,
        TArguments arguments
    )
    {
        if (name == "items")
            return EnsureSourceType<T, Number>(name, _outer);
        if (_count)
            _opens++;
        var bound = arguments.GetValue<int>(0);
        var source =
            bound == 6 ? _lookup : new Rows<Number>(Enumerable.Range(0, bound).Select(i => new Number(i)).ToArray());
        return EnsureSourceType<T, Number>(name, _count ? new CountedRows(source, this) : source);
    }

    private sealed class CountedRows(Rows<Number> source, ReuseProbe owner) : RowSource<Number>
    {
        public override IEnumerable<IReadOnlyList<Number>> Chunks =>
            source
                .Chunks.SelectMany(c => c)
                .Select(row =>
                {
                    owner._rows++;
                    return (IReadOnlyList<Number>)new[] { row };
                });
    }

    public static void Run()
    {
        new ReuseProbe(true).Compare("allowed", "6");
        new ReuseProbe(false).Compare("declined", "6");
        new ReuseProbe(true).Compare("correlated", "a.Value % 7");
    }

    private void Compare(string name, string argument)
    {
        var sql =
            $"select a.Value, a.Value > all (select b.Value from bench.lookup({argument}) b) as Larger from bench.items(4096) a";
        using var query = InstanceCreator.CompileForExecution(sql, "Reuse", this, Program.Logger);
        _count = true;
        var expected = Enumerable.Range(0, Size).Select(i => (i, i >= (argument == "6" ? 6 : i % 7))).ToArray();
        var actual = query
            .Run()
            .Select(r => (r.GetValue<int>(0), r.GetValue<bool?>(1)!.Value))
            .OrderBy(x => x.Item1)
            .ToArray();
        if (!expected.SequenceEqual(actual))
            throw new InvalidOperationException(name);
        Console.WriteLine(
            JsonSerializer.Serialize(
                new
                {
                    name,
                    opens = _opens,
                    rows = _rows,
                }
            )
        );
        _count = false;
        long Execute()
        {
            long sum = 0;
            foreach (var row in query.Run())
                sum += row.GetValue<int>(0) + (row.GetValue<bool?>(1)!.Value ? 1 : 0);
            return sum;
        }
        Program.Measure(name, Execute, expected.Sum(x => (long)x.i + (x.Item2 ? 1 : 0)), 4);
    }
}
