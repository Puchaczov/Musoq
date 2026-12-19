using System.Collections.Generic;
using System.Threading;

namespace Musoq.Runtime;

internal sealed class QueryRowsScope<T> : IDisposable
{
    private readonly Action? _onCompleted;
    private readonly Action<Exception>? _onException;
    private readonly Action? _onDisposed;
    private readonly Action? _release;
    private int _state;

    public QueryRowsScope(
        IEnumerable<T> rows,
        CancellationTokenSource cancellation,
        Action? onCompleted,
        Action<Exception>? onException,
        Action? onDisposed,
        Action? release = null
    )
    {
        Rows = rows ?? throw new ArgumentNullException(nameof(rows));
        Cancellation = cancellation ?? throw new ArgumentNullException(nameof(cancellation));
        _onCompleted = onCompleted;
        _onException = onException;
        _onDisposed = onDisposed;
        _release = release;
    }

    public IEnumerable<T> Rows { get; }

    public CancellationTokenSource Cancellation { get; }

    private void Release()
    {
        Cancellation.Dispose();
        _release?.Invoke();
    }

    public void Complete()
    {
        if (Interlocked.Exchange(ref _state, 1) != 0)
            return;

        try
        {
            _onCompleted?.Invoke();
        }
        finally
        {
            Release();
        }
    }

    public void Fail(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);
        if (Interlocked.Exchange(ref _state, 1) != 0)
            return;

        try
        {
            _onException?.Invoke(exception);
        }
        finally
        {
            Release();
        }
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _state, 1) != 0)
            return;

        try
        {
            Cancellation.Cancel();
            _onDisposed?.Invoke();
        }
        finally
        {
            Release();
        }
    }

    public void DisposeEnumerator(IDisposable enumerator)
    {
        ArgumentNullException.ThrowIfNull(enumerator);
        if (Interlocked.Exchange(ref _state, 1) != 0)
            return;

        try
        {
            Cancellation.Cancel();
            _onDisposed?.Invoke();
        }
        finally
        {
            try
            {
                enumerator.Dispose();
            }
            finally
            {
                Release();
            }
        }
    }
}
