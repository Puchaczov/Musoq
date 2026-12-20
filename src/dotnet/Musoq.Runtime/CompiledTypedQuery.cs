using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using Musoq.Runtime.Exceptions;
using Musoq.Schema;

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

        var context = CaptureContext(options, guardAsyncSource: false);
        QueryRunContext? run = null;
        return new QueryResult<TOut>(
            _runnable.ResultColumns,
            new QueryRowsEnumerator<TOut>(
                linked =>
                {
                    run = context.ToRunContext(linked);
                    return _runnable.Stream(run).GetEnumerator();
                },
                token,
                release: context.QueryProgress == null ? null : () => run?.CompleteQueryProgress()
            ),
            this
        );
    }

    public IAsyncQueryResult<TOut> RunAsync(CancellationToken token = default) =>
        RunAsync(_runState.CreateOptions(token));

    public IAsyncQueryResult<TOut> RunAsync(TypedQueryRunOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        options.CancellationToken.ThrowIfCancellationRequested();
        var context = CaptureContext(options, guardAsyncSource: _runnable is IAsyncStreamRunnable<TOut>);
        QueryRunContext? run = null;
        return new AsyncQueryResult<TOut>(
            _runnable.ResultColumns,
            context.CancellationToken,
            Open,
            release: context.QueryProgress == null ? null : () => run?.CompleteQueryProgress(),
            query: Diagnostics.QueryEvents.Log.IsEnabled() ? this : null
        );

        IAsyncEnumerator<TOut> Open(CancellationToken linked)
        {
            run = context.ToRunContext(linked);
            if (_runnable is IAsyncStreamRunnable<TOut> native && native.StreamAsync(run) is { } rows)
            {
                // A native iterator owns its progress finally.
                run = null;
                return rows.GetAsyncEnumerator(linked);
            }
            return AsyncQueryResult<TOut>.Inline(_runnable.Stream(run));
        }
    }

    private QueryExecutionContext CaptureContext(TypedQueryRunOptions options, bool guardAsyncSource)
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
        var binding = context.Binding;
        // Preserve the supplied synchronous source's diagnostic boundary. Native async sources
        // need the lifecycle adapter that forwards cancellation into a pending chunk read.
        if (guardAsyncSource && binding.Provider is { } provider)
            binding = binding with { Provider = Musoq.Schema.DataSources.DataSourceLifecycle.WrapProvider(provider) };
        return context with { Binding = binding, DataSourceWarnings = options.DataSourceWarnings };
    }
}
