using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Musoq.Evaluator;
using Musoq.Runtime;
using Musoq.Schema.Optimization;

namespace Musoq.Converter;

public sealed class MusoqQueryBuilder
{
    private readonly string _query;
    private readonly List<InMemorySourceSlot> _sources = [];
    private readonly Dictionary<string, MusoqSourceRows> _defaultRows = new(StringComparer.OrdinalIgnoreCase);
    private ILoggerResolver _loggerResolver = NullLoggerResolver.Instance;
    private CompilationOptions _compilationOptions = new();

    internal MusoqQueryBuilder(string query)
    {
        if (string.IsNullOrWhiteSpace(query))
            throw new ArgumentException("Query cannot be null or whitespace.", nameof(query));

        _query = query;
    }

    public MusoqQueryBuilder Source<T>(
        string schemaName,
        string sourceName,
        SourceExecutionPermissions executionPermissions = SourceExecutionPermissions.None
    )
    {
        AddOrValidateSource<T>(schemaName, sourceName, executionPermissions);
        return this;
    }

    public MusoqQueryBuilder Source<T>(
        string schemaName,
        string sourceName,
        IEnumerable<IReadOnlyList<T>> chunks,
        SourceExecutionPermissions executionPermissions = SourceExecutionPermissions.None
    )
    {
        AddOrValidateSource<T>(schemaName, sourceName, executionPermissions);
        var binding = MusoqSourceRows.Create(schemaName, sourceName, chunks);
        _defaultRows[binding.SchemaName + "." + binding.SourceName] = binding;
        return this;
    }

    public MusoqQueryBuilder WithLoggerResolver(ILoggerResolver loggerResolver)
    {
        _loggerResolver = loggerResolver ?? throw new ArgumentNullException(nameof(loggerResolver));
        return this;
    }

    public MusoqQueryBuilder WithCompilationOptions(CompilationOptions compilationOptions)
    {
        _compilationOptions = compilationOptions ?? throw new ArgumentNullException(nameof(compilationOptions));
        return this;
    }

    public ICompiledTypedQuery<TOut> Compile<TOut>()
    {
        return Compile<TOut>(CancellationToken.None);
    }

    public ICompiledTypedQuery<TOut> Compile<TOut>(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var sourceBinding = CreateSourceBinding();
        var factory = InstanceCreator.CompileForTypedExecutionFactory<TOut>(
            _query,
            $"MusoqTyped_{Guid.NewGuid():N}",
            sourceBinding.CreateMetadataProvider(),
            _loggerResolver,
            _compilationOptions,
            sourceBinding.AdditionalReferenceTypes,
            cancellationToken
        );

        return new PublicCompiledTypedQuery<TOut>(factory, sourceBinding);
    }

    public CompiledTypedQueryArtifact CompileArtifact<TOut>()
    {
        return CompileArtifact<TOut>(CancellationToken.None);
    }

    public CompiledTypedQueryArtifact CompileArtifact<TOut>(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var sourceBinding = CreateSourceBinding();
        return InstanceCreator.CompileForTypedArtifact<TOut>(
            _query,
            $"MusoqTyped_{Guid.NewGuid():N}",
            sourceBinding.CreateMetadataProvider(),
            _loggerResolver,
            _compilationOptions,
            sourceBinding.AdditionalReferenceTypes,
            sourceBinding.Slots,
            cancellationToken
        );
    }

    public TypedQueryInspectionResult InspectTyped<TOut>()
    {
        return InspectTyped<TOut>(CancellationToken.None);
    }

    public TypedQueryInspectionResult InspectTyped<TOut>(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var sourceBinding = CreateSourceBinding();
        return InstanceCreator.CompileForTypedInspection<TOut>(
            _query,
            $"MusoqTypedInspection_{Guid.NewGuid():N}",
            sourceBinding.CreateMetadataProvider(),
            _loggerResolver,
            _compilationOptions,
            sourceBinding.AdditionalReferenceTypes,
            cancellationToken
        );
    }

    public ICompiledTypedProfileQuery<TOut> CompileForProfile<TOut>()
    {
        return CompileForProfile<TOut>(CancellationToken.None);
    }

    public ICompiledTypedProfileQuery<TOut> CompileForProfile<TOut>(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return new PublicCompiledTypedProfileQuery<TOut>(
            _query,
            CreateSourceBinding(),
            _loggerResolver,
            _compilationOptions,
            cancellationToken
        );
    }

    public IQueryResult<TOut> CompileAndRun<TOut>()
    {
        return CompileAndRun<TOut>(CancellationToken.None);
    }

    public IQueryResult<TOut> CompileAndRun<TOut>(CancellationToken token)
    {
        var sourceBinding = CreateSourceBinding();
        return Compile<TOut>(token).Run(token, sourceBinding.SnapshotDefaultRows(_defaultRows.Values));
    }

    /// <summary>Compiles synchronously and returns a single asynchronous row stream.</summary>
    public IAsyncQueryResult<TOut> CompileAndRunAsync<TOut>(CancellationToken token = default)
    {
        var sourceBinding = CreateSourceBinding();
        return Compile<TOut>(token).RunAsync(token, sourceBinding.SnapshotDefaultRows(_defaultRows.Values));
    }

    private InMemorySourceBinding CreateSourceBinding()
    {
        return new InMemorySourceBinding(_sources);
    }

    private void AddOrValidateSource<T>(
        string schemaName,
        string sourceName,
        SourceExecutionPermissions executionPermissions
    )
    {
        var slot = new InMemorySourceSlot(schemaName, sourceName, typeof(T), executionPermissions);
        var existing = _sources.FirstOrDefault(source =>
            string.Equals(source.Key, slot.Key, StringComparison.OrdinalIgnoreCase)
        );
        if (existing == null)
        {
            _sources.Add(slot);
            return;
        }

        if (existing.RowType != slot.RowType)
        {
            throw new InvalidOperationException(
                $"Source '#{slot.SchemaName}.{slot.SourceName}()' is already declared with row type '{existing.RowType.FullName}'."
            );
        }
        if (existing.ExecutionPermissions != executionPermissions)
            throw new InvalidOperationException(
                $"Source '#{slot.SchemaName}.{slot.SourceName}()' has conflicting execution permissions."
            );
    }
}
