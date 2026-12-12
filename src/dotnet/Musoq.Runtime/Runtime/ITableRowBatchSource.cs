using Musoq.Runtime.Tables;

namespace Musoq.Runtime;

public interface ITableRowBatchSource<TRow> : IQueryRows<TRow>
    where TRow : Row
{
    void AddTo(Table table);
}
