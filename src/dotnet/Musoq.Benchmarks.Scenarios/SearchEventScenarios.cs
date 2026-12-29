using Musoq.Schema;
using Musoq.Schema.DataSources;
using Musoq.Schema.Managers;
using Musoq.Schema.Optimization;

namespace Musoq.Benchmarks.Scenarios;

// The inputs are scanner decisions. This fixture isolates typed result production and consumption from IO.
internal static class SearchEventScenarios
{
    internal static IEnumerable<Scenario> Canonical()
    {
        foreach (var scenario in Local())
        {
            var id = scenario.DataProfileId switch
            {
                "S02" => "B35_SearchRareCount",
                "S04" => "B35_SearchDenseCount",
                "S16" => "B35_SearchLineTotal",
                "S18" => "B35_SearchFirstLine",
                _ => null,
            };
            if (id is not null)
                yield return scenario with
                {
                    Id = id,
                };
        }
    }

    internal static IEnumerable<Scenario> Local()
    {
        yield return Case("S01", "No literal matches.");
        yield return Case("S02", "Rare matching lines.");
        yield return Case("S03", "Frequent matching lines.");
        yield return Case("S04", "Dense mixed-case matching lines.");
        yield return Case("S05", "Sparse regex line matches.");
        yield return Case("S06", "Sparse anchored matches.");
        yield return Case("S11", "All source lines match.");
        yield return Case("S13", "Two occurrences on one matching line per seventh file.");
        yield return Case("S15", "One matching file in seven.");
        yield return Case("S16", "Total matching lines across files.", "Sum(r.Bucket)");
        yield return Case("S17", "Two occurrence rows per matching file.");
        yield return Case("S18", "First matching line.", "r.Id", " take 1");
    }

    private static Scenario Case(string id, string description, string field = "Count(*)", string page = "") =>
        new(
            "EP_Search_" + id,
            "Search",
            description + " N classified records, 25 per file. Rare hits begin at line 17 and repeat every 997.",
            $"select {field} as Total from hits.rows() r{page}",
            "core/7",
            FixtureId: "search-events",
            DataProfileId: id
        );

    internal static PreparedFixture Prepare(Scenario scenario, int count)
    {
        var multiplicity = new byte[count];
        for (var i = 0; i < count; ++i)
        {
            var rare = i % 997 == 16;
            var marked = i % 175 == 6;
            multiplicity[i] = scenario.DataProfileId switch
            {
                "S01" => 0,
                "S02" or "S05" or "S06" or "S18" when rare => 1,
                "S03" when !rare && i % 2 == 1 => 1,
                "S04" when !rare => 1,
                "S11" => 1,
                "S13" or "S15" when marked => 1,
                "S16" when i % 25 == 0 => 1,
                "S17" when marked => 2,
                _ => 0,
            };
        }

        return new(
            scenario,
            count,
            ExecutionPlanScenarios.Requirements(scenario, count),
            () => new SearchFixtureProvider(multiplicity)
        );
    }
}

internal sealed class SearchFixtureProvider(byte[] records) : ISchemaProvider
{
    public ISchema GetSchema(string schema) => new SearchFixtureSchema(records);
}

public sealed class SearchFixtureSchema(byte[] records) : SchemaBase("hits", Library())
{
    private static MethodsAggregator Library()
    {
        var methods = new MethodsManager();
        methods.RegisterLibraries(new PerformanceLibrary());
        return new(methods);
    }

    public override SourceDescriptor DescribeSource(
        string name,
        SourceDescribeContext context,
        params object?[] parameters
    ) =>
        base.DescribeSource(name, context, parameters) with
        {
            ExecutionPermissions = SourceExecutionPermissions.ExactCount,
        };

    public override ISchemaTable GetTableByName(
        string name,
        SourceMetadataContext context,
        params object?[] parameters
    ) => new PerformanceTable();

    public override RowSource<T> GetRowSource<T, TArguments>(
        string name,
        SourceExecutionContext context,
        TArguments arguments
    ) => EnsureSourceType<T, PerformanceRow>(name, new ClassifiedRows(records, context.EndWorkToken));

    private sealed class ClassifiedRows(byte[] records, CancellationToken token)
        : RowSource<PerformanceRow>,
            IExactCountSource
    {
        public bool TryGetExactCount(CancellationToken cancellation, out long count)
        {
            long total = 0;
            var remaining = records.AsSpan();
            while (!remaining.IsEmpty)
            {
                cancellation.ThrowIfCancellationRequested();
                var block = remaining[..Math.Min(256, remaining.Length)];
                foreach (var value in block)
                    total += value;
                remaining = remaining[block.Length..];
            }
            count = total;
            return true;
        }

        public override IEnumerable<IReadOnlyList<PerformanceRow>> Chunks => Read().Chunk(256);

        private IEnumerable<PerformanceRow> Read()
        {
            for (var i = 0; i < records.Length; i++)
            {
                if ((i & 255) == 0)
                    token.ThrowIfCancellationRequested();
                for (var j = 0; j < records[i]; j++)
                {
                    var lines = i % 175 == 0 && i + 6 < records.Length ? 1 : 0;
                    yield return new PerformanceRow(i + 1, "", i / 25, null, 0, "", lines, "", [], []);
                }
            }
        }
    }
}
