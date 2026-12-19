// === Parsed Query ===
/*
select e.Id as EventId from bench.events() e
where (e.Started,e.Elapsed) overlaps (e.WindowStart,e.WindowEnd)
*/

// === Logical Plan ===
/*
MultiStatement
  Project [e.Id as EventId]
    Filter [(OverlapsDuration(e.Started, e.Elapsed, e.WindowStart, e.WindowEnd) = TRUE)]
      SchemaScan [#bench.events() as e]
*/

// === Physical Plan ===
/*
PhysicalMultiStatement
  PhysicalProject [e.Id as EventId]
    PhysicalFilter [(OverlapsDuration(e.Started, e.Elapsed, e.WindowStart, e.WindowEnd) = TRUE)]
      PhysicalSchemaScan [#bench.events() as e]
*/

// === Execution Plan ===
/*
ExecutionPlan [compiled]
  Shapes
    SourceEntity [e: TemporalObservation]
      Id: int <- property Id
      Started: DateTimeOffset <- property Started
      Elapsed: TimeSpan <- property Elapsed
      WindowStart: DateTimeOffset <- property WindowStart
      WindowEnd: DateTimeOffset <- property WindowEnd
    Generated [ResultRow0]
      EventId: int <- field EventId

  Body
    PhaseBoundary [Begin]
    PhaseBoundary [From]
    SourceScan [e: TemporalObservation] -> eRows
    BeginResult [result: ResultRow0 from ResultRow0]
    PhaseBoundary [Where]
    PhaseBoundary [Select]
    ChunkedForEach [e in eRows]
      If [(OverlapsDuration(e.Started, e.Elapsed, e.WindowStart, e.WindowEnd, 223338299450) = TRUE)]
        EmitRow [result <- ResultRow0(EventId: e.Id)]
    CompleteResult [result: ResultRow0 <- ResultRow0]
*/

// === Generated C# ===

// === SyntaxTree:  ===
namespace GeneratedSample_B34_TemporalDuration_BenchmarkStream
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
        private static readonly IReadOnlyCollection<ISchemaColumn> __schemaColumns_compiled_e_0 = Array.AsReadOnly(new ISchemaColumn[] { new Column("Id", typeof(int), 0), new Column("Started", typeof(DateTimeOffset), 1), new Column("Elapsed", typeof(TimeSpan), 2), new Column("WindowStart", typeof(DateTimeOffset), 3), new Column("WindowEnd", typeof(DateTimeOffset), 4) });
        private static readonly Column[] __columns_compiled_result_1 = new Column[]
        {
            new Column("EventId", typeof(int), 0)
        };
        public ISchemaProvider Provider { get; set; }
        public IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> SourceRuntimeSettingsBySourceContextId { get; set; }
        public IReadOnlyDictionary<string, IReadOnlyList<SourceRuntimeSettingDescription>> SourceRuntimeSettingDescriptionsBySourceContextId { get; set; }
        public IReadOnlyDictionary<string, SourceExecutionPlan> SourceExecutionPlans { get; set; }
        public ILogger Logger { get; set; }
        public TypedParameterSnapshot TypedParameters { get; set; } = TypedParameterSnapshot.Empty;
        public IReadOnlyList<ScriptParameterDefinition> ParameterDefinitions { get; } = Array.Empty<ScriptParameterDefinition>();
        public IReadOnlyList<ScriptParameterContract> ParameterContracts { get; } = Array.Empty<ScriptParameterContract>();
        public ResultColumns ResultColumns { get; } = new ResultColumns(__columns_compiled_result_1);

        public event QueryPhaseEventHandler PhaseChanged;
        public event DataSourceEventHandler DataSourceProgress;
        public event QueryProgressEventHandler QueryProgress;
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
                var __eSchema = provider.GetSchema("#bench");
                var eRowsSource = SourceInvocation<Musoq.Benchmarks.Scenarios.TemporalObservation>.Open(__eSchema, "events", new SourceExecutionContext("e:1", sourceExecutionPlans["e:1"], token, __schemaColumns_compiled_e_0, sourceRuntimeSettingsBySourceContextId["e:1"], logger, OnDataSourceProgress) { WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["e:1"].Identity) }, global::Musoq.Schema.SourceArguments.Empty);
                var eRows = QueryProgressRuntime.ReadChunksAsync(eRowsSource, queryContext, "e:1");
                OnPhaseChanged("compiled", QueryPhase.Where);
                OnPhaseChanged("compiled", QueryPhase.Select);
                await foreach (var eChunk in eRows.ConfigureAwait(false))
                {
                    for (int eIndex = 0, eIndexCount = eChunk.Count; eIndex < eIndexCount; ++eIndex)
                    {
                        if ((eIndex & 1023) == 0)
                        {
                            token.ThrowIfCancellationRequested();
                        }

                        var e = eChunk[eIndex];
                        if (((Operators.SqlCompare<bool?, bool>((bool?)Musoq.Runtime.Helpers.IntervalOperations.OverlapsDuration(e.Started, e.Elapsed, e.WindowStart, e.WindowEnd, 223338299450L), true, (bool? __sqlLeft, bool __sqlRight) => (__sqlLeft == __sqlRight)))) == true)
                        {
                            yield return new ResultRow0(e.Id);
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

        public IEnumerable<IReadOnlyRow> Stream(QueryRunContext queryContext)
        {
            return ComputeRows_compiled_0(queryContext);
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
                var __eSchema = provider.GetSchema("#bench");
                var eRowsSource = SourceInvocation<Musoq.Benchmarks.Scenarios.TemporalObservation>.Open(__eSchema, "events", new SourceExecutionContext("e:1", sourceExecutionPlans["e:1"], token, __schemaColumns_compiled_e_0, sourceRuntimeSettingsBySourceContextId["e:1"], logger, OnDataSourceProgress) { WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["e:1"].Identity) }, global::Musoq.Schema.SourceArguments.Empty);
                var eRows = __musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Benchmarks.Scenarios.TemporalObservation>(eRowsSource.Chunks, __musoqProgressContext, "e:1") : eRowsSource.Chunks;
                OnPhaseChanged("compiled", QueryPhase.Where);
                OnPhaseChanged("compiled", QueryPhase.Select);
                foreach (var eChunk in eRows)
                {
                    var eChunkView = eChunk as global::Musoq.Schema.DataSources.RowChunk<Musoq.Benchmarks.Scenarios.TemporalObservation>;
                    var eChunkStorage = eChunkView is null ? eChunk : eChunkView.Source;
                    var eChunkOffset = eChunkView is null ? 0 : eChunkView.Offset;
                    var eChunkArray = eChunkStorage as Musoq.Benchmarks.Scenarios.TemporalObservation[];
                    for (int eIndex = 0, eIndexCount = eChunk.Count; eIndex < eIndexCount; ++eIndex)
                    {
                        if ((eIndex & 1023) == 0)
                        {
                            token.ThrowIfCancellationRequested();
                        }

                        var e = (eChunkArray != null ? eChunkArray[eChunkOffset + eIndex] : eChunkStorage[eChunkOffset + eIndex]);
                        if (((Operators.SqlCompare<bool?, bool>((bool?)Musoq.Runtime.Helpers.IntervalOperations.OverlapsDuration(e.Started, e.Elapsed, e.WindowStart, e.WindowEnd, 223338299450L), true, (bool? __sqlLeft, bool __sqlRight) => (__sqlLeft == __sqlRight)))) == true)
                        {
                            yield return new ResultRow0(e.Id);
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
            public int EventId { get; }

            public ResultRow0(int __value0)
            {
                EventId = __value0;
            }

            public override int Count => 1;

            public override void VisitColumns<TVisitor>(ref TVisitor visitor)
            {
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(0, this.EventId, ref visitor);
            }

            public override T GetValue<T>(int columnIndex) => columnIndex switch
            {
                0 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.EventId),
                _ => throw new ArgumentOutOfRangeException(nameof(columnIndex))};
        }
    }
}
