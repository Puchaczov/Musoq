// === Parsed Query ===
/*
select label, metric, payload from #runtime.events() where 2 = runtimekey and runtimekey = 2 and true = enabled
*/

// === Logical Plan ===
/*
MultiStatement
  Project [ko3iko.Label as Label, ko3iko.Metric as Metric, ko3iko.Payload as Payload]
    Filter [(((2 = ko3iko.RuntimeKey) AND (ko3iko.RuntimeKey = 2)) AND (TRUE = ko3iko.Enabled))]
      SchemaScan [#runtime.events() as ko3iko]
*/

// === Physical Plan ===
/*
PhysicalMultiStatement
  PhysicalProject [ko3iko.Label as Label, ko3iko.Metric as Metric, ko3iko.Payload as Payload]
    PhysicalFilter [(((2 = ko3iko.RuntimeKey) AND (ko3iko.RuntimeKey = 2)) AND (TRUE = ko3iko.Enabled))]
      PhysicalSchemaScan [#runtime.events() as ko3iko] [candidates: (2 = ko3iko.RuntimeKey), (ko3iko.RuntimeKey = 2), (TRUE = ko3iko.Enabled)]
    Source [ko3iko:1] ko3iko | offered: (2 = ko3iko.RuntimeKey), (ko3iko.RuntimeKey = 2), (TRUE = ko3iko.Enabled) | accepted: none
    Source [ko3iko:1] ko3iko    Core filter: (((2 = ko3iko.RuntimeKey) AND (ko3iko.RuntimeKey = 2)) AND (TRUE = ko3iko.Enabled))
*/

// === Execution Plan ===
/*
ExecutionPlan [compiled]
  Shapes
    SourceEntity [ko3iko: RuntimeDynamicRow]
      Label: string <- property Label
      RuntimeKey: int <- property RuntimeKey
      Enabled: bool <- property Enabled
      Metric: double <- property Metric
      Payload: string <- property Payload
    Generated [ResultRow0]
      Label: string <- field Label
      Metric: double <- field Metric
      Payload: string <- field Payload

  Body
    PhaseBoundary [Begin]
    PhaseBoundary [From]
    SourceScan [ko3iko: RuntimeDynamicRow] -> ko3ikoRows
    BeginResult [result: ResultRow0 from ResultRow0]
    PhaseBoundary [Where]
    PhaseBoundary [Select]
    ChunkedForEach [ko3iko in ko3ikoRows]
      Let [runtimeKey: int = ko3iko.RuntimeKey]
      If [(((2 = runtimeKey) AND (runtimeKey = 2)) AND (TRUE = ko3iko.Enabled))]
        EmitRow [result <- ResultRow0(Label: ko3iko.Label, Metric: ko3iko.Metric, Payload: ko3iko.Payload)]
    CompleteResult [result: ResultRow0 <- ResultRow0]
*/

// === Generated C# ===

// === SyntaxTree:  ===
namespace GeneratedSample_Q232_PublicDynamicRootFilterProjection
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Microsoft.Extensions.Logging;
    using Musoq.Schema;
    using Musoq.Schema.Optimization;
    using Musoq.Runtime;
    using Musoq.Runtime.Tables;
    using Musoq.Runtime.Helpers;
    using Musoq.Schema.DataSources;
    using System.Linq;

    public sealed class CompiledQuery : BaseOperations, IRowRunnable, IQueryProgressSource, IParameterizedRunnable, ITypedParameterizedRunnable, IAsyncStreamRunnable<IReadOnlyRow>
    {
        private static readonly Column[] __columns_compiled_result_1 = new Column[]
        {
            new Column("Label", typeof(string), 0),
            new Column("Metric", typeof(double), 1),
            new Column("Payload", typeof(string), 2)
        };
        private static readonly IReadOnlyCollection<ISchemaColumn> __schemaColumns_compiled_ko3iko_0 = Array.AsReadOnly(new ISchemaColumn[] { new Column("Label", typeof(string), 0), new Column("RuntimeKey", typeof(int), 1), new Column("Enabled", typeof(bool), 2), new Column("Metric", typeof(double), 3), new Column("Payload", typeof(string), 4) });
        public ILogger Logger { get; set; }
        public IReadOnlyList<ScriptParameterContract> ParameterContracts { get; } = Array.Empty<ScriptParameterContract>();
        public IReadOnlyList<ScriptParameterDefinition> ParameterDefinitions { get; } = Array.Empty<ScriptParameterDefinition>();
        public ISchemaProvider Provider { get; set; }
        public ResultColumns ResultColumns { get; } = new ResultColumns(__columns_compiled_result_1);
        public IReadOnlyDictionary<string, SourceExecutionPlan> SourceExecutionPlans { get; set; }
        public IReadOnlyDictionary<string, IReadOnlyList<SourceRuntimeSettingDescription>> SourceRuntimeSettingDescriptionsBySourceContextId { get; set; }
        public IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> SourceRuntimeSettingsBySourceContextId { get; set; }
        public TypedParameterSnapshot TypedParameters { get; set; } = TypedParameterSnapshot.Empty;

        public event DataSourceEventHandler DataSourceProgress;
        public event QueryPhaseEventHandler PhaseChanged;
        public event QueryProgressEventHandler QueryProgress;
        public IEnumerable<IReadOnlyRow> Stream(QueryRunContext queryContext)
        {
            return ComputeRows_compiled_0(queryContext);
        }

        public async IAsyncEnumerable<IReadOnlyRow> StreamAsync(QueryRunContext queryContext)
        {
            var provider = queryContext.Provider!;
            var sourceRuntimeSettingsBySourceContextId = queryContext.SourceRuntimeSettingsBySourceContextId;
            var sourceExecutionPlans = queryContext.SourceExecutionPlans;
            var logger = queryContext.Logger!;
            var token = queryContext.CancellationToken;
            var __musoqProgressContext = queryContext.QueryProgress == null ? null : queryContext;
            Action<string, QueryPhase> OnPhaseChanged = queryContext.NotifyPhaseChanged;
            DataSourceEventHandler OnDataSourceProgress = queryContext.NotifyDataSourceProgress;
            ScriptParameterBinder.ValidateNoParameters(queryContext.TypedParameters);
            try
            {
                OnPhaseChanged("compiled", QueryPhase.Begin);
                OnPhaseChanged("compiled", QueryPhase.From);
                var __ko3ikoSchema = provider.GetSchema("#runtime");
                var ko3ikoRowsSource = SourceInvocation<Musoq.Evaluator.Tests.Schema.RuntimeDynamic.RuntimeDynamicRow>.Open(__ko3ikoSchema, "events", new SourceExecutionContext("ko3iko:1", sourceExecutionPlans["ko3iko:1"], token, __schemaColumns_compiled_ko3iko_0, sourceRuntimeSettingsBySourceContextId["ko3iko:1"], logger, OnDataSourceProgress) { WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["ko3iko:1"].Identity) }, global::Musoq.Schema.SourceArguments.Empty);
                var ko3ikoRows = QueryProgressRuntime.ReadChunksAsync(ko3ikoRowsSource, queryContext, "ko3iko:1");
                OnPhaseChanged("compiled", QueryPhase.Where);
                OnPhaseChanged("compiled", QueryPhase.Select);
                await foreach (var ko3ikoChunk in ko3ikoRows.ConfigureAwait(false))
                {
                    for (int ko3ikoIndex = 0, ko3ikoIndexCount = ko3ikoChunk.Count; ko3ikoIndex < ko3ikoIndexCount; ++ko3ikoIndex)
                    {
                        if ((ko3ikoIndex & 1023) == 0)
                        {
                            token.ThrowIfCancellationRequested();
                        }

                        var ko3iko = ko3ikoChunk[ko3ikoIndex];
                        int runtimeKey = ko3iko.RuntimeKey;
                        if ((((2 == runtimeKey) && (runtimeKey == 2)) && (true == ko3iko.Enabled)))
                        {
                            yield return new ResultRow0(ko3iko.Label, ko3iko.Metric, ko3iko.Payload);
                        }
                    }
                }
            }
            finally
            {
                try
                {
                    __musoqProgressContext?.CompleteQueryProgress();
                }
                finally
                {
                    OnPhaseChanged("compiled", QueryPhase.End);
                }
            }
        }

        private IEnumerable<ResultRow0> ComputeRows_compiled_0(QueryRunContext queryContext)
        {
            var provider = queryContext.Provider!;
            var sourceRuntimeSettingsBySourceContextId = queryContext.SourceRuntimeSettingsBySourceContextId;
            var sourceExecutionPlans = queryContext.SourceExecutionPlans;
            var logger = queryContext.Logger!;
            var token = queryContext.CancellationToken;
            var __musoqProgressContext = queryContext.QueryProgress == null ? null : queryContext;
            Action<string, QueryPhase> OnPhaseChanged = queryContext.NotifyPhaseChanged;
            DataSourceEventHandler OnDataSourceProgress = queryContext.NotifyDataSourceProgress;
            ScriptParameterBinder.ValidateNoParameters(queryContext.TypedParameters);
            try
            {
                OnPhaseChanged("compiled", QueryPhase.Begin);
                OnPhaseChanged("compiled", QueryPhase.From);
                var __ko3ikoSchema = provider.GetSchema("#runtime");
                var ko3ikoRowsSource = SourceInvocation<Musoq.Evaluator.Tests.Schema.RuntimeDynamic.RuntimeDynamicRow>.Open(__ko3ikoSchema, "events", new SourceExecutionContext("ko3iko:1", sourceExecutionPlans["ko3iko:1"], token, __schemaColumns_compiled_ko3iko_0, sourceRuntimeSettingsBySourceContextId["ko3iko:1"], logger, OnDataSourceProgress) { WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["ko3iko:1"].Identity) }, global::Musoq.Schema.SourceArguments.Empty);
                var ko3ikoRows = __musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Evaluator.Tests.Schema.RuntimeDynamic.RuntimeDynamicRow>(ko3ikoRowsSource.Chunks, __musoqProgressContext, "ko3iko:1") : ko3ikoRowsSource.Chunks;
                OnPhaseChanged("compiled", QueryPhase.Where);
                OnPhaseChanged("compiled", QueryPhase.Select);
                foreach (var ko3ikoChunk in ko3ikoRows)
                {
                    var ko3ikoChunkView = ko3ikoChunk as global::Musoq.Schema.DataSources.RowChunk<Musoq.Evaluator.Tests.Schema.RuntimeDynamic.RuntimeDynamicRow>;
                    var ko3ikoChunkStorage = ko3ikoChunkView is null ? ko3ikoChunk : ko3ikoChunkView.Source;
                    var ko3ikoChunkOffset = ko3ikoChunkView is null ? 0 : ko3ikoChunkView.Offset;
                    var ko3ikoChunkArray = ko3ikoChunkStorage as Musoq.Evaluator.Tests.Schema.RuntimeDynamic.RuntimeDynamicRow[];
                    for (int ko3ikoIndex = 0, ko3ikoIndexCount = ko3ikoChunk.Count; ko3ikoIndex < ko3ikoIndexCount; ++ko3ikoIndex)
                    {
                        if ((ko3ikoIndex & 1023) == 0)
                        {
                            token.ThrowIfCancellationRequested();
                        }

                        var ko3iko = (ko3ikoChunkArray != null ? ko3ikoChunkArray[ko3ikoChunkOffset + ko3ikoIndex] : ko3ikoChunkStorage[ko3ikoChunkOffset + ko3ikoIndex]);
                        int runtimeKey = ko3iko.RuntimeKey;
                        if ((((2 == runtimeKey) && (runtimeKey == 2)) && (true == ko3iko.Enabled)))
                        {
                            yield return new ResultRow0(ko3iko.Label, ko3iko.Metric, ko3iko.Payload);
                        }
                    }
                }
            }
            finally
            {
                try
                {
                    __musoqProgressContext?.CompleteQueryProgress();
                }
                finally
                {
                    OnPhaseChanged("compiled", QueryPhase.End);
                }
            }
        }

        private sealed class ResultRow0 : Row
        {
            public ResultRow0(string __value0, double __value1, string __value2)
            {
                Label = __value0;
                Metric = __value1;
                Payload = __value2;
            }

            public override int Count => 3;
            public string Label { get; }
            public double Metric { get; }
            public string Payload { get; }

            public override T GetValue<T>(int columnIndex) => columnIndex switch
            {
                0 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, string>(this.Label),
                1 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, double>(this.Metric),
                2 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, string>(this.Payload),
                _ => throw new ArgumentOutOfRangeException(nameof(columnIndex))};
            public override void VisitColumns<TVisitor>(ref TVisitor visitor)
            {
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(0, this.Label, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(1, this.Metric, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(2, this.Payload, ref visitor);
            }
        }
    }
}
