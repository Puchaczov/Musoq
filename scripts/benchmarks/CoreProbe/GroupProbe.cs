using System.Runtime.InteropServices;
using System.Text.Json;

namespace CoreProbe;

public sealed record EventRow(int Severity, int? Reading, string ServiceName);

internal sealed class GroupProbe(EventRow[] rows) : SchemaBase("bench", Program.Library()), ISchemaProvider
{
    private readonly Rows<EventRow> _source = new(rows);

    public ISchema GetSchema(string name) => this;

    public override ISchemaTable GetTableByName(
        string name,
        SourceMetadataContext context,
        params object?[] parameters
    ) =>
        new Table<EventRow>(
            new SchemaColumn(nameof(EventRow.Severity), 0, typeof(int)),
            new SchemaColumn(nameof(EventRow.Reading), 1, typeof(int?)),
            new SchemaColumn(nameof(EventRow.ServiceName), 2, typeof(string))
        );

    public override RowSource<T> GetRowSource<T, TArguments>(
        string name,
        SourceExecutionContext context,
        TArguments arguments
    ) => EnsureSourceType<T, EventRow>(name, _source);

    public static void Run()
    {
        foreach (var groups in new[] { 8, 100, 99991 })
        {
            var data = Enumerable
                .Range(0, 100000)
                .Select(i => new EventRow(i % groups, i % 3 == 0 ? null : i, $"service-{i % groups}"))
                .ToArray();
            var provider = new GroupProbe(data);
            provider.Measure("Severity", groups, r => r.Severity, k => k);
            provider.Measure("ServiceName", groups, r => r.ServiceName, k => k.Length);
            provider.Experiment(groups, false);
            provider.Experiment(groups, true);
        }
    }

    private void Measure<TKey>(string column, int groups, Func<EventRow, TKey> key, Func<TKey, int> sink)
        where TKey : notnull
    {
        var name = $"{column}-{groups}";
        using var query = InstanceCreator.CompileForExecution(
            $"select r.{column} as K, Count(1) as N from bench.rows() r group by r.{column}",
            "Group",
            this,
            Program.Logger
        );
        var expected = rows.GroupBy(key).ToDictionary(g => g.Key, g => g.LongCount());
        var actual = query.Run().ToDictionary(r => r.GetValue<TKey>(0)!, r => r.GetValue<long>(1));
        if (actual.Count != groups || expected.Any(kv => actual[kv.Key] != kv.Value))
            throw new InvalidOperationException(name);
        long Read()
        {
            long result = 0;
            foreach (var r in query.Run())
                result += sink(r.GetValue<TKey>(0)!) * r.GetValue<long>(1);
            return result;
        }
        Program.Measure(name, Read, expected.Sum(kv => sink(kv.Key) * kv.Value), groups > 100 ? 1 : 12);
        var start = GC.GetTotalMemory(true);
        using var reader = query.Run().GetEnumerator();
        if (!reader.MoveNext())
            throw new InvalidOperationException();
        var liveBytes = GC.GetTotalMemory(true) - start;
        Console.WriteLine(JsonSerializer.Serialize(new { name, liveBytes }));
    }

    private void Experiment(int groups, bool encode)
    {
        var name = $"string-{(encode ? "ids" : "direct")}-{groups}";
        var expected = rows.GroupBy(r => r.ServiceName)
            .ToDictionary(g => g.Key, g => g.LongCount(), StringComparer.Ordinal);
        long Count(bool check)
        {
            long total = 0;
            var start = check ? GC.GetTotalMemory(true) : 0;
            void Emit(string key, long count)
            {
                if (check)
                    Program.Verify(count, expected[key]);
                total += key.Length * count;
            }
            if (encode)
            {
                var ids = new Dictionary<string, int>(StringComparer.Ordinal);
                var keys = new List<string>();
                var counts = new List<long>();
                foreach (var row in rows)
                {
                    ref var id = ref CollectionsMarshal.GetValueRefOrAddDefault(ids, row.ServiceName, out var present);
                    if (!present)
                    {
                        id = keys.Count;
                        keys.Add(row.ServiceName);
                        counts.Add(0);
                    }
                    CollectionsMarshal.AsSpan(counts)[id]++;
                }
                if (check)
                {
                    Program.Verify(keys.Count, groups);
                    Console.WriteLine(
                        JsonSerializer.Serialize(new { name, liveBytes = GC.GetTotalMemory(true) - start })
                    );
                    GC.KeepAlive(ids);
                }
                for (int i = 0; i < keys.Count; i++)
                    Emit(keys[i], counts[i]);
            }
            else
            {
                var map = new Dictionary<string, long>(StringComparer.Ordinal);
                foreach (var row in rows)
                    CollectionsMarshal.GetValueRefOrAddDefault(map, row.ServiceName, out _)++;
                if (check)
                {
                    Program.Verify(map.Count, groups);
                    Console.WriteLine(
                        JsonSerializer.Serialize(new { name, liveBytes = GC.GetTotalMemory(true) - start })
                    );
                }
                foreach (var kv in map)
                    Emit(kv.Key, kv.Value);
            }
            return total;
        }
        var checksum = expected.Sum(kv => kv.Key.Length * kv.Value);
        Program.Verify(Count(true), checksum);
        Program.Measure(name, () => Count(false), checksum, groups > 100 ? 1 : 6);
    }
}
