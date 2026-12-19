using Musoq.Runtime.Tables;
using Musoq.Schema;

namespace Musoq.Testing.Results;

public sealed partial class Table
{
    /// <summary>Copies the selected row on first edit. Other rows retain their native read-only representation.</summary>
    public Row EditRow(int index)
    {
        FlushPendingRows();
        if (_rows[index] is EditableRow editable)
            return editable;
        var copy = new EditableRow(_rows[index]);
        _rows[index] = copy;
        return copy;
    }

    private sealed class EditableRow : Row, IColumnValueVisitor
    {
        private readonly ICell[] _values;

        internal EditableRow(IReadOnlyRow original)
        {
            _values = new ICell[original.Count];
            var builder = this;
            original.VisitColumns(ref builder);
        }

        public override int Count => _values.Length;

        void IColumnValueVisitor.Visit<T>(int columnIndex, in T value) => _values[columnIndex] = new Cell<T>(value);

        public override T GetValue<T>(int columnIndex) => _values[columnIndex].Read<T>();

        public override void AssignValue<T>(int columnNumber, T value)
        {
            if (_values[columnNumber] is not Cell<T> cell)
                throw new InvalidOperationException("The assigned value has a different column type.");
            cell.Value = value;
        }

        public override void VisitColumns<TVisitor>(ref TVisitor visitor)
        {
            for (var i = 0; i < Count; i++)
                _values[i].Visit(i, ref visitor);
        }

        private interface ICell
        {
            T Read<T>();
            void Visit<TVisitor>(int index, ref TVisitor visitor)
                where TVisitor : IColumnValueVisitor, allows ref struct;
        }

        private sealed class Cell<TValue>(TValue value) : ICell
        {
            public TValue Value = value;

            public T Read<T>() => TypedColumnRead.Read<T, TValue>(Value);

            public void Visit<TVisitor>(int index, ref TVisitor visitor)
                where TVisitor : IColumnValueVisitor, allows ref struct => visitor.Visit(index, in Value);
        }
    }
}
