using System.Collections;
using System.Collections.Generic;
using System.Threading;
using Musoq.Schema;

namespace Musoq.Runtime;

internal sealed class QueryResult<T>(IReadOnlyList<ISchemaColumn> columns, IEnumerator<T> reader) : IQueryResult<T>
{
    private IEnumerator<T>? _reader = reader;
    public IReadOnlyList<ISchemaColumn> Columns => columns;

    internal QueryResult(IReadOnlyList<ISchemaColumn> columns, IEnumerator<T> reader, object query)
        : this(columns, Diagnostics.ExecutionTrace.Observe(reader, query)) { }

    public QueryResult(IReadOnlyList<ISchemaColumn> columns, Func<IEnumerator<T>> open)
        : this(columns, new QueryRowsEnumerator<T>(_ => open(), default)) { }

    public IEnumerator<T> GetEnumerator() =>
        Interlocked.Exchange(ref _reader, null)
        ?? throw new InvalidOperationException("Query results can be enumerated only once.");

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
