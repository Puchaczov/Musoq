using System.Collections.Generic;
using Musoq.Runtime.Tables;
using Musoq.Schema;

namespace Musoq.Runtime.Diagnostics;

public sealed class QueryProfileResult : TypedQueryProfileResult<IReadOnlyRow>
{
    internal QueryProfileResult(
        IReadOnlyList<ISchemaColumn> columns,
        string? queryId,
        Func<QueryProfileRecorder, IEnumerator<Row>> open,
        bool emitTelemetry,
        IDisposable? owned,
        object query
    )
        : base(columns, queryId, open, static row => row, emitTelemetry, owned, query) { }

    internal QueryProfileResult Drain()
    {
        using var reader = Rows.GetEnumerator();
        while (reader.MoveNext()) { }
        return this;
    }
}
