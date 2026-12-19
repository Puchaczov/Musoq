using System.Collections.Generic;
using Musoq.Schema;

namespace Musoq.Runtime;

/// <summary>Receives one query result in column order without retaining rows.</summary>
public interface IQueryValueConsumer : IColumnValueVisitor
{
    /// <summary>Receives column metadata once, including for empty results.</summary>
    void Begin(IReadOnlyList<ISchemaColumn> columns) { }

    /// <summary>Returns false to end the read after this row.</summary>
    bool EndRow();
}
