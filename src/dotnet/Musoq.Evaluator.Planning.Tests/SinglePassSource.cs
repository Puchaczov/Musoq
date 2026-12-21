using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Plugins;
using Musoq.Schema;
using Musoq.Schema.DataSources;
using Musoq.Schema.Managers;

namespace Musoq.Evaluator.Tests;

internal class SinglePassSource<TRow>(TRow[] rows, params ISchemaColumn[] columns)
    : SchemaBase("bench", Library()),
        ISchemaProvider,
        ISchemaTable
{
    public int Opens { get; private set; }

    public ISchema GetSchema(string name) => this;

    public ISchemaColumn[] Columns { get; } = columns;
    public int Disposals { get; private set; }
    public Action? OnChunk { get; init; }
    public SchemaTableMetadata Metadata { get; } = new(typeof(TRow));

    public ISchemaColumn? GetColumnByName(string name) => Columns.SingleOrDefault(c => c.ColumnName == name);

    public ISchemaColumn[] GetColumnsByName(string name) => Columns.Where(c => c.ColumnName == name).ToArray();

    public override ISchemaTable GetTableByName(
        string name,
        SourceMetadataContext context,
        params object?[] parameters
    ) => this;

    public override RowSource<T> GetRowSource<T, TArguments>(
        string name,
        SourceExecutionContext context,
        TArguments arguments
    )
    {
        Opens++;
        return EnsureSourceType<T, TRow>(name, new Events(rows, this));
    }

    private sealed class Events(TRow[] rows, SinglePassSource<TRow> owner) : RowSource<TRow>
    {
        private bool _started;
        public override IEnumerable<IReadOnlyList<TRow>> Chunks
        {
            get
            {
                Assert.IsFalse(_started);
                _started = true;
                try
                {
                    foreach (var chunk in rows.Chunk(31))
                    {
                        owner.OnChunk?.Invoke();
                        yield return chunk;
                    }
                }
                finally
                {
                    owner.Disposals++;
                }
            }
        }
    }

    private static MethodsAggregator Library()
    {
        var methods = new MethodsManager();
        methods.RegisterLibraries(new LibraryBase());
        return new MethodsAggregator(methods);
    }
}
