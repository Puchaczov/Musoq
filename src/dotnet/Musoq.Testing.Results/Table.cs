using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Musoq.Runtime.Tables;
using Musoq.Schema;

namespace Musoq.Testing.Results;

/// <summary>Repeatable, indexable snapshot for tests and explicitly collected benchmarks.</summary>
public sealed partial class Table : IReadOnlyList<Row>, IDisposable
{
    private readonly PagedRowCollection _rows = new();
    private readonly Dictionary<int, Column> _columnsByIndex;

    public Table(string name, Column[] columns)
    {
        ArgumentNullException.ThrowIfNull(columns);
        Name = name;

        _columnsByIndex = new Dictionary<int, Column>(columns.Length);
        _guard = new object();
        _pendingDirectRowShards = null;
        _pendingDirectRowCount = 0;
        _hasPendingRows = false;

        foreach (var column in columns)
        {
            _columnsByIndex.Add(column.ColumnIndex, column);
            ArgumentNullException.ThrowIfNull(column.ColumnName);
        }
    }

    public Table(IEnumerable<ISchemaColumn> columns, IEnumerable<IReadOnlyRow> rows)
        : this(
            "result",
            columns
                .Select(static c =>
                    c as Column ?? new Column(c.ColumnName, c.ColumnType, c.ColumnIndex, c.SourceReadType, c.EnumType)
                )
                .ToArray()
        )
    {
        ArgumentNullException.ThrowIfNull(rows);
        foreach (var row in rows)
            AddSnapshotRow(row);
    }

    internal void AddSnapshotRow(IReadOnlyRow row) => _rows.Add(row as Row ?? new ReadOnlyRow(row));

    private sealed class ReadOnlyRow(IReadOnlyRow row) : Row
    {
        public override int Count => row.Count;

        public override T GetValue<T>(int columnIndex) => row.GetValue<T>(columnIndex);

        public override void VisitColumns<TVisitor>(ref TVisitor visitor) => row.VisitColumns(ref visitor);
    }

    // Existing fixtures use using declarations. Readers are already closed by the constructor.
    public void Dispose() { }

    public string Name { get; }

    public IEnumerable<Column> Columns => _columnsByIndex.Values;

    public Row this[int index]
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get
        {
            FlushPendingRows();
            return _rows[index];
        }
    }

    public IReadOnlyList<Row> Rows
    {
        get
        {
            FlushPendingRows();
            return _rows;
        }
    }

    public IEnumerator<Row> GetEnumerator()
    {
        FlushPendingRows();
        return _rows.GetEnumerator();
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }

    public int Count
    {
        get
        {
            FlushPendingRows();
            return _rows.Count;
        }
    }

    public bool Contains(Row value)
    {
        FlushPendingRows();
        return _rows.Contains(value);
    }

    public bool Contains(Row value, Func<Row, Row, bool> comparer)
    {
        FlushPendingRows();
        ArgumentNullException.ThrowIfNull(comparer);
        foreach (var row in _rows)
            if (comparer(row, value))
                return true;
        return false;
    }
}
