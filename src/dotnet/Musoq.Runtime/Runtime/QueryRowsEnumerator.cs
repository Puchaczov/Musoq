using System.Collections;
using System.Collections.Generic;
using System.Runtime.ExceptionServices;
using System.Threading;

namespace Musoq.Runtime;

// The single reader owns both lazy acquisition and teardown. Disposing an unopened
// result must not acquire a provider, lease, or cancellation source.
internal sealed class QueryRowsEnumerator<T>(
    Func<CancellationToken, IEnumerator<T>> open,
    CancellationToken token,
    Action? acquire = null,
    Action? release = null,
    Action? onCompleted = null,
    Action<Exception>? onException = null,
    Action? onDisposed = null
) : IEnumerator<T>
{
    private Func<CancellationToken, IEnumerator<T>>? _open = open;
    private IEnumerator<T>? _inner;
    private CancellationTokenSource? _cancellation;
    private bool _acquired;
    private bool _finished;

    public T Current => _inner is { } inner ? inner.Current : throw new InvalidOperationException();
    object? IEnumerator.Current => Current;

    public bool MoveNext()
    {
        if (_finished)
            return false;

        try
        {
            if (_open is { } factory)
                Start(factory);
            if (_inner!.MoveNext())
                return true;
        }
        catch (Exception failure)
        {
            Finish(false, failure);
            if (!_acquired && failure is ObjectDisposedException)
                throw;
            var converted = ExecutionFailureConverter.Convert("RowEnumeration", failure);
            if (ReferenceEquals(converted, failure))
                throw;
            throw converted;
        }

        Finish(false, null);
        return false;
    }

    private void Start(Func<CancellationToken, IEnumerator<T>> factory)
    {
        _open = null;
        token.ThrowIfCancellationRequested();
        acquire?.Invoke();
        _acquired = true;
        _cancellation = token.CanBeCanceled
            ? CancellationTokenSource.CreateLinkedTokenSource(token)
            : new CancellationTokenSource();
        _inner = factory(_cancellation.Token);
    }

    public void Reset() => throw new NotSupportedException();

    public void Dispose() => Finish(true, null);

    private void Finish(bool early, Exception? primary)
    {
        if (_finished)
            return;
        _finished = true;
        _open = null;
        if (!_acquired)
            return;

        var failure = primary;
        if (early)
        {
            try
            {
                _cancellation?.Cancel();
            }
            catch (Exception ex)
            {
                Capture(ref failure, ex, "Cancel");
            }
        }

        try
        {
            _inner?.Dispose();
        }
        catch (Exception ex)
        {
            Capture(ref failure, ex, "Dispose");
        }
        _inner = null;

        try
        {
            if (failure != null)
                onException?.Invoke(failure);
            else if (early)
                onDisposed?.Invoke();
            else
                onCompleted?.Invoke();
        }
        catch (Exception ex)
        {
            Capture(ref failure, ex, "Callback");
        }

        _cancellation?.Dispose();
        _cancellation = null;
        try
        {
            release?.Invoke();
        }
        catch (Exception ex)
        {
            Capture(ref failure, ex, "ReleaseReader");
        }
        if (primary == null && failure != null)
            ExceptionDispatchInfo.Throw(ExecutionFailureConverter.Convert("RowEnumeration", failure));
    }

    private static void Capture(ref Exception? error, Exception failure, string name)
    {
        if (error == null)
            error = failure;
        else
            error.Data["RowEnumeration." + name] = failure;
    }
}
