using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading;
using Musoq.Schema.Exceptions;
using Musoq.Schema.Optimization;
using Musoq.Schema.Reflection;

namespace Musoq.Schema.DataSources;

/// <summary>
/// Keeps provider construction and enumeration failures at typed datasource
/// boundaries. Query arguments are deliberately not part of the boundary data.
/// </summary>
public static partial class DataSourceLifecycle
{
    public static ISchemaProvider WrapProvider(ISchemaProvider provider)
    {
        ArgumentNullException.ThrowIfNull(provider);
        return provider is LifecycleProvider ? provider : new LifecycleProvider(provider);
    }

    public static ISchema OpenSchema(
        ISchemaProvider provider,
        string schemaName,
        string sourceName,
        string alias,
        string sourceContextId
    )
    {
        ArgumentNullException.ThrowIfNull(provider);

        try
        {
            var schema =
                provider.GetSchema(schemaName)
                ?? throw new InvalidOperationException($"Schema '{schemaName}' returned null.");
            return new LifecycleSchema(schema, schemaName, alias, sourceContextId);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (DataSourceLifecycleException)
        {
            throw;
        }
        catch (Exception exception)
        {
            throw DataSourceLifecycleException.ForOpen(schemaName, sourceName, alias, sourceContextId, exception);
        }
    }

    public static RowSource<T> OpenRowSource<T, TArguments>(
        ISchema schema,
        string sourceName,
        SourceExecutionContext executionContext,
        TArguments parameters,
        string schemaName,
        string alias,
        string sourceContextId
    )
        where TArguments : struct, ISourceArguments
    {
        ArgumentNullException.ThrowIfNull(schema);
        ArgumentNullException.ThrowIfNull(executionContext);

        try
        {
            return schema.GetRowSource<T, TArguments>(sourceName, executionContext, parameters)
                ?? throw new InvalidOperationException($"Source '{sourceName}' returned null.");
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (DataSourceLifecycleException)
        {
            throw;
        }
        catch (Exception exception)
        {
            throw DataSourceLifecycleException.ForOpen(schemaName, sourceName, alias, sourceContextId, exception);
        }
    }

    public static RowSource<TRow> OpenTypedRowSource<TSource, TRow>(
        ISchema schema,
        string sourceName,
        TSource source,
        SourceExecutionContext executionContext,
        string schemaName,
        string alias,
        string sourceContextId
    )
        where TSource : RowSource<TRow>
    {
        ArgumentNullException.ThrowIfNull(schema);
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(executionContext);

        try
        {
            if (
                schema is ITypedSourceSchema typedSchema
                && typedSchema.TryGetTypedSourceRegistration(sourceName, out var registration)
                && registration.RowType != typeof(TRow)
            )
            {
                throw new InvalidOperationException(
                    $"Schema source '{sourceName}' produces row type '{registration.RowType.FullName}', "
                        + $"but source was requested as '{typeof(TRow).FullName}'."
                );
            }

            var identity = executionContext.Plan.Identity;
            var effectiveSchemaName = string.IsNullOrEmpty(identity.SchemaName) ? schemaName : identity.SchemaName;
            var effectiveSourceName = string.IsNullOrEmpty(identity.MethodName) ? sourceName : identity.MethodName;
            var effectiveAlias = string.IsNullOrEmpty(identity.Alias) ? alias : identity.Alias;
            var effectiveContextId = string.IsNullOrEmpty(identity.SourceContextId)
                ? sourceContextId
                : identity.SourceContextId;
            return GuardSource<TRow>(
                source,
                effectiveSchemaName,
                effectiveSourceName,
                effectiveAlias,
                effectiveContextId
            );
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (DataSourceLifecycleException)
        {
            throw;
        }
        catch (Exception exception)
        {
            throw DataSourceLifecycleException.ForOpen(schemaName, sourceName, alias, sourceContextId, exception);
        }
    }

    public static RowSource<TRow> OpenQueryScopedRowSource<TRow, TMaterializer, TArguments>(
        IQueryScopedRowSourceSchema schema,
        string sourceName,
        QueryScopedRowSourceRequest request,
        TArguments parameters,
        string schemaName,
        string alias,
        string sourceContextId
    )
        where TMaterializer : struct, IQueryRowMaterializer<TRow>
        where TArguments : struct, ISourceArguments
    {
        ArgumentNullException.ThrowIfNull(schema);
        ArgumentNullException.ThrowIfNull(request);

        try
        {
            return schema.GetQueryScopedRowSource<TRow, TMaterializer, TArguments>(sourceName, request, parameters)
                ?? throw new InvalidOperationException($"Source '{sourceName}' returned null.");
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (DataSourceLifecycleException)
        {
            throw;
        }
        catch (Exception exception)
        {
            throw DataSourceLifecycleException.ForOpen(schemaName, sourceName, alias, sourceContextId, exception);
        }
    }

    public static IEnumerable<IReadOnlyList<T>> Read<T>(
        RowSource<T> source,
        string schemaName,
        string sourceName,
        string alias,
        string sourceContextId
    )
    {
        ArgumentNullException.ThrowIfNull(source);

        IEnumerable<IReadOnlyList<T>> chunks;
        try
        {
            chunks =
                source.Chunks ?? throw new InvalidOperationException($"Source '{sourceName}' returned null chunks.");
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (DataSourceLifecycleException)
        {
            throw;
        }
        catch (Exception exception)
        {
            throw DataSourceLifecycleException.ForRead(schemaName, sourceName, alias, sourceContextId, exception);
        }

        var guarded = ReadCore(chunks, schemaName, sourceName, alias, sourceContextId);
        if (chunks is IReadOnlyList<T>[] stored)
            return new StoredSourceChunks<T>(stored, guarded);
        if (chunks is IRetainedSourceChunks { RetainsSuppliedChunks: true })
            return new RetainedSourceChunks<T>(guarded);
        return guarded;
    }

    public static IAsyncEnumerable<IReadOnlyList<T>> ReadAsync<T>(
        IAsyncEnumerable<IReadOnlyList<T>> source,
        string schemaName,
        string sourceName,
        string alias,
        string sourceContextId,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(source);
        return ReadAsyncCore(source, schemaName, sourceName, alias, sourceContextId, cancellationToken);
    }

    private static IEnumerable<IReadOnlyList<T>> ReadCore<T>(
        IEnumerable<IReadOnlyList<T>> chunks,
        string schemaName,
        string sourceName,
        string alias,
        string sourceContextId
    )
    {
        IEnumerator<IReadOnlyList<T>>? enumerator = null;
        Exception? primaryFailure = null;
        DataSourceLifecycleException? primaryLifecycleFailure = null;
        try
        {
            try
            {
                enumerator = chunks.GetEnumerator();
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception exception)
            {
                primaryFailure = exception;
                primaryLifecycleFailure = DataSourceLifecycleException.ForRead(
                    schemaName,
                    sourceName,
                    alias,
                    sourceContextId,
                    exception
                );
                throw primaryLifecycleFailure;
            }

            while (true)
            {
                bool hasNext;
                try
                {
                    hasNext = enumerator.MoveNext();
                }
                catch (OperationCanceledException exception)
                {
                    primaryFailure = exception;
                    throw;
                }
                catch (Exception exception)
                {
                    primaryFailure = exception;
                    primaryLifecycleFailure = DataSourceLifecycleException.ForRead(
                        schemaName,
                        sourceName,
                        alias,
                        sourceContextId,
                        exception
                    );
                    throw primaryLifecycleFailure;
                }

                if (!hasNext)
                    yield break;

                IReadOnlyList<T> current;
                try
                {
                    current = enumerator.Current;
                }
                catch (OperationCanceledException exception)
                {
                    primaryFailure = exception;
                    throw;
                }
                catch (Exception exception)
                {
                    primaryFailure = exception;
                    primaryLifecycleFailure = DataSourceLifecycleException.ForRead(
                        schemaName,
                        sourceName,
                        alias,
                        sourceContextId,
                        exception
                    );
                    throw primaryLifecycleFailure;
                }

                yield return current;
            }
        }
        finally
        {
            if (enumerator != null)
            {
                try
                {
                    enumerator.Dispose();
                }
                catch (OperationCanceledException exception)
                {
                    if (primaryFailure == null)
                        throw;

                    if (primaryLifecycleFailure != null)
                        primaryLifecycleFailure.AttachRelatedFailure(exception);
                }
                catch (Exception exception)
                {
                    if (primaryFailure == null)
                    {
                        throw DataSourceLifecycleException.ForCleanup(
                            schemaName,
                            sourceName,
                            alias,
                            sourceContextId,
                            exception
                        );
                    }

                    primaryLifecycleFailure?.AttachRelatedFailure(exception);
                }
            }
        }
    }

    private static async IAsyncEnumerable<IReadOnlyList<T>> ReadAsyncCore<T>(
        IAsyncEnumerable<IReadOnlyList<T>> chunks,
        string schemaName,
        string sourceName,
        string alias,
        string sourceContextId,
        [EnumeratorCancellation] CancellationToken cancellationToken
    )
    {
        IAsyncEnumerator<IReadOnlyList<T>>? enumerator = null;
        Exception? primaryFailure = null;
        DataSourceLifecycleException? primaryLifecycleFailure = null;
        try
        {
            try
            {
                enumerator = chunks.GetAsyncEnumerator(cancellationToken);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception exception)
            {
                primaryFailure = exception;
                primaryLifecycleFailure = DataSourceLifecycleException.ForRead(
                    schemaName,
                    sourceName,
                    alias,
                    sourceContextId,
                    exception
                );
                throw primaryLifecycleFailure;
            }

            while (true)
            {
                bool hasNext;
                try
                {
                    hasNext = await enumerator.MoveNextAsync().ConfigureAwait(false);
                }
                catch (OperationCanceledException exception)
                {
                    primaryFailure = exception;
                    throw;
                }
                catch (Exception exception)
                {
                    primaryFailure = exception;
                    primaryLifecycleFailure = DataSourceLifecycleException.ForRead(
                        schemaName,
                        sourceName,
                        alias,
                        sourceContextId,
                        exception
                    );
                    throw primaryLifecycleFailure;
                }

                if (!hasNext)
                    yield break;

                IReadOnlyList<T> current;
                try
                {
                    current = enumerator.Current;
                }
                catch (OperationCanceledException exception)
                {
                    primaryFailure = exception;
                    throw;
                }
                catch (Exception exception)
                {
                    primaryFailure = exception;
                    primaryLifecycleFailure = DataSourceLifecycleException.ForRead(
                        schemaName,
                        sourceName,
                        alias,
                        sourceContextId,
                        exception
                    );
                    throw primaryLifecycleFailure;
                }

                yield return current;
            }
        }
        finally
        {
            if (enumerator != null)
            {
                try
                {
                    await enumerator.DisposeAsync().ConfigureAwait(false);
                }
                catch (OperationCanceledException exception)
                {
                    if (primaryFailure == null)
                        throw;

                    primaryLifecycleFailure?.AttachRelatedFailure(exception);
                }
                catch (Exception exception)
                {
                    if (primaryFailure == null)
                    {
                        if (cancellationToken.IsCancellationRequested)
                            throw new OperationCanceledException(cancellationToken);

                        throw DataSourceLifecycleException.ForCleanup(
                            schemaName,
                            sourceName,
                            alias,
                            sourceContextId,
                            exception
                        );
                    }

                    primaryLifecycleFailure?.AttachRelatedFailure(exception);
                }
            }
        }
    }

    private sealed class LifecycleSchema(ISchema inner, string schemaName, string alias, string sourceContextId)
        : ISchema,
            IQueryScopedRowSourceSchema,
            ITypedSourceSchema
    {
        public string Name => inner.Name;

        public ISchemaTable GetTableByName(
            string name,
            SourceMetadataContext metadataContext,
            params object?[] parameters
        ) => inner.GetTableByName(name, metadataContext, parameters);

        public SourceDescriptor DescribeSource(
            string name,
            SourceDescribeContext context,
            params object?[] parameters
        ) => inner.DescribeSource(name, context, parameters);

        public IReadOnlyList<SourceRuntimeSettingRequirement> DescribeSourceRuntimeSettings(
            string name,
            SourceRuntimeSettingsDescribeContext context,
            params object?[] parameters
        ) => inner.DescribeSourceRuntimeSettings(name, context, parameters);

        public SourcePlanResult TryPlanSource(string name, SourcePlanRequest request, params object?[] parameters) =>
            inner.TryPlanSource(name, request, parameters);

        public RowSource<T> GetRowSource<T, TArguments>(
            string name,
            SourceExecutionContext executionContext,
            TArguments parameters
        )
            where TArguments : struct, global::Musoq.Schema.ISourceArguments
        {
            var identity = executionContext.Plan.Identity;
            var effectiveSchemaName = string.IsNullOrEmpty(identity.SchemaName) ? schemaName : identity.SchemaName;
            var effectiveSourceName = string.IsNullOrEmpty(identity.MethodName) ? name : identity.MethodName;
            var effectiveAlias = string.IsNullOrEmpty(identity.Alias) ? alias : identity.Alias;
            var effectiveContextId = string.IsNullOrEmpty(identity.SourceContextId)
                ? sourceContextId
                : identity.SourceContextId;
            var source = OpenRowSource<T, TArguments>(
                inner,
                name,
                executionContext,
                parameters,
                effectiveSchemaName,
                effectiveAlias,
                effectiveContextId
            );
            return GuardSource<T>(source, effectiveSchemaName, effectiveSourceName, effectiveAlias, effectiveContextId);
        }

        public RowSource<TRow> GetQueryScopedRowSource<TRow, TMaterializer, TArguments>(
            string name,
            QueryScopedRowSourceRequest request,
            TArguments parameters
        )
            where TMaterializer : struct, IQueryRowMaterializer<TRow>
            where TArguments : struct, global::Musoq.Schema.ISourceArguments
        {
            if (inner is not IQueryScopedRowSourceSchema queryScoped)
            {
                throw new InvalidOperationException(
                    $"Schema '{Name}' does not implement {nameof(IQueryScopedRowSourceSchema)}."
                );
            }

            var identity = request.ExecutionContext.Plan.Identity;
            var effectiveSchemaName = string.IsNullOrEmpty(identity.SchemaName) ? schemaName : identity.SchemaName;
            var effectiveSourceName = string.IsNullOrEmpty(identity.MethodName) ? name : identity.MethodName;
            var effectiveAlias = string.IsNullOrEmpty(identity.Alias) ? alias : identity.Alias;
            var effectiveContextId = string.IsNullOrEmpty(identity.SourceContextId)
                ? sourceContextId
                : identity.SourceContextId;
            var source = OpenQueryScopedRowSource<TRow, TMaterializer, TArguments>(
                queryScoped,
                name,
                request,
                parameters,
                effectiveSchemaName,
                effectiveAlias,
                effectiveContextId
            );
            return GuardSource<TRow>(
                source,
                effectiveSchemaName,
                effectiveSourceName,
                effectiveAlias,
                effectiveContextId
            );
        }

        public bool TryGetTypedSourceRegistration(string name, out TypedSourceRegistration registration)
        {
            if (inner is ITypedSourceSchema typed && typed.TryGetTypedSourceRegistration(name, out registration!))
                return true;
            registration = null!;
            return false;
        }

        public SchemaMethodInfo[] GetRawConstructors(SourceMetadataContext metadataContext) =>
            inner.GetRawConstructors(metadataContext);

        public SchemaMethodInfo[] GetRawConstructors(string methodName, SourceMetadataContext metadataContext) =>
            inner.GetRawConstructors(methodName, metadataContext);

        public bool TryResolveMethod(
            string method,
            Type[] parameters,
            Type? entityType,
            [NotNullWhen(true)] out MethodInfo? methodInfo
        ) => inner.TryResolveMethod(method, parameters, entityType, out methodInfo);

        public bool TryResolveRawMethod(
            string method,
            Type[] parameters,
            [NotNullWhen(true)] out MethodInfo? methodInfo
        ) => inner.TryResolveRawMethod(method, parameters, out methodInfo);

        public bool TryResolveAggregationMethod(
            string method,
            Type[] parameters,
            Type? entityType,
            [NotNullWhen(true)] out MethodInfo? methodInfo
        ) => inner.TryResolveAggregationMethod(method, parameters, entityType, out methodInfo);

        public bool TryResolveAggregationMethod(
            string method,
            Type[] parameters,
            Type? entityType,
            Func<MethodInfo, bool> methodFilter,
            [NotNullWhen(true)] out MethodInfo? methodInfo
        ) => inner.TryResolveAggregationMethod(method, parameters, entityType, methodFilter, out methodInfo);

        public bool TryResolveWindowFunction(string method, [NotNullWhen(true)] out MethodInfo? methodInfo) =>
            inner.TryResolveWindowFunction(method, out methodInfo);

        public bool TryResolveWindowFunction(
            string method,
            Type[] argumentTypes,
            [NotNullWhen(true)] out MethodInfo? methodInfo
        ) => inner.TryResolveWindowFunction(method, argumentTypes, out methodInfo);

        public IReadOnlyDictionary<string, IReadOnlyList<MethodInfo>> GetAllLibraryMethods() =>
            inner.GetAllLibraryMethods();

        public System.Collections.Immutable.ImmutableArray<Musoq.Plugins.SqlFunctionDescriptor> GetAllLibraryFunctions() =>
            inner.GetAllLibraryFunctions();
    }

    private class LifecycleRowSource<T>(
        RowSource<T> inner,
        string schemaName,
        string sourceName,
        string alias,
        string sourceContextId
    ) : RowSource<T>, IInt32ProbeFilterSource, IPartitionedRowSource<T>, IExactCountSource
    {
        public bool TryGetExactCount(CancellationToken token, out long count)
        {
            count = 0;
            token.ThrowIfCancellationRequested();
            try
            {
                if (inner is not IExactCountSource source || !source.TryGetExactCount(token, out count))
                    return false;
                token.ThrowIfCancellationRequested();
                if (count < 0)
                    throw new InvalidOperationException("The source reported a negative row count.");
                return true;
            }
            catch (Exception exception)
                when (exception is not (OperationCanceledException or DataSourceLifecycleException))
            {
                throw DataSourceLifecycleException.ForRead(schemaName, sourceName, alias, sourceContextId, exception);
            }
        }

        public bool TryConsumePartitions(
            IOrderedPartitionConsumer<T> consumer,
            int maximumParallelism,
            System.Threading.CancellationToken token
        )
        {
            if (inner is not IPartitionedRowSource<T> partitions)
                return false;
            var guarded = new OrderedPartitionGuard<T>(consumer);
            try
            {
                return partitions.TryConsumePartitions(guarded, maximumParallelism, token);
            }
            catch (Exception exception)
                when (exception is not (OperationCanceledException or DataSourceLifecycleException)
                    && !ReferenceEquals(exception, guarded.ConsumerFailure)
                )
            {
                throw DataSourceLifecycleException.ForRead(schemaName, sourceName, alias, sourceContextId, exception);
            }
        }

        public bool TryAccept(Int32ProbeFilter filter)
        {
            try
            {
                return inner is IInt32ProbeFilterSource source && source.TryAccept(filter);
            }
            catch (Exception exception)
                when (exception is not (OperationCanceledException or DataSourceLifecycleException))
            {
                throw DataSourceLifecycleException.ForRead(schemaName, sourceName, alias, sourceContextId, exception);
            }
        }

        protected IAsyncEnumerable<IReadOnlyList<T>> GetChunksAsync(IAsyncRowSource<T> source) =>
            ReadAsync(source, schemaName, sourceName, alias, sourceContextId);

        public override IEnumerable<IReadOnlyList<T>> Chunks =>
            Read(inner, schemaName, sourceName, alias, sourceContextId);
    }

    private sealed class LifecycleProvider(ISchemaProvider inner) : ISchemaProvider
    {
        public ISchema GetSchema(string schema)
        {
            return OpenSchema(inner, schema, string.Empty, string.Empty, string.Empty);
        }
    }
}
