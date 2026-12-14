using Musoq.Plugins;
using Musoq.Plugins.Attributes;
using Musoq.Schema;
using Musoq.Schema.DataSources;
using Musoq.Schema.Managers;
using Musoq.Schema.Optimization;

namespace Musoq.Benchmarks.Scenarios;

public sealed class LegacyFunctions : LibraryBase
{
    [BindableMethod]
    public int OverlapStart(int a, int b, int c, int d) => 101;

    [BindableMethod]
    public int OverlapEnd(int a, int b, int c, int d) => 102;

    [BindableMethod]
    public int OverlapDuration(int a, int b, int c, int d) => 103;

    [BindableMethod]
    public int Interval(int a, int b) => 104;

    [BindableMethod]
    public int Duration(int a) => 105;

    [BindableMethod]
    public int Intersection(int a, int b) => 106;

    [BindableMethod]
    public int Difference(int a, int b) => 107;

    [BindableMethod]
    public bool IsEmpty(int a) => true;
}

public readonly record struct LegacyRow(int Id, DateTime StartTime, DateTime EndTime, int? Optional);

public sealed class LegacyRows : RowSource<LegacyRow>
{
    public override IEnumerable<IReadOnlyList<LegacyRow>> Chunks
    {
        get
        {
            for (int i = 0; i < 64; i++)
                yield return new LegacyRow[]
                {
                    new(i, DateTime.UnixEpoch.AddDays(i), DateTime.UnixEpoch.AddDays(i + 2), i % 2 == 0 ? i : null),
                };
        }
    }
}

public sealed class LegacyProvider : ISchemaProvider
{
    public ISchema GetSchema(string schema) => new LegacySchema();
}

public sealed class LegacySchema() : SchemaBase("legacy", CreateLibrary())
{
    private static MethodsAggregator CreateLibrary()
    {
        var methods = new MethodsManager();
        methods.RegisterLibraries(new LegacyFunctions());
        return new(methods);
    }

    public override ISchemaTable GetTableByName(
        string name,
        SourceMetadataContext context,
        params object?[] parameters
    ) =>
        new FixtureTable(
            typeof(LegacyRow),
            [
                new SchemaColumn(nameof(LegacyRow.Id), 0, typeof(int)),
                new SchemaColumn(nameof(LegacyRow.StartTime), 1, typeof(DateTime)),
                new SchemaColumn(nameof(LegacyRow.EndTime), 2, typeof(DateTime)),
                new SchemaColumn(nameof(LegacyRow.Optional), 3, typeof(int?)),
            ]
        );

    public override RowSource<T> GetRowSource<T, TArguments>(
        string name,
        SourceExecutionContext context,
        TArguments arguments
    ) => EnsureSourceType<T, LegacyRow>(name, new LegacyRows());
}
