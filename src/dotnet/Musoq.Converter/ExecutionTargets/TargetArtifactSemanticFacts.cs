using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Threading;
using Musoq.Evaluator;
using Musoq.Evaluator.IR.CodeGeneration;
using Musoq.Runtime;
using Musoq.Schema;
using Musoq.Schema.Optimization;
using SchemaFromNode = Musoq.Parser.Nodes.From.SchemaFromNode;

namespace Musoq.Converter.Build;

internal sealed record TargetArtifactSemanticFacts
{
    public TargetArtifactSemanticFacts(
        QueryResultMode queryResultMode,
        Type? outputType,
        IReadOnlyList<ScriptParameterDefinition>? scriptParameterDefinitions,
        IReadOnlyList<ScriptVariableDefinition>? scriptVariableDefinitions,
        IReadOnlyDictionary<SchemaFromNode, ISchemaColumn[]>? usedColumns,
        IReadOnlyDictionary<string, ISchemaColumn[]>? pipelineInferredColumns,
        IReadOnlyDictionary<SchemaFromNode, SourcePlanRequest>? sourcePlanRequestsPerSchema,
        CancellationToken cancellationToken = default,
        IReadOnlyDictionary<string, SourceExecutionPermissions>? sourceExecutionPermissions = null,
        IReadOnlyDictionary<string, SourcePlanResult>? sourcePlanResults = null
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        QueryResultMode = queryResultMode;
        OutputType = outputType;
        ScriptParameterDefinitions = Freeze(scriptParameterDefinitions, cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        ScriptVariableDefinitions = Freeze(scriptVariableDefinitions, cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        UsedColumns = FreezeSchemaColumnsBySource(usedColumns, cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        PipelineInferredColumns = pipelineInferredColumns is null
            ? null
            : FreezeSchemaColumnsByAlias(pipelineInferredColumns, cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        SourcePlanRequestsPerSchema = FreezeSourcePlanRequests(sourcePlanRequestsPerSchema, cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        PortableOutputTypeName = FormatTypeName(outputType);
        PortableScriptParameters = Freeze(scriptParameterDefinitions?.Select(CreateParameterFact), cancellationToken);
        PortableScriptVariables = Freeze(scriptVariableDefinitions?.Select(CreateVariableFact), cancellationToken);
        PortableUsedColumns = Freeze(
            (usedColumns ?? new Dictionary<SchemaFromNode, ISchemaColumn[]>()).Select(
                entry => new TargetArtifactSourceColumnsFact(
                    CreateSourceFact(entry.Key),
                    Freeze(entry.Value.Select(CreateColumnFact), cancellationToken)
                )
            ),
            cancellationToken
        );
        cancellationToken.ThrowIfCancellationRequested();
        PortablePipelineInferredColumns = pipelineInferredColumns is null
            ? null
            : Freeze(
                pipelineInferredColumns.Select(entry => new TargetArtifactAliasColumnsFact(
                    entry.Key,
                    Freeze(entry.Value.Select(CreateColumnFact), cancellationToken)
                )),
                cancellationToken
            );
        cancellationToken.ThrowIfCancellationRequested();
        PortableSourcePlanSignatures = Freeze(
            (sourcePlanRequestsPerSchema ?? new Dictionary<SchemaFromNode, SourcePlanRequest>()).Select(entry =>
                CreateSourcePlanFact(
                    entry.Key,
                    entry.Value,
                    cancellationToken,
                    sourcePlanResults?.GetValueOrDefault(entry.Key.Id)
                )
            ),
            cancellationToken
        );
        SourceScheduling = Freeze(
            sourceExecutionPermissions?.Select(static source => new TargetArtifactSourceSchedulingFact(
                source.Key,
                (int)source.Value
            )),
            cancellationToken
        );
        cancellationToken.ThrowIfCancellationRequested();
    }

    public QueryResultMode QueryResultMode { get; }

    public Type? OutputType { get; }

    public IReadOnlyList<ScriptParameterDefinition> ScriptParameterDefinitions { get; }

    public IReadOnlyList<ScriptVariableDefinition> ScriptVariableDefinitions { get; }

    public IReadOnlyDictionary<SchemaFromNode, ISchemaColumn[]> UsedColumns { get; }

    public IReadOnlyDictionary<string, ISchemaColumn[]>? PipelineInferredColumns { get; }

    public IReadOnlyDictionary<SchemaFromNode, SourcePlanRequest> SourcePlanRequestsPerSchema { get; }

    public string? PortableOutputTypeName { get; }

    public IReadOnlyList<TargetArtifactScriptParameterFact> PortableScriptParameters { get; }

    public IReadOnlyList<TargetArtifactScriptVariableFact> PortableScriptVariables { get; }

    public IReadOnlyList<TargetArtifactSourceColumnsFact> PortableUsedColumns { get; }

    public IReadOnlyList<TargetArtifactAliasColumnsFact>? PortablePipelineInferredColumns { get; }

    public IReadOnlyList<TargetArtifactSourcePlanFact> PortableSourcePlanSignatures { get; }

    public IReadOnlyList<TargetArtifactSourceSchedulingFact> SourceScheduling { get; }

    internal string? SubqueryReuseSignature { get; init; }

    public static TargetArtifactSemanticFacts Empty { get; } =
        new(
            QueryResultMode.Rows,
            null,
            [],
            [],
            new Dictionary<SchemaFromNode, ISchemaColumn[]>(),
            null,
            new Dictionary<SchemaFromNode, SourcePlanRequest>()
        );

    private static IReadOnlyList<T> Freeze<T>(IEnumerable<T>? values, CancellationToken cancellationToken)
    {
        if (values is null)
            return Array.AsReadOnly(Array.Empty<T>());

        var frozen = new List<T>();
        foreach (var value in values)
        {
            cancellationToken.ThrowIfCancellationRequested();
            frozen.Add(value);
        }

        return Array.AsReadOnly(frozen.ToArray());
    }

    private static TargetArtifactScriptParameterFact CreateParameterFact(ScriptParameterDefinition parameter)
    {
        return new TargetArtifactScriptParameterFact(
            parameter.Name,
            FormatTypeName(parameter.ParameterType) ?? "<null>",
            parameter.HasDefaultValue,
            FormatTypeName(parameter.DefaultValue?.GetType()) ?? "<null>"
        );
    }

    private static TargetArtifactScriptVariableFact CreateVariableFact(ScriptVariableDefinition variable)
    {
        return new TargetArtifactScriptVariableFact(
            variable.Name,
            FormatTypeName(variable.VariableType) ?? "<null>",
            variable.CanUseConstKeyword,
            FormatTypeName(variable.Value?.GetType()) ?? "<null>"
        );
    }

    private static TargetArtifactSourceFact CreateSourceFact(SchemaFromNode source)
    {
        return new TargetArtifactSourceFact(
            source.Id ?? string.Empty,
            source.Schema ?? string.Empty,
            source.Method ?? string.Empty,
            source.Alias ?? string.Empty,
            source.QueryId.ToString(CultureInfo.InvariantCulture)
        );
    }

    private static TargetArtifactColumnFact CreateColumnFact(ISchemaColumn column)
    {
        return new TargetArtifactColumnFact(
            column.ColumnIndex,
            column.ColumnName,
            column.IntendedTypeName,
            FormatTypeName(column.ColumnType) ?? "<null>",
            FormatTypeName(column.SourceReadType) ?? "<null>",
            column.EnumType?.Fingerprint ?? "<null>",
            FreezeDictionary(column.ReadModifiers)
        )
        {
            Stability = column.Stability,
        };
    }

    private static TargetArtifactSourceColumnRefFact CreateSourceColumnRefFact(SourceColumnRef column)
    {
        return new TargetArtifactSourceColumnRefFact(column.Name, FreezeDictionary(column.ReadModifiers));
    }

    private static TargetArtifactOrderByFact CreateOrderByFact(OrderByExpression order)
    {
        return new TargetArtifactOrderByFact(CreateSourceColumnRefFact(order.Column), order.Direction.ToString());
    }

    private static TargetArtifactSourcePlanFact CreateSourcePlanFact(
        SchemaFromNode source,
        SourcePlanRequest request,
        CancellationToken cancellationToken,
        SourcePlanResult? result
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        return new TargetArtifactSourcePlanFact(
            CreateSourceFact(source),
            request.Identity.SchemaName,
            request.Identity.MethodName,
            request.Identity.SourceContextId,
            request.Identity.Alias,
            Freeze(request.RequiredColumns.Select(CreateSourceColumnRefFact), cancellationToken),
            Freeze(request.OrderBy.Select(CreateOrderByFact), cancellationToken),
            request.Skip?.ToString(CultureInfo.InvariantCulture) ?? "<null>",
            request.Take?.ToString(CultureInfo.InvariantCulture) ?? "<null>",
            FormatTypeName(request.Predicate?.GetType()) ?? "<null>"
        )
        {
            RequestedComputedProjectionFingerprints = CreateComputedProjectionFingerprints(
                request.RequestedComputedProjections,
                cancellationToken
            ),
            AcceptedComputedProjectionFingerprints = CreateComputedProjectionFingerprints(
                result?.AcceptedComputedProjections ?? [],
                cancellationToken
            ),
            ResidualComputedProjectionFingerprints = CreateComputedProjectionFingerprints(
                result?.ResidualComputedProjections ?? [],
                cancellationToken
            ),
            ReorderableKey = result?.KeyStatistics?.ColumnName,
            Int32ProbeFilterColumn = result?.Int32ProbeFilterColumn,
            Replayability = request.Replayability,
        };
    }

    private static IReadOnlyList<string> CreateComputedProjectionFingerprints(
        IReadOnlyList<SourceComputedProjection> projections,
        CancellationToken cancellationToken
    )
    {
        var fingerprints = new List<string>(projections.Count);
        foreach (var projection in projections.OrderBy(static projection => projection.Name, StringComparer.Ordinal))
        {
            cancellationToken.ThrowIfCancellationRequested();
            fingerprints.Add(
                $"{projection.Name}:{SourceScalarExpressionFingerprint.Compute(projection.Expression)}:{projection.Stability}"
            );
        }

        return fingerprints;
    }

    private static string? FormatTypeName(Type? type)
    {
        return type?.AssemblyQualifiedName;
    }

    private static IReadOnlyDictionary<TKey, TValue> FreezeDictionary<TKey, TValue>(
        IReadOnlyDictionary<TKey, TValue>? values
    )
        where TKey : notnull
    {
        return new ReadOnlyDictionary<TKey, TValue>(
            values is null ? new Dictionary<TKey, TValue>() : new Dictionary<TKey, TValue>(values)
        );
    }

    private static IReadOnlyDictionary<SchemaFromNode, SourcePlanRequest> FreezeSourcePlanRequests(
        IReadOnlyDictionary<SchemaFromNode, SourcePlanRequest>? values,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var frozen = new Dictionary<SchemaFromNode, SourcePlanRequest>();
        foreach (var entry in values ?? new Dictionary<SchemaFromNode, SourcePlanRequest>())
        {
            cancellationToken.ThrowIfCancellationRequested();
            frozen.Add(entry.Key, entry.Value with { CancellationToken = CancellationToken.None });
        }

        return new ReadOnlyDictionary<SchemaFromNode, SourcePlanRequest>(frozen);
    }

    private static IReadOnlyDictionary<SchemaFromNode, ISchemaColumn[]> FreezeSchemaColumnsBySource(
        IReadOnlyDictionary<SchemaFromNode, ISchemaColumn[]>? values,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var frozen = new Dictionary<SchemaFromNode, ISchemaColumn[]>();
        foreach (var entry in values ?? new Dictionary<SchemaFromNode, ISchemaColumn[]>())
        {
            cancellationToken.ThrowIfCancellationRequested();
            frozen.Add(entry.Key, entry.Value.ToArray());
        }

        return new ReadOnlyDictionary<SchemaFromNode, ISchemaColumn[]>(frozen);
    }

    private static IReadOnlyDictionary<string, ISchemaColumn[]> FreezeSchemaColumnsByAlias(
        IReadOnlyDictionary<string, ISchemaColumn[]> values,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var frozen = new Dictionary<string, ISchemaColumn[]>(StringComparer.Ordinal);
        foreach (var entry in values)
        {
            cancellationToken.ThrowIfCancellationRequested();
            frozen.Add(entry.Key, entry.Value.ToArray());
        }

        return new ReadOnlyDictionary<string, ISchemaColumn[]>(frozen);
    }
}

internal sealed record TargetArtifactScriptParameterFact(
    string Name,
    string TypeName,
    bool HasDefaultValue,
    string DefaultValueTypeName
);

internal sealed record TargetArtifactScriptVariableFact(
    string Name,
    string TypeName,
    bool CanUseConstKeyword,
    string ValueTypeName
);

internal sealed record TargetArtifactSourceFact(string Id, string Schema, string Method, string Alias, string QueryId);

internal sealed record TargetArtifactColumnFact(
    int ColumnIndex,
    string ColumnName,
    string? IntendedTypeName,
    string ColumnTypeName,
    string SourceReadTypeName,
    string EnumTypeFingerprint,
    IReadOnlyDictionary<string, string> ReadModifiers
)
{
    public ColumnStability Stability { get; init; } = ColumnStability.Stable;
}

internal sealed record TargetArtifactSourceColumnsFact(
    TargetArtifactSourceFact Source,
    IReadOnlyList<TargetArtifactColumnFact> Columns
);

internal sealed record TargetArtifactAliasColumnsFact(string Alias, IReadOnlyList<TargetArtifactColumnFact> Columns);

internal sealed record TargetArtifactSourceColumnRefFact(
    string Name,
    IReadOnlyDictionary<string, string> ReadModifiers
);

internal sealed record TargetArtifactOrderByFact(TargetArtifactSourceColumnRefFact Column, string Direction);

internal sealed record TargetArtifactSourceSchedulingFact(string SourceId, int Permissions);

internal sealed record TargetArtifactSourcePlanFact(
    TargetArtifactSourceFact Source,
    string IdentitySchemaName,
    string IdentityMethodName,
    string IdentitySourceContextId,
    string IdentityAlias,
    IReadOnlyList<TargetArtifactSourceColumnRefFact> RequiredColumns,
    IReadOnlyList<TargetArtifactOrderByFact> OrderBy,
    string Skip,
    string Take,
    string PredicateTypeName
)
{
    public string? ReorderableKey { get; init; }
    public string? Int32ProbeFilterColumn { get; init; }
    public IReadOnlyList<string> RequestedComputedProjectionFingerprints { get; init; } = [];
    public IReadOnlyList<string> AcceptedComputedProjectionFingerprints { get; init; } = [];
    public IReadOnlyList<string> ResidualComputedProjectionFingerprints { get; init; } = [];

    public RowStreamReplayability Replayability { get; init; } = RowStreamReplayability.Unknown;
}
