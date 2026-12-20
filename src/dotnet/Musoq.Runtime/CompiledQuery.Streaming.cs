using System.Collections.Generic;
using System.Threading;
using Musoq.Schema;

namespace Musoq.Runtime;

public partial class CompiledQuery
{
    private int _activeReaders;
    private bool _releaseAfterReaders;

    public IQueryResult<IReadOnlyRow> Run() => Run(CancellationToken.None);

    public IQueryResult<IReadOnlyRow> Run(CancellationToken token) => RunCore(token, null, null);

    public IQueryResult<IReadOnlyRow> Run(QueryProgressOptions progressOptions, CancellationToken token = default)
    {
        ArgumentNullException.ThrowIfNull(progressOptions);
        return RunCore(token, progressOptions, null);
    }

    public IQueryResult<IReadOnlyRow> Run(TypedQueryRunOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        return RunCore(options.CancellationToken, options.QueryProgressOptions, options);
    }

    private IQueryResult<IReadOnlyRow> RunCore(
        CancellationToken token,
        QueryProgressOptions? progressOptions,
        TypedQueryRunOptions? options
    )
    {
        var (stream, context, description) = CaptureStream(token, progressOptions, options);
        if (description != null)
            return new QueryResult<IReadOnlyRow>(
                description.Columns,
                OpenReader(description, static (rows, _) => rows, context),
                this
            );
        return new QueryResult<IReadOnlyRow>(
            stream.ResultColumns,
            OpenReader(stream, static (entry, run) => entry.Stream(run), context),
            this
        );
    }

    /// <summary>Returns a single asynchronous execution. Synchronous operators may block MoveNextAsync.</summary>
    public IAsyncQueryResult<IReadOnlyRow> RunAsync(CancellationToken token = default) =>
        RunAsyncCore(token, null, null);

    public IAsyncQueryResult<IReadOnlyRow> RunAsync(
        QueryProgressOptions progressOptions,
        CancellationToken token = default
    )
    {
        ArgumentNullException.ThrowIfNull(progressOptions);
        return RunAsyncCore(token, progressOptions, null);
    }

    public IAsyncQueryResult<IReadOnlyRow> RunAsync(TypedQueryRunOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        return RunAsyncCore(options.CancellationToken, options.QueryProgressOptions, options);
    }

    private IAsyncQueryResult<IReadOnlyRow> RunAsyncCore(
        CancellationToken token,
        QueryProgressOptions? progressOptions,
        TypedQueryRunOptions? options
    )
    {
        var (stream, context, description) = CaptureStream(token, progressOptions, options);
        return new AsyncQueryResult<IReadOnlyRow>(
            description?.Columns ?? stream.ResultColumns,
            context.CancellationToken,
            Open,
            AcquireReader,
            ReleaseReader,
            Diagnostics.QueryEvents.Log.IsEnabled() ? this : null
        );

        IAsyncEnumerator<IReadOnlyRow> Open(CancellationToken linked)
        {
            if (description != null)
                return AsyncQueryResult<IReadOnlyRow>.Inline(description);
            var run = context.ToRunContext(linked);
            var asyncRows = (stream as IAsyncStreamRunnable<IReadOnlyRow>)?.StreamAsync(run);
            return asyncRows?.GetAsyncEnumerator(linked) ?? AsyncQueryResult<IReadOnlyRow>.Inline(stream.Stream(run));
        }
    }

    private (IRowRunnable Stream, QueryExecutionContext Context, IQueryResult<Tables.Row>? Description) CaptureStream(
        CancellationToken token,
        QueryProgressOptions? progressOptions,
        TypedQueryRunOptions? options
    )
    {
        lock (_runtimeGate)
        {
            var runnable = CurrentRunnable;
            token.ThrowIfCancellationRequested();
            var parameters = options?.TypedParameters ?? CaptureParameterSnapshot(token);
            ValidateRequiredParameters(parameters);
            EnsureDataSourceLifecycleProvider(runnable);
            var context = CaptureExecutionContext(runnable, parameters, token, progressOptions, options);
            try
            {
                return (runnable, context, runnable.Describe(context.ToRunContext()));
            }
            catch (Exception exception)
            {
                throw ExecutionFailureConverter.Convert("Description", exception);
            }
        }
    }

    private void AcquireReader()
    {
        lock (_runtimeGate)
        {
            EnsureNotDisposed();
            _activeReaders++;
        }
    }

    private IEnumerator<T> OpenReader<TState, T>(
        TState state,
        Func<TState, QueryRunContext, IEnumerable<T>> stream,
        QueryExecutionContext context
    )
    {
        return new QueryRowsEnumerator<T>(
            token => stream(state, context.ToRunContext(token)).GetEnumerator(),
            context.CancellationToken,
            AcquireReader,
            ReleaseReader
        );
    }

    private void ReleaseReader()
    {
        lock (_runtimeGate)
        {
            _activeReaders--;
            if (_activeReaders != 0 || !_releaseAfterReaders)
                return;
        }

        ReleaseResources();
    }
}
