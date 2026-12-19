using Musoq.Runtime;
using Musoq.Runtime.Tables;
using Musoq.Schema;
using Musoq.Testing.Results;

namespace Musoq.Testing;

public static class QueryCollectionExtensions
{
    public static Table ToTestTable(this IQueryResult<IReadOnlyRow> rows) => new(rows.Columns, rows);

    public static Table RunTable(this CompiledQuery query, CancellationToken token = default) =>
        query.Run(token).ToTestTable();

    public static Table RunTable(this CompiledQuery query, TypedQueryRunOptions options) =>
        query.Run(options).ToTestTable();

    public static Table RunTable(
        this CompiledQuery query,
        QueryProgressOptions progressOptions,
        CancellationToken token = default
    ) => query.Run(progressOptions, token).ToTestTable();

    public static async Task<Table> ToTestTableAsync(this IAsyncQueryResult<IReadOnlyRow> rows)
    {
        var table = new Table(rows.Columns, []);
        await foreach (var row in rows.ConfigureAwait(false))
            table.AddSnapshotRow(row);
        return table;
    }
}
