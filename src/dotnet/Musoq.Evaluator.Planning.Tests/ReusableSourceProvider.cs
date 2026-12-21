using System;
using System.Collections.Generic;
using System.Linq;
using Musoq.Plugins;
using Musoq.Schema;
using Musoq.Schema.DataSources;
using Musoq.Schema.Managers;
using Musoq.Schema.Optimization;

namespace Musoq.Evaluator.Tests;

public sealed record ReusableRow(int? Value, int Key = 0, int Id = 0)
{
    public decimal? Amount => Value;
    public int Reads { get; private set; }
    public int? Changing
    {
        get
        {
            Reads++;
            return Value;
        }
    }
}

internal sealed class ReusableSourceProvider : SchemaBase, ISchemaProvider
{
    internal ReusableSourceProvider()
        : base("reuse", Library()) { }

    private int _openings;
    public int Openings => System.Threading.Volatile.Read(ref _openings);
    public bool Permitted { get; init; } = true;
    public string ReuseKey { get; init; } = "lookup";
    public bool Replayable { get; init; } = true;
    public Action? OnOpen { get; set; }
    public ReusableRow[] Outer { get; init; } = [new(null), new(-2), new(1), new(2), new(5)];
    public ReusableRow[] Inner { get; set; } = [new(null), new(1), new(1), new(3)];

    public ISchema GetSchema(string schema) => this;

    public override ISchemaTable GetTableByName(
        string name,
        SourceMetadataContext context,
        params object?[] parameters
    ) => new ReusableTable();

    public override SourcePlanResult TryPlanSource(string name, SourcePlanRequest request, params object?[] parameters)
    {
        var result = SourcePlanResult.RejectAll(request);
        if (name != "lookup")
            return result;
        var replay = Replayable ? RowStreamReplayability.Replayable : RowStreamReplayability.Unknown;
        return result with
        {
            Replayability = replay,
            ExecutionPlan = result.ExecutionPlan with { Replayability = replay },
            EnumerationReuseKey = Permitted ? ReuseKey : null,
        };
    }

    public override RowSource<T> GetRowSource<T, TArguments>(
        string name,
        SourceExecutionContext context,
        TArguments arguments
    )
    {
        if (name == "lookup")
        {
            System.Threading.Interlocked.Increment(ref _openings);
            OnOpen?.Invoke();
        }
        return EnsureSourceType<T, ReusableRow>(name, new Rows(name == "lookup" ? Inner : Outer));
    }

    private sealed class Rows(ReusableRow[] rows) : RowSource<ReusableRow>
    {
        public override IEnumerable<IReadOnlyList<ReusableRow>> Chunks => [rows];
    }

    private sealed class ReusableTable : ISchemaTable
    {
        public ISchemaColumn[] Columns { get; } =
        [
            new SchemaColumn(nameof(ReusableRow.Value), 0, typeof(int?)),
            new SchemaColumn(nameof(ReusableRow.Key), 1, typeof(int)),
            new SchemaColumn(nameof(ReusableRow.Id), 2, typeof(int)),
            new SchemaColumn(nameof(ReusableRow.Amount), 3, typeof(decimal?)),
            new SchemaColumn(nameof(ReusableRow.Changing), 4, typeof(int?), ColumnStability.Volatile),
        ];

        public SchemaTableMetadata Metadata { get; } = new(typeof(ReusableRow));

        public ISchemaColumn? GetColumnByName(string name) =>
            Columns.SingleOrDefault(column => column.ColumnName == name);

        public ISchemaColumn[] GetColumnsByName(string name) =>
            Columns.Where(column => column.ColumnName == name).ToArray();
    }

    private static MethodsAggregator Library()
    {
        var methods = new MethodsManager();
        methods.RegisterLibraries(new LibraryBase());
        return new MethodsAggregator(methods);
    }
}
