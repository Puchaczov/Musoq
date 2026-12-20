using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using Musoq.Runtime.Diagnostics;
using Musoq.Runtime.Exceptions;
using Musoq.Runtime.Tables;
using Musoq.Schema;
using Musoq.Schema.DataSources;
using Musoq.Schema.Exceptions;

namespace Musoq.Runtime;

[DebuggerStepThrough]
public partial class CompiledQuery : IDisposable, IQueryProgressSource
{
    private readonly object _runtimeGate = new();
    private TypedParameterValues? _typedParameters;
    private IRowRunnable? _runnable;
    private IParameterizedRunnable? _parameterizedRunnable;
    private IReadOnlyList<ScriptParameterDefinition>? _parameterDefinitions;
    private IReadOnlyList<ScriptParameterContract>? _parameterContracts;
    private IReadOnlyList<ScriptParameterDefinition>? _requiredParameters;
    private IDisposable? _lifetimeOwner;
    private bool _disposed;
    private event QueryPhaseEventHandler? _phaseChangedHandlers;
    private event DataSourceEventHandler? _dataSourceProgressHandlers;
    private event QueryProgressEventHandler? _queryProgressHandlers;

    public CompiledQuery(IRowRunnable runnable)
        : this(runnable, lifetimeOwner: null) { }

    public CompiledQuery(IRowRunnable runnable, IDisposable? lifetimeOwner)
    {
        _runnable = runnable ?? throw QueryExecutionException.ForNullRunnable();
        _parameterizedRunnable = runnable as IParameterizedRunnable;
        _parameterDefinitions =
            _parameterizedRunnable?.ParameterDefinitions.ToArray() ?? Array.Empty<ScriptParameterDefinition>();
        _parameterContracts =
            _parameterizedRunnable?.ParameterContracts.ToArray()
            ?? _parameterDefinitions.Select(static definition => definition.Contract).ToArray();
        _requiredParameters = _parameterDefinitions.Where(definition => definition.IsRequired).ToArray();
        _lifetimeOwner = lifetimeOwner;
        if (runnable is ITypedParameterizedRunnable typed && typed.TypedParameters.Count != 0)
            TypedParameters.ReplaceWith(typed.TypedParameters);
    }

    public event QueryPhaseEventHandler PhaseChanged
    {
        add
        {
            lock (_runtimeGate)
            {
                EnsureNotDisposed();
                _phaseChangedHandlers += value;
            }
        }
        remove
        {
            lock (_runtimeGate)
            {
                EnsureNotDisposed();
                _phaseChangedHandlers -= value;
            }
        }
    }

    public event DataSourceEventHandler DataSourceProgress
    {
        add
        {
            lock (_runtimeGate)
            {
                EnsureNotDisposed();
                _dataSourceProgressHandlers += value;
            }
        }
        remove
        {
            lock (_runtimeGate)
            {
                EnsureNotDisposed();
                _dataSourceProgressHandlers -= value;
            }
        }
    }

    public event QueryProgressEventHandler QueryProgress
    {
        add
        {
            lock (_runtimeGate)
            {
                EnsureNotDisposed();
                _queryProgressHandlers += value;
            }
        }
        remove
        {
            lock (_runtimeGate)
            {
                EnsureNotDisposed();
                _queryProgressHandlers -= value;
            }
        }
    }

    /// <summary>Gets concrete parameter slots for the next execution.</summary>
    public TypedParameterValues TypedParameters
    {
        get
        {
            lock (_runtimeGate)
            {
                EnsureNotDisposed();
                return _typedParameters ??= new TypedParameterValues(_runtimeGate, EnsureNotDisposed);
            }
        }
    }

    public IReadOnlyList<ScriptParameterDefinition> ParameterDefinitions
    {
        get
        {
            EnsureNotDisposed();
            return _parameterDefinitions ?? Array.Empty<ScriptParameterDefinition>();
        }
    }

    public IReadOnlyList<ScriptParameterDefinition> RequiredParameters
    {
        get
        {
            EnsureNotDisposed();
            return _requiredParameters ?? Array.Empty<ScriptParameterDefinition>();
        }
    }

    public IReadOnlyList<ScriptParameterContract> ParameterContracts
    {
        get
        {
            EnsureNotDisposed();
            return _parameterContracts ?? Array.Empty<ScriptParameterContract>();
        }
    }

    public QueryProfileResult RunWithProfile() => RunWithProfile(CancellationToken.None);

    public QueryProfileResult RunWithProfile(CancellationToken token)
    {
        return RunWithProfile(token, emitTelemetry: true, progressOptions: null);
    }

    public QueryProfileResult RunWithProfile(QueryProgressOptions progressOptions, CancellationToken token = default)
    {
        ArgumentNullException.ThrowIfNull(progressOptions);
        return RunWithProfile(token, emitTelemetry: true, progressOptions);
    }

    internal QueryProfileResult RunWithProfile(
        CancellationToken token,
        bool emitTelemetry,
        QueryProgressOptions? progressOptions = null,
        bool ownsQuery = false,
        TypedQueryRunOptions? options = null
    ) =>
        CreateProfileResult(
            token,
            emitTelemetry,
            progressOptions,
            ownsQuery,
            options,
            static (columns, id, open, telemetry, owned, query) =>
                new QueryProfileResult(columns, id, open, telemetry, owned, query)
        );

    internal TypedQueryProfileResult<T> RunTypedProfile<T>(TypedQueryRunOptions options, Func<Row, T> project) =>
        CreateProfileResult(
            options.CancellationToken,
            true,
            options.QueryProgressOptions,
            true,
            options,
            (columns, id, open, telemetry, owned, query) =>
                new TypedQueryProfileResult<T>(columns, id, open, project, telemetry, owned, query)
        );

    private TResult CreateProfileResult<TResult>(
        CancellationToken token,
        bool emitTelemetry,
        QueryProgressOptions? progressOptions,
        bool ownsQuery,
        TypedQueryRunOptions? options,
        Func<
            IReadOnlyList<ISchemaColumn>,
            string?,
            Func<QueryProfileRecorder, IEnumerator<Row>>,
            bool,
            IDisposable?,
            object,
            TResult
        > create
    )
    {
        try
        {
            lock (_runtimeGate)
            {
                token.ThrowIfCancellationRequested();
                var runnable = CurrentRunnable;
                if (runnable is not IProfiledRunnable profiled)
                    throw new InvalidOperationException("Query was not compiled with profiling instrumentation.");

                var parameters = options?.TypedParameters ?? CaptureParameterSnapshot(token);
                ValidateRequiredParameters(parameters);
                EnsureDataSourceLifecycleProvider(runnable);
                var context = CaptureExecutionContext(runnable, parameters, token, progressOptions, options);
                if (runnable.Describe(context.ToRunContext()) is { } description)
                    return create(
                        description.Columns,
                        runnable.GetType().FullName,
                        _ => OpenReader(description, static (rows, _) => rows, context),
                        emitTelemetry,
                        ownsQuery ? this : null,
                        this
                    );
                return create(
                    profiled.ProfileColumns,
                    runnable.GetType().FullName,
                    recorder =>
                        OpenReader(
                            (profiled, recorder),
                            static (entry, run) => entry.profiled.RunWithProfile(run, entry.recorder),
                            context
                        ),
                    emitTelemetry,
                    ownsQuery ? this : null,
                    this
                );
            }
        }
        catch
        {
            if (ownsQuery)
                Dispose();
            throw;
        }
    }

    public void Dispose()
    {
        lock (_runtimeGate)
        {
            if (_disposed)
                return;

            _disposed = true;
            if (_activeReaders != 0)
            {
                _releaseAfterReaders = true;
                return;
            }
        }

        ReleaseResources();
    }

    private void ReleaseResources()
    {
        IRowRunnable? runnable;
        IDisposable? lifetimeOwner;
        lock (_runtimeGate)
        {
            runnable = _runnable;
            lifetimeOwner = _lifetimeOwner;
            _runnable = null;
            _parameterizedRunnable = null;
            _parameterDefinitions = null;
            _parameterContracts = null;
            _requiredParameters = null;
            _lifetimeOwner = null;
        }

        try
        {
            (runnable as IDisposable)?.Dispose();
        }
        finally
        {
            lifetimeOwner?.Dispose();
        }
    }

    private QueryExecutionContext CaptureExecutionContext(
        IRowRunnable runnable,
        TypedParameterSnapshot parameters,
        CancellationToken token,
        QueryProgressOptions? progressOptions,
        TypedQueryRunOptions? options = null
    )
    {
        return QueryExecutionContext.Capture(
            runnable,
            parameters,
            token,
            _phaseChangedHandlers + options?.PhaseChanged,
            _dataSourceProgressHandlers + options?.DataSourceProgress,
            _queryProgressHandlers + options?.QueryProgress,
            progressOptions,
            runnable,
            runnable.GetType().FullName
        ) with
        {
            DataSourceWarnings = options?.DataSourceWarnings,
        };
    }

    private TypedParameterSnapshot CaptureParameterSnapshot(CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        return _typedParameters?.Capture(token) ?? TypedParameterSnapshot.Empty;
    }

    private void ValidateRequiredParameters(TypedParameterSnapshot snapshot)
    {
        if (_runnable is IMetadataOnlyRunnable { IsMetadataOnly: true })
            return;
        foreach (var definition in RequiredParameters)
        {
            if (snapshot.Contains(definition.Name))
                continue;
            throw QueryExecutionException.ForScriptParameterBinding(
                ScriptParameterBindingException.MissingRequired(definition.Name)
            );
        }
    }

    private IRowRunnable CurrentRunnable
    {
        get
        {
            EnsureNotDisposed();
            return _runnable ?? throw new ObjectDisposedException(nameof(CompiledQuery));
        }
    }

    private void EnsureNotDisposed()
    {
        if (_disposed)
            throw new ObjectDisposedException(nameof(CompiledQuery));
    }

    private static void EnsureDataSourceLifecycleProvider(IRowRunnable runnable)
    {
        if (runnable.Provider is { } provider)
            runnable.Provider = DataSourceLifecycle.WrapProvider(provider);
    }
}
