using System.Collections;
using System.Collections.Generic;
using Musoq.Runtime.Tables;
using Musoq.Schema;

namespace Musoq.Runtime;

/// <summary>Immutable output schema shared by executions of the same projection.</summary>
public sealed class ResultColumns : IReadOnlyList<ISchemaColumn>
{
    private readonly Column[] _columns;

    public ResultColumns(params Column[] columns)
    {
        ArgumentNullException.ThrowIfNull(columns);
        _columns = (Column[])columns.Clone();
        for (var index = 0; index < _columns.Length; index++)
        {
            ArgumentNullException.ThrowIfNull(_columns[index]);
            if (_columns[index].ColumnIndex != index)
                throw new ArgumentException("Result columns must follow their zero-based ordinals.", nameof(columns));
        }
    }

    public ISchemaColumn this[int index] => _columns[index];
    public int Count => _columns.Length;

    public IEnumerator<ISchemaColumn> GetEnumerator() => ((IEnumerable<ISchemaColumn>)_columns).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
