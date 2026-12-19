using System.Collections;
using System.Collections.Generic;
using System.Threading;
using Musoq.Schema;

namespace Musoq.Runtime;

internal sealed class QueryResult<T>(IReadOnlyList<ISchemaColumn> columns, Func<IEnumerator<T>> open) : IQueryResult<T>
{
    private Func<IEnumerator<T>>? _open = open;
    public IReadOnlyList<ISchemaColumn> Columns => columns;

    public IEnumerator<T> GetEnumerator()
    {
        var start = Interlocked.Exchange(ref _open, null);
        if (start == null)
            throw new InvalidOperationException("Query results can be enumerated only once.");

        return new Reader(start);
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    // Claim a single reader on GetEnumerator, but acquire its execution resources only on first demand.
    private sealed class Reader(Func<IEnumerator<T>> openReader) : IEnumerator<T>
    {
        private Func<IEnumerator<T>>? _start = openReader;
        private IEnumerator<T>? _inner;

        public T Current => _inner is { } inner ? inner.Current : throw new InvalidOperationException();
        object? IEnumerator.Current => Current;

        public bool MoveNext()
        {
            if (_start is { } start)
            {
                _start = null;
                _inner = start();
            }

            return _inner != null && _inner.MoveNext();
        }

        public void Dispose()
        {
            _start = null;
            var inner = _inner;
            _inner = null;
            inner?.Dispose();
        }

        public void Reset() => throw new NotSupportedException();
    }
}
