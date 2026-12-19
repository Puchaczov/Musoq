using System.Collections.Frozen;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Musoq.Evaluator.Diagnostics;
using Musoq.Runtime.Tables;
using Musoq.Schema;

namespace Musoq.Targets.CSharpClr;

internal sealed record ClrBatchRowActivationRequest(string RunnableTypeName, QueryRuntimeBinding Binding);

internal sealed record ClrBatchRowActivationResult(IRowRunnable? Runnable, Exception? Exception)
{
    public bool Succeeded => Runnable is not null && Exception is null;
}

internal sealed class ClrAssemblyExecutableActivator : IClrExecutableQueryActivator
{
    private static readonly ConditionalWeakTable<Type, IDisposable> TypeLifetimes = new();
    private static readonly AsyncLocal<Action<ClrLoadedRunnableType>?> RunnableTypeLoadedTestHook = new();

    public ExecutionTargetId TargetId => ExecutionTargetIds.CSharpClr;

    public ExecutableQueryArtifact CreateLoadedExecutableArtifact(Type runnableType, IDisposable? lifetimeOwner = null)
    {
        ArgumentNullException.ThrowIfNull(runnableType);

        return new ClrLoadedExecutableArtifact(runnableType, lifetimeOwner);
    }

    public IRowRunnable ActivateRows(ExecutableQueryArtifact executable, QueryRuntimeBinding binding)
    {
        return executable switch
        {
            ClrLoadedExecutableArtifact loadedArtifact => ActivateRows(loadedArtifact.RunnableType, binding),
            ClrAssemblyExecutableArtifact assemblyArtifact => ActivateAssemblyRows(assemblyArtifact, binding),
            _ => throw CreateUnsupportedArtifactException(executable),
        };
    }

    public IRowRunnable ActivateRows(
        ExecutableQueryArtifact executable,
        QueryRuntimeBinding binding,
        Func<Assembly> loadAssembly
    )
    {
        return ActivateRows(LoadRunnableType(executable, loadAssembly), binding);
    }

    public ITypedRunnable<TOut> ActivateTyped<TOut>(ExecutableQueryArtifact executable, QueryRuntimeBinding binding)
    {
        return ActivateTyped<TOut>(LoadRunnableType(executable), binding);
    }

    internal IReadOnlyList<ClrBatchRowActivationResult> ActivateRowsBatch(
        ExecutableQueryArtifact executable,
        IReadOnlyList<ClrBatchRowActivationRequest> requests
    )
    {
        ArgumentNullException.ThrowIfNull(executable);
        ArgumentNullException.ThrowIfNull(requests);
        if (requests.Count == 0)
            return Array.Empty<ClrBatchRowActivationResult>();

        var artifact =
            executable as ClrAssemblyExecutableArtifact ?? throw CreateUnsupportedArtifactException(executable);
        var loadContext = new RuntimeQueryAssemblyLoadContext($"musoq-query-batch-{Guid.NewGuid():N}");
        var lifetime = new SharedAssemblyLoadContextLifetime(loadContext);
        try
        {
            var assembly = LoadAssembly(artifact, loadContext);
            var results = new ClrBatchRowActivationResult[requests.Count];
            for (var index = 0; index < requests.Count; index++)
            {
                var request = requests[index];
                IDisposable? lease = null;
                IRowRunnable? runnable = null;
                try
                {
                    if (string.IsNullOrWhiteSpace(request.RunnableTypeName))
                        throw new ArgumentException("Runnable type name cannot be empty.", nameof(requests));

                    var runnableType =
                        assembly.GetType(request.RunnableTypeName)
                        ?? throw new InvalidOperationException(
                            $"Type {request.RunnableTypeName} was not found in assembly {assembly.FullName}."
                        );
                    runnable = ActivateRows(runnableType, request.Binding);
                    lease = lifetime.Acquire();
                    runnable = new OwnedRowRunnable(runnable, lease);
                    lease = null;
                    results[index] = new ClrBatchRowActivationResult(runnable, null);
                    runnable = null;
                }
                catch (Exception exception)
                {
                    (runnable as IDisposable)?.Dispose();
                    lease?.Dispose();
                    results[index] = new ClrBatchRowActivationResult(null, exception);
                }
            }

            return results;
        }
        finally
        {
            lifetime.Dispose();
        }
    }

    internal IRowRunnable ActivateRows(Type runnableType, QueryRuntimeBinding binding)
    {
        ArgumentNullException.ThrowIfNull(runnableType);
        ArgumentNullException.ThrowIfNull(binding);

        var runnable = Activator.CreateInstance(runnableType) as IRowRunnable;
        if (runnable is null)
            throw new InvalidOperationException($"Could not create instance of type {runnableType.FullName}.");

        ApplyBinding(runnable, binding);
        return runnable;
    }

    internal ITypedRunnable<TOut> ActivateTyped<TOut>(Type runnableType, QueryRuntimeBinding binding)
    {
        ArgumentNullException.ThrowIfNull(runnableType);
        ArgumentNullException.ThrowIfNull(binding);

        var runnable = Activator.CreateInstance(runnableType) as ITypedRunnable<TOut>;
        if (runnable is null)
            throw new InvalidOperationException($"Could not create typed instance of type {runnableType.FullName}.");

        ApplyBinding(runnable, binding);
        return runnable;
    }

    internal Type LoadRunnableType(ExecutableQueryArtifact executable)
    {
        ArgumentNullException.ThrowIfNull(executable);

        using var loadedRunnableType = LoadRunnableTypeWithLifetime(executable);
        loadedRunnableType.RetainForTypeLifetime();
        return loadedRunnableType.RunnableType;
    }

    internal ClrLoadedRunnableType LoadRunnableTypeWithLifetime(ExecutableQueryArtifact executable)
    {
        ArgumentNullException.ThrowIfNull(executable);

        return executable switch
        {
            ClrLoadedExecutableArtifact loadedArtifact => new ClrLoadedRunnableType(
                loadedArtifact.RunnableType,
                loadedArtifact.LifetimeOwner
            ),
            ClrAssemblyExecutableArtifact assemblyArtifact => LoadRunnableTypeAndCreateLifetime(assemblyArtifact),
            _ => throw CreateUnsupportedArtifactException(executable),
        };
    }

    internal static IDisposable SetRunnableTypeLoadedTestHookForTests(Action<ClrLoadedRunnableType> callback)
    {
        ArgumentNullException.ThrowIfNull(callback);
        var previous = RunnableTypeLoadedTestHook.Value;
        RunnableTypeLoadedTestHook.Value = callback;
        return new TestHookLease(() => RunnableTypeLoadedTestHook.Value = previous);
    }

    internal Type LoadRunnableType(ExecutableQueryArtifact executable, Func<Assembly> loadAssembly)
    {
        ArgumentNullException.ThrowIfNull(executable);

        return executable switch
        {
            ClrLoadedExecutableArtifact loadedArtifact => loadedArtifact.RunnableType,
            ClrAssemblyExecutableArtifact assemblyArtifact => LoadRunnableType(assemblyArtifact, loadAssembly),
            _ => throw CreateUnsupportedArtifactException(executable),
        };
    }

    private static Type LoadRunnableType(ClrAssemblyExecutableArtifact artifact, Func<Assembly> loadAssembly)
    {
        ArgumentNullException.ThrowIfNull(loadAssembly);

        var assembly = loadAssembly();
        var type = assembly.GetType(artifact.RunnableTypeName);

        if (type is null)
            throw new InvalidOperationException(
                $"Type {artifact.RunnableTypeName} was not found in assembly {assembly.FullName}."
            );

        return type;
    }

    private static ClrLoadedRunnableType LoadRunnableTypeAndCreateLifetime(ClrAssemblyExecutableArtifact artifact)
    {
        var loadContext = new RuntimeQueryAssemblyLoadContext($"musoq-query-type-{Guid.NewGuid():N}");
        ClrLoadedRunnableType? loadedRunnableType = null;
        try
        {
            var assembly = LoadAssembly(artifact, loadContext);
            var type =
                assembly.GetType(artifact.RunnableTypeName)
                ?? throw new InvalidOperationException(
                    $"Type {artifact.RunnableTypeName} was not found in assembly {assembly.FullName}."
                );
            loadedRunnableType = new ClrLoadedRunnableType(type, new AssemblyLoadContextLifetime(loadContext));
            RunnableTypeLoadedTestHook.Value?.Invoke(loadedRunnableType);
            return loadedRunnableType;
        }
        catch
        {
            loadedRunnableType?.Dispose();
            loadContext.Unload();
            throw;
        }
    }

    internal sealed class ClrLoadedRunnableType : IDisposable
    {
        private IDisposable? _lifetimeOwner;

        public ClrLoadedRunnableType(Type runnableType, IDisposable? lifetimeOwner)
        {
            RunnableType = runnableType ?? throw new ArgumentNullException(nameof(runnableType));
            _lifetimeOwner = lifetimeOwner;
        }

        public Type RunnableType { get; }

        internal bool HasLifetimeOwner => Volatile.Read(ref _lifetimeOwner) is not null;

        public void RetainForTypeLifetime()
        {
            var lifetimeOwner = Interlocked.Exchange(ref _lifetimeOwner, null);
            if (lifetimeOwner is null)
                return;

            try
            {
                TypeLifetimes.Add(RunnableType, lifetimeOwner);
            }
            catch
            {
                lifetimeOwner.Dispose();
                throw;
            }
        }

        public void Dispose()
        {
            Interlocked.Exchange(ref _lifetimeOwner, null)?.Dispose();
        }
    }

    private sealed class TestHookLease(Action release) : IDisposable
    {
        private Action? _release = release ?? throw new ArgumentNullException(nameof(release));

        public void Dispose()
        {
            Interlocked.Exchange(ref _release, null)?.Invoke();
        }
    }

    private static Assembly LoadAssembly(ClrAssemblyExecutableArtifact artifact, AssemblyLoadContext loadContext)
    {
        var assemblyStream = artifact.OpenDllStream(out var disposeAssemblyStream);
        var symbolsStream = artifact.OpenPdbStream(out var disposeSymbolsStream);
        try
        {
            return symbolsStream is null
                ? loadContext.LoadFromStream(assemblyStream)
                : loadContext.LoadFromStream(assemblyStream, symbolsStream);
        }
        finally
        {
            if (disposeSymbolsStream)
                symbolsStream?.Dispose();
            if (disposeAssemblyStream)
                assemblyStream.Dispose();
        }
    }

    private IRowRunnable ActivateAssemblyRows(ClrAssemblyExecutableArtifact artifact, QueryRuntimeBinding binding)
    {
        var loadContext = new RuntimeQueryAssemblyLoadContext($"musoq-query-{Guid.NewGuid():N}");
        try
        {
            var assembly = LoadAssembly(artifact, loadContext);

            var runnableType =
                assembly.GetType(artifact.RunnableTypeName)
                ?? throw new InvalidOperationException(
                    $"Type {artifact.RunnableTypeName} was not found in assembly {assembly.FullName}."
                );
            var runnable = ActivateRows(runnableType, binding);
            return new OwnedRowRunnable(runnable, new AssemblyLoadContextLifetime(loadContext));
        }
        catch
        {
            loadContext.Unload();
            throw;
        }
    }

    private static void ApplyBinding(IQueryRunnable runnable, QueryRuntimeBinding binding)
    {
        runnable.Provider = binding.SchemaProvider;
        runnable.SourceRuntimeSettingsBySourceContextId = binding.SourceRuntimeSettingsBySourceContextId;
        runnable.SourceRuntimeSettingDescriptionsBySourceContextId =
            binding.SourceRuntimeSettingDescriptionsBySourceContextId;
        runnable.SourceExecutionPlans = binding.SourceExecutionPlans;
    }

    private static InvalidOperationException CreateUnsupportedArtifactException(ExecutableQueryArtifact executable)
    {
        return new InvalidOperationException(
            $"CLR assembly activation requires a CLR executable artifact, but got '{executable.TargetId}'."
        );
    }

    private sealed class RuntimeQueryAssemblyLoadContext(string name) : AssemblyLoadContext(name, isCollectible: true)
    {
        private static readonly FrozenDictionary<string, Assembly> DefaultAssembliesByName = Default
            .Assemblies.Where(static assembly => assembly.GetName().Name is not null)
            .GroupBy(static assembly => assembly.GetName().Name!, StringComparer.OrdinalIgnoreCase)
            .ToFrozenDictionary(
                static group => group.Key,
                static group => group.First(),
                StringComparer.OrdinalIgnoreCase
            );

        protected override Assembly? Load(AssemblyName assemblyName)
        {
            if (
                assemblyName.Name is { } simpleName
                && DefaultAssembliesByName.TryGetValue(simpleName, out var assembly)
                && AssemblyName.ReferenceMatchesDefinition(assembly.GetName(), assemblyName)
            )
            {
                return assembly;
            }

            try
            {
                return Default.LoadFromAssemblyName(assemblyName);
            }
            catch (FileNotFoundException)
            {
                return null;
            }
            catch (FileLoadException)
            {
                return null;
            }
        }
    }

    private sealed class AssemblyLoadContextLifetime(AssemblyLoadContext loadContext) : IDisposable
    {
        private AssemblyLoadContext? _loadContext = loadContext;

        ~AssemblyLoadContextLifetime()
        {
            Dispose();
        }

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _loadContext, null) is { } context)
            {
                context.Unload();
                GC.SuppressFinalize(this);
            }
        }
    }

    private sealed class SharedAssemblyLoadContextLifetime(AssemblyLoadContext loadContext) : IDisposable
    {
        private readonly object _gate = new();
        private AssemblyLoadContext? _loadContext = loadContext;
        private int _referenceCount = 1;

        public IDisposable Acquire()
        {
            lock (_gate)
            {
                if (_loadContext is null)
                    throw new ObjectDisposedException(nameof(SharedAssemblyLoadContextLifetime));

                _referenceCount++;
                return new SharedAssemblyLoadContextLease(this);
            }
        }

        public void Dispose()
        {
            AssemblyLoadContext? context = null;
            lock (_gate)
            {
                if (_referenceCount == 0)
                    return;

                _referenceCount--;
                if (_referenceCount == 0)
                {
                    context = _loadContext;
                    _loadContext = null;
                }
            }

            context?.Unload();
        }

        private sealed class SharedAssemblyLoadContextLease(SharedAssemblyLoadContextLifetime owner) : IDisposable
        {
            private SharedAssemblyLoadContextLifetime? _owner = owner;

            ~SharedAssemblyLoadContextLease()
            {
                Dispose();
            }

            public void Dispose()
            {
                if (Interlocked.Exchange(ref _owner, null) is { } current)
                {
                    current.Dispose();
                    GC.SuppressFinalize(this);
                }
            }
        }
    }

    private sealed class OwnedRowRunnable(IRowRunnable inner, IDisposable lifetimeOwner)
        : IRowRunnable,
            IAsyncStreamRunnable<IReadOnlyRow>,
            IQueryProgressSource,
            IParameterizedRunnable,
            ITypedParameterizedRunnable,
            IMetadataOnlyRunnable,
            IProfiledRunnable,
            IDisposable
    {
        private readonly IParameterizedRunnable? _parameterized = inner as IParameterizedRunnable;
        private int _disposed;

        ~OwnedRowRunnable()
        {
            Dispose();
        }

        private IRowRunnable Inner { get; } = inner ?? throw new ArgumentNullException(nameof(inner));

        private IDisposable LifetimeOwner { get; } =
            lifetimeOwner ?? throw new ArgumentNullException(nameof(lifetimeOwner));

        public ISchemaProvider Provider
        {
            get => Inner.Provider;
            set => Inner.Provider = value;
        }

        public IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> SourceRuntimeSettingsBySourceContextId
        {
            get => Inner.SourceRuntimeSettingsBySourceContextId;
            set => Inner.SourceRuntimeSettingsBySourceContextId = value;
        }

        public IReadOnlyDictionary<
            string,
            IReadOnlyList<SourceRuntimeSettingDescription>
        > SourceRuntimeSettingDescriptionsBySourceContextId
        {
            get => Inner.SourceRuntimeSettingDescriptionsBySourceContextId;
            set => Inner.SourceRuntimeSettingDescriptionsBySourceContextId = value;
        }

        public IReadOnlyDictionary<string, SourceExecutionPlan> SourceExecutionPlans
        {
            get => Inner.SourceExecutionPlans;
            set => Inner.SourceExecutionPlans = value;
        }

        public ILogger Logger
        {
            get => Inner.Logger;
            set => Inner.Logger = value;
        }

        public TypedParameterSnapshot TypedParameters
        {
            get => (Inner as ITypedParameterizedRunnable)?.TypedParameters ?? TypedParameterSnapshot.Empty;
            set
            {
                ArgumentNullException.ThrowIfNull(value);
                if (Inner is ITypedParameterizedRunnable typed)
                    typed.TypedParameters = value;
                else if (value.Count != 0)
                    throw new InvalidOperationException("The artifact does not support native typed parameters.");
            }
        }

        public IReadOnlyList<ScriptParameterDefinition> ParameterDefinitions =>
            _parameterized?.ParameterDefinitions ?? Array.Empty<ScriptParameterDefinition>();

        public IReadOnlyList<ScriptParameterContract> ParameterContracts =>
            _parameterized?.ParameterContracts ?? Array.Empty<ScriptParameterContract>();

        public bool IsMetadataOnly => Inner is IMetadataOnlyRunnable { IsMetadataOnly: true };

        public event QueryPhaseEventHandler PhaseChanged
        {
            add => Inner.PhaseChanged += value;
            remove => Inner.PhaseChanged -= value;
        }

        public event DataSourceEventHandler DataSourceProgress
        {
            add => Inner.DataSourceProgress += value;
            remove => Inner.DataSourceProgress -= value;
        }

        public event QueryProgressEventHandler QueryProgress
        {
            add
            {
                if (Inner is IQueryProgressSource progressSource)
                    progressSource.QueryProgress += value;
            }
            remove
            {
                if (Inner is IQueryProgressSource progressSource)
                    progressSource.QueryProgress -= value;
            }
        }

        public ResultColumns ResultColumns => Inner.ResultColumns;

        public IEnumerable<IReadOnlyRow> Stream(QueryRunContext context) => Inner.Stream(context);

        public bool TryConsume<TConsumer>(QueryRunContext context, ref TConsumer consumer)
            where TConsumer : struct, IQueryValueConsumer => Inner.TryConsume(context, ref consumer);

        public IAsyncEnumerable<IReadOnlyRow>? StreamAsync(QueryRunContext context) =>
            (Inner as IAsyncStreamRunnable<IReadOnlyRow>)?.StreamAsync(context);

        public IQueryResult<Row>? Describe(QueryRunContext context) => Inner.Describe(context);

        public ResultColumns ProfileColumns =>
            Inner is IProfiledRunnable profiled
                ? profiled.ProfileColumns
                : throw new InvalidOperationException("Query was not compiled with profiling instrumentation.");

        public IEnumerable<Row> RunWithProfile(QueryRunContext context, QueryProfileRecorder profileRecorder)
        {
            ArgumentNullException.ThrowIfNull(context);
            return Inner is IProfiledRunnable contextual
                ? contextual.RunWithProfile(context, profileRecorder)
                : throw new InvalidOperationException("Query was not compiled with profiling instrumentation.");
        }

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) != 0)
                return;

            try
            {
                (Inner as IDisposable)?.Dispose();
            }
            finally
            {
                LifetimeOwner.Dispose();
                GC.SuppressFinalize(this);
            }
        }
    }
}
