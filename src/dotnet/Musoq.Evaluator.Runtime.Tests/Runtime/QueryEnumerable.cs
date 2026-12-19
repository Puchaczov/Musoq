using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using Musoq.Runtime;

namespace Musoq.Evaluator.Tests.Runtime;

internal sealed class QueryEnumerable<T> : IQueryRows<T>
{
    private readonly Func<CancellationToken, IEnumerable<T>> _rowsFactory;
    private readonly CancellationToken _token;
    private readonly Action? _onCompleted;
    private readonly Action<Exception>? _onException;
    private readonly Action? _onDisposed;
    private int _enumerated;

    public QueryEnumerable(
        Func<CancellationToken, IEnumerable<T>> rowsFactory,
        CancellationToken token,
        Action? onCompleted = null,
        Action<Exception>? onException = null,
        Action? onDisposed = null
    )
    {
        _rowsFactory = rowsFactory ?? throw new ArgumentNullException(nameof(rowsFactory));
        _token = token;
        _onCompleted = onCompleted;
        _onException = onException;
        _onDisposed = onDisposed;
    }

    public IEnumerator<T> GetEnumerator()
    {
        if (Interlocked.Exchange(ref _enumerated, 1) != 0)
            throw new InvalidOperationException("Query rows can be enumerated only once.");
        return new QueryRowsEnumerator<T>(
            t => _rowsFactory(t).GetEnumerator(),
            _token,
            onCompleted: _onCompleted,
            onException: _onException,
            onDisposed: _onDisposed
        );
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
