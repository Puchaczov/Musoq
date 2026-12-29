using System;
using System.Collections.Generic;
using Musoq.Runtime;
using Musoq.Schema;
using Musoq.Schema.Optimization;

namespace Musoq.Targets.Execution;

internal sealed record QueryRuntimeBinding
{
    public QueryRuntimeBinding(
        ISchemaProvider schemaProvider,
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>>? sourceRuntimeSettingsBySourceContextId,
        IReadOnlyDictionary<
            string,
            IReadOnlyList<SourceRuntimeSettingDescription>
        >? sourceRuntimeSettingDescriptionsBySourceContextId,
        IReadOnlyDictionary<string, SourceExecutionPlan>? sourceExecutionPlans
    )
    {
        ArgumentNullException.ThrowIfNull(schemaProvider);

        SchemaProvider = schemaProvider;
        SourceRuntimeSettingsBySourceContextId = RuntimeBindingSnapshot.Settings(
            sourceRuntimeSettingsBySourceContextId
        );
        SourceRuntimeSettingDescriptionsBySourceContextId = RuntimeBindingSnapshot.Descriptions(
            sourceRuntimeSettingDescriptionsBySourceContextId
        );
        SourceExecutionPlans = RuntimeBindingSnapshot.Plans(sourceExecutionPlans);
    }

    public ISchemaProvider SchemaProvider { get; }

    public IReadOnlyDictionary<
        string,
        IReadOnlyDictionary<string, string>
    > SourceRuntimeSettingsBySourceContextId { get; }

    public IReadOnlyDictionary<
        string,
        IReadOnlyList<SourceRuntimeSettingDescription>
    > SourceRuntimeSettingDescriptionsBySourceContextId { get; }

    public IReadOnlyDictionary<string, SourceExecutionPlan> SourceExecutionPlans { get; }
}
