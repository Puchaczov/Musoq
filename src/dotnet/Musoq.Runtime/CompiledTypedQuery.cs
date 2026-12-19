using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using Musoq.Runtime.Exceptions;
using Musoq.Schema;
using Musoq.Schema.Exceptions;

namespace Musoq.Runtime;

[DebuggerStepThrough]
public class CompiledTypedQuery<TOut> : IQueryProgressSource
{
    private readonly ITypedRunnable<TOut> _runnable;
    private readonly TypedRunState _runState;

    public CompiledTypedQuery(ITypedRunnable<TOut> runnable)
    {
        _runnable = runnable ?? throw QueryExecutionException.ForNullRunnable();
        var parameterizedRunnable = runnable as IParameterizedRunnable;
        _runState = new TypedRunState(
            parameterizedRunnable?.ParameterDefinitions,
            (runnable as ITypedParameterizedRunnable)?.TypedParameters
        );
    }

    public event QueryPhaseEventHandler PhaseChanged
    {
        add => _runState.AddPhaseChanged(value);
        remove => _runState.RemovePhaseChanged(value);
    }

    public event DataSourceEventHandler DataSourceProgress
    {
        add => _runState.AddDataSourceProgress(value);
        remove => _runState.RemoveDataSourceProgress(value);
    }

    public event QueryProgressEventHandler QueryProgress
    {
        add => _runState.AddQueryProgress(value);
        remove => _runState.RemoveQueryProgress(value);
    }

    /// <summary>Gets parameter slots that retain their concrete types.</summary>
    public TypedParameterValues TypedParameters => _runState.TypedParameters;

    public IReadOnlyList<ScriptParameterDefinition> ParameterDefinitions => _runState.ParameterDefinitions;

    public IReadOnlyList<ScriptParameterContract> ParameterContracts => _runState.ParameterContracts;

    public IReadOnlyList<ScriptParameterDefinition> RequiredParameters => _runState.RequiredParameters;

    public IQueryResult<TOut> Run()
    {
        return Run(CancellationToken.None);
    }

    public IQueryResult<TOut> Run(CancellationToken token)
    {
        return Run(_runState.CreateOptions(token));
    }

    public IQueryResult<TOut> Run(TypedQueryRunOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var token = options.CancellationToken;
        if (token.IsCancellationRequested)
            throw new OperationCanceledException("Query execution was cancelled before it started.", token);

        var preparedOptions = CaptureOptions(options);
        return new QueryResult<TOut>(_runnable.ResultColumns, () => OpenTyped(preparedOptions));
    }

    public IAsyncQueryResult<TOut> RunAsync(CancellationToken token = default) =>
        RunAsync(_runState.CreateOptions(token));

    public IAsyncQueryResult<TOut> RunAsync(TypedQueryRunOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        options.CancellationToken.ThrowIfCancellationRequested();
        var captured = CaptureOptions(options);
        var context = _runnable is IAsyncStreamRunnable<TOut> ? CaptureAsyncContext(captured) : null;
        return new AsyncQueryResult<TOut>(_runnable.ResultColumns, captured.CancellationToken, Open);

        IAsyncEnumerator<TOut> Open(CancellationToken linked)
        {
            if (context != null && _runnable is IAsyncStreamRunnable<TOut> native)
            {
                var run = (context with { CancellationToken = linked }).ToRunContext();
                if (native.StreamAsync(run) is { } rows)
                    return rows.GetAsyncEnumerator(linked);
            }
            var invocation = new TypedQueryRunOptions(
                linked,
                captured.TypedParameters,
                captured.PhaseChanged,
                captured.DataSourceProgress,
                captured.QueryProgress,
                captured.QueryProgressOptions
            )
            {
                DataSourceWarnings = captured.DataSourceWarnings,
            };
            return AsyncQueryResult<TOut>.Inline(_runnable.Run(invocation));
        }
    }

    private QueryExecutionContext CaptureAsyncContext(TypedQueryRunOptions options)
    {
        var context = QueryExecutionContext.Capture(
            _runnable,
            options.TypedParameters,
            options.CancellationToken,
            options.PhaseChanged,
            options.DataSourceProgress,
            options.QueryProgress,
            options.QueryProgressOptions
        );
        return context with
        {
            Binding = context.Binding with
            {
                Provider = Musoq.Schema.DataSources.DataSourceLifecycle.WrapProvider(context.Binding.Provider),
            },
            DataSourceWarnings = options.DataSourceWarnings,
        };
    }

    private TypedQueryRunOptions CaptureOptions(TypedQueryRunOptions options)
    {
        ArgumentNullException.ThrowIfNull(options.TypedParameters);
        return options;
    }

    private IEnumerator<TOut> OpenTyped(TypedQueryRunOptions options)
    {
        options.CancellationToken.ThrowIfCancellationRequested();
        try
        {
            var rows =
                _runnable.Run(options) ?? throw new InvalidOperationException("Query execution returned null result.");
            return new ConfiguredTypedRunEnumerator(rows.GetEnumerator());
        }
        catch (Exception error)
        {
            throw ExecutionFailureConverter.Convert("Execution", error);
        }
    }

    private sealed class ConfiguredTypedRunEnumerator(IEnumerator<TOut> inner) : IEnumerator<TOut>
    {
        private int _disposed;

        public TOut Current => inner.Current;

        object? System.Collections.IEnumerator.Current => Current;

        public bool MoveNext()
        {
            try
            {
                return inner.MoveNext();
            }
            catch (ScriptParameterBindingException ex)
            {
                throw QueryExecutionException.ForScriptParameterBinding(ex);
            }
            catch (DataSourceLifecycleException ex)
            {
                throw QueryExecutionException.ForDataSourceFailure(ex);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (QueryExecutionException)
            {
                throw;
            }
            catch (Exception ex)
            {
                throw ExecutionFailureConverter.Convert("RowEnumeration", ex);
            }
        }

        public void Reset()
        {
            try
            {
                inner.Reset();
            }
            catch (DataSourceLifecycleException ex)
            {
                throw QueryExecutionException.ForDataSourceFailure(ex);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (QueryExecutionException)
            {
                throw;
            }
            catch (Exception ex)
            {
                throw ExecutionFailureConverter.Convert("RowEnumeration", ex);
            }
        }

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) != 0)
                return;

            try
            {
                inner.Dispose();
            }
            catch (DataSourceLifecycleException ex)
            {
                throw QueryExecutionException.ForDataSourceFailure(ex);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (QueryExecutionException)
            {
                throw;
            }
            catch (Exception ex)
            {
                throw ExecutionFailureConverter.Convert("RowEnumeration", ex);
            }
        }
    }
}
