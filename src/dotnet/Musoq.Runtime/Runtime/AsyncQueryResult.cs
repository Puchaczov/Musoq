using System.Collections.Generic;
using System.Runtime.ExceptionServices;
using System.Threading;
using System.Threading.Tasks;
using Musoq.Schema;

namespace Musoq.Runtime;

internal sealed class AsyncQueryResult<T>(
    IReadOnlyList<ISchemaColumn> columns,
    CancellationToken invocationToken,
    Func<CancellationToken, IAsyncEnumerator<T>> open,
    Action? acquire = null,
    Action? release = null,
    object? query = null
) : IAsyncQueryResult<T>
{
    private Func<CancellationToken, IAsyncEnumerator<T>>? _open = open;
    public IReadOnlyList<ISchemaColumn> Columns => columns;

    public IAsyncEnumerator<T> GetAsyncEnumerator(CancellationToken cancellationToken = default)
    {
        var factory =
            Interlocked.Exchange(ref _open, null)
            ?? throw new InvalidOperationException("Query results can be enumerated only once.");
        var reader = new Reader(factory, invocationToken, cancellationToken, acquire, release);
        return query == null ? reader : Diagnostics.ExecutionTrace.Observe(reader, query);
    }

    internal static IAsyncEnumerator<T> Inline(IEnumerable<T> rows) => new InlineReader(rows.GetEnumerator());

    private sealed class InlineReader(IEnumerator<T> reader) : IAsyncEnumerator<T>
    {
        public T Current => reader.Current;

        public ValueTask<bool> MoveNextAsync() => ValueTask.FromResult(reader.MoveNext());

        public ValueTask DisposeAsync()
        {
            reader.Dispose();
            return ValueTask.CompletedTask;
        }
    }

    private sealed class Reader(
        Func<CancellationToken, IAsyncEnumerator<T>> factory,
        CancellationToken invocation,
        CancellationToken enumeration,
        Action? acquire,
        Action? release
    ) : IAsyncEnumerator<T>
    {
        private CancellationTokenSource? _cancellation;
        private IAsyncEnumerator<T>? _inner;

        // Without caller tokens, only teardown can cancel the private source.
        private readonly bool _canCancelRead = invocation.CanBeCanceled || enumeration.CanBeCanceled;
        private bool _acquired;
        private bool _finished;
        public T Current { get; private set; } = default!;

        public ValueTask<bool> MoveNextAsync()
        {
            if (_finished)
                return ValueTask.FromResult(false);
            try
            {
                var reader = _inner ?? Open();
                if (_canCancelRead)
                    _cancellation!.Token.ThrowIfCancellationRequested();

                // A chunk can supply many rows without another asynchronous read.
                // Consume each ValueTask once, including source-backed completions.
                var next = reader.MoveNextAsync();
                if (!next.IsCompletedSuccessfully)
                    return AwaitMoveAsync(next);
                if (next.Result)
                {
                    if (_canCancelRead)
                        _cancellation!.Token.ThrowIfCancellationRequested();
                    Current = reader.Current;
                    return ValueTask.FromResult(true);
                }
            }
            catch (Exception error)
            {
                return FinishReadAsync(error);
            }
            return FinishReadAsync(null);
        }

        private IAsyncEnumerator<T> Open()
        {
            invocation.ThrowIfCancellationRequested();
            enumeration.ThrowIfCancellationRequested();
            acquire?.Invoke();
            _acquired = true;
            _cancellation = CancellationTokenSource.CreateLinkedTokenSource(invocation, enumeration);
            return _inner = factory(_cancellation.Token);
        }

        private async ValueTask<bool> AwaitMoveAsync(ValueTask<bool> next)
        {
            try
            {
                if (await next.ConfigureAwait(false))
                {
                    _cancellation!.Token.ThrowIfCancellationRequested();
                    Current = _inner!.Current;
                    return true;
                }
            }
            catch (Exception error)
            {
                return await FinishReadAsync(error).ConfigureAwait(false);
            }
            return await FinishReadAsync(null).ConfigureAwait(false);
        }

        private async ValueTask<bool> FinishReadAsync(Exception? error)
        {
            await FinishAsync(error is not null, error).ConfigureAwait(false);
            if (error is not null)
                ExceptionDispatchInfo.Throw(
                    !_acquired && error is ObjectDisposedException
                        ? error
                        : ExecutionFailureConverter.Convert("AsyncRowEnumeration", error)
                );
            return false;
        }

        public ValueTask DisposeAsync() => FinishAsync(true, null);

        private async ValueTask FinishAsync(bool cancel, Exception? primary)
        {
            if (_finished)
                return;
            _finished = true;
            Current = default!;
            Exception? error = primary;
            try
            {
                if (cancel && _cancellation != null)
                    await _cancellation.CancelAsync().ConfigureAwait(false);
            }
            catch (Exception failure)
            {
                Capture(ref error, failure, "Cancel");
            }
            try
            {
                if (_inner != null)
                    await _inner.DisposeAsync().ConfigureAwait(false);
            }
            catch (Exception failure)
            {
                Capture(ref error, failure, "Dispose");
            }
            _inner = null;
            _cancellation?.Dispose();
            try
            {
                if (_acquired)
                    release?.Invoke();
            }
            catch (Exception failure)
            {
                Capture(ref error, failure, "Release");
            }
            if (primary == null && error != null)
                ExceptionDispatchInfo.Throw(ExecutionFailureConverter.Convert("AsyncRowEnumeration", error));
        }

        private static void Capture(ref Exception? error, Exception failure, string name)
        {
            if (error == null)
                error = failure;
            else
                error.Data["AsyncRowEnumeration." + name] = failure;
        }
    }
}
