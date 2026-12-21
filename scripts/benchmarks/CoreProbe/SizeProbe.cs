using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text.Json;

namespace CoreProbe;

[StructLayout(LayoutKind.Sequential, Size = 256)]
public readonly record struct WideRow(int Id, int Value);

public readonly record struct ThinRow(int Id, int Value, long Tag = 0);

[StructLayout(LayoutKind.Sequential, Size = 256)]
public readonly record struct NullableWide(int? Id, int Value);

internal sealed class SizeProbe(string shape, string choice) : SchemaBase("bench", Program.Library()), ISchemaProvider
{
    private const int LeftCount = 20000;
    private const int RightCount = 60000;
    private readonly WideRow[] _left = Enumerable.Range(0, LeftCount).Select(i => new WideRow(i, i)).ToArray();
    private readonly ThinRow[] _thin = Enumerable.Range(0, LeftCount).Select(i => new ThinRow(i, i)).ToArray();
    private readonly NullableWide[] _nullable = Enumerable
        .Range(0, LeftCount)
        .Select(i => new NullableWide(i % 5 == 0 ? null : i, i))
        .ToArray();
    private readonly ThinRow[] _right = Enumerable
        .Range(0, RightCount)
        .Select(i => new ThinRow(shape == "skew" && i < 30000 ? 2 : i, i))
        .ToArray();

    public ISchema GetSchema(string name) => this;

    public override ISchemaTable GetTableByName(string name, SourceMetadataContext context, params object?[] parameters)
    {
        var id = new SchemaColumn("Id", 0, typeof(int));
        var value = new SchemaColumn("Value", 1, typeof(int));
        if (name == "thin" || shape == "equal")
            return new Table<ThinRow>(id, value);
        return shape == "nullable"
            ? new Table<NullableWide>(new SchemaColumn("Id", 0, typeof(int?)), value)
            : new Table<WideRow>(id, value);
    }

    public override SourcePlanResult TryPlanSource(string name, SourcePlanRequest request, params object?[] parameters)
    {
        var left = name == "wide";
        var rows = left ? LeftCount : RightCount;
        var estimate =
            shape == "uncertain" ? CardinalityEstimate.Bounded(0, rows, 0.2)
            : left && choice == "right" ? CardinalityEstimate.Unknown()
            : CardinalityEstimate.Exact(rows);
        var plan = SourcePlanResult.RejectAll(request) with { Cardinality = estimate };
#if KEY_STATISTICS
        if (choice == "auto")
        {
            var stats =
                !left
                    ? SourceKeyStatistics.ForRows<ThinRow>(
                        "Id",
                        shape == "skew" ? 30001 : RightCount,
                        duplicateKeys: shape == "skew" ? 1 : 0
                    )
                : shape == "equal" ? SourceKeyStatistics.ForRows<ThinRow>("Id", LeftCount)
                : shape == "nullable" ? SourceKeyStatistics.ForRows<NullableWide>("Id", 16000, 4000)
                : SourceKeyStatistics.ForRows<WideRow>("Id", LeftCount);
            return plan with { KeyStatistics = stats };
        }
#endif
        return plan;
    }

    public override RowSource<T> GetRowSource<T, TArguments>(
        string name,
        SourceExecutionContext context,
        TArguments arguments
    )
    {
        if (name == "thin")
            return EnsureSourceType<T, ThinRow>(name, new Single<ThinRow>(_right));
        if (shape == "equal")
            return EnsureSourceType<T, ThinRow>(name, new Single<ThinRow>(_thin));
        if (shape == "nullable")
            return EnsureSourceType<T, NullableWide>(name, new Single<NullableWide>(_nullable));
        return EnsureSourceType<T, WideRow>(name, new Single<WideRow>(_left));
    }

    private sealed class Single<T>(T[] data) : RowSource<T>
    {
        public override IEnumerable<IReadOnlyList<T>> Chunks { get; } = [data];
    }

    public static void Run()
    {
        Program.Verify(Unsafe.SizeOf<WideRow>(), 256);
        Program.Verify(Unsafe.SizeOf<ThinRow>(), 16);
        foreach (var shape in new[] { "wide", "projected", "equal", "skew", "nullable", "uncertain" })
        {
            foreach (var side in shape == "uncertain" ? new[] { "auto" } : new[] { "auto", "left", "right" })
                new SizeProbe(shape, side).Compare();
        }
    }

    private void Compare()
    {
        var name = shape + "-" + choice;
        var projected = shape == "projected";
        var sql =
            "select "
            + (projected ? "" : "w.Value as A,")
            + "n.Value as B from bench.wide() w inner join bench.thin() n on w.Id=n.Id";
        var inspect = InstanceCreator.CompileForInspection(sql, "InspectSize", this, Program.Logger);
        var plan = inspect.PhysicalPlanText;
        var left = plan.Contains("[build: w.Id]", StringComparison.Ordinal);
        if (
            !left && !plan.Contains("[build: n.Id]", StringComparison.Ordinal)
            || choice != "auto" && (choice == "left") != left
        )
            throw new InvalidOperationException(plan);
        using var query = InstanceCreator.CompileForExecution(sql, "Size", this, Program.Logger);
        var expected = _right
            .Where(n => n.Id < LeftCount && (shape != "nullable" || n.Id % 5 != 0))
            .Select(n => (projected ? 0 : n.Id, n.Value))
            .Order()
            .ToArray();
        var actual = query
            .Run()
            .Select(r => (projected ? 0 : r.GetValue<int>(0), r.GetValue<int>(projected ? 0 : 1)))
            .Order()
            .ToArray();
        if (!expected.SequenceEqual(actual))
            throw new InvalidOperationException(name);
        long Read()
        {
            long sum = 0;
            foreach (var row in query.Run())
                sum += projected ? row.GetValue<int>(0) : (long)row.GetValue<int>(0) + row.GetValue<int>(1);
            return sum;
        }
        Program.Measure(name, Read, expected.Sum(p => (long)p.Item1 + p.Value), 3);
        var start = GC.GetTotalMemory(true);
        using var reader = query.Run().GetEnumerator();
        if (!reader.MoveNext())
            throw new InvalidOperationException(name);
        var retained = GC.GetTotalMemory(true) - start;
        var buildRows = left
            ? shape == "nullable"
                ? 16000
                : LeftCount
            : RightCount;
        var distinct = left ? buildRows : _right.Select(r => r.Id).Distinct().Count();
        var storage = inspect
            .GeneratedCSharpCode.Split('\n')
            .Where(l => l.Contains("Hash = new Dictionary", StringComparison.Ordinal))
            .Select(l => l.Trim())
            .ToArray();
        var reason = inspect
            .PlanningText.Split('\n')
            .Where(l => l.Contains("RetainedHash", StringComparison.Ordinal))
            .ToArray();
        Console.WriteLine(
            JsonSerializer.Serialize(
                new
                {
                    name,
                    build = left ? "left" : "right",
                    buildRows,
                    distinct,
                    retained,
                    storage,
                    reason,
                    plan,
                }
            )
        );
        GC.KeepAlive(reader);
    }
}
