// === Parsed Query ===
/*
select g.Id as EventId, q.Id as QueryId
from bench.pauses() g
inner join bench.executions() q
    on g.EndTime >= q.StartTime and g.EndTime < q.EndTime
order by g.Id, q.Id
*/

// === Logical Plan ===
/*
MultiStatement
  Project [g.Id as g.Id, g.EndTime as g.EndTime, q.Id as q.Id, q.StartTime as q.StartTime, q.EndTime as q.EndTime]
    Join [Inner] [((g.EndTime >= q.StartTime) AND (g.EndTime < q.EndTime))]
      SchemaScan [#bench.pauses() as g]
      SchemaScan [#bench.executions() as q]
  Sort [g.Id, q.Id]
    Project [g.Id as EventId, q.Id as QueryId]
      CteRef [gq as gq]
*/

// === Physical Plan ===
/*
PhysicalSort [g.Id, q.Id]
  PhysicalProject [g.Id as EventId, q.Id as QueryId]
    PhysicalSortMergeJoin [Inner] [left: g.EndTime] [right: q.EndTime] [op: <] [paired: g.EndTime >= q.StartTime] [residual: TRUE]
      PhysicalSchemaScan [#bench.pauses() as g]
      PhysicalSchemaScan [#bench.executions() as q]
*/

// === Execution Plan ===
/*
ExecutionPlan [compiled]
  Shapes
    SourceEntity [g: IntervalObservation]
      Id: int <- property Id
      EndTime: int <- property EndTime
    SourceEntity [q: IntervalObservation]
      Id: int <- property Id
      StartTime: int <- property StartTime
      EndTime: int <- property EndTime
    Generated [ResultRow0]
      EventId: int <- field EventId
      QueryId: int <- field QueryId

  Body
    PhaseBoundary [Begin]
    PhaseBoundary [From]
    SourceScan [g: IntervalObservation] -> gRows
    SourceScan [q: IntervalObservation] -> qRows
    CreateShapeRows [result: ResultShape0 from ResultRow0]
    CreateRangeIndex [resultRangeIndex <- qRows by qRangeCandidate.EndTime <, qRangeCandidate.StartTime >=]
    PhaseBoundary [Select]
    ChunkedForEach [g in gRows]
      RangeProbe [q <- resultRangeIndex where (g.EndTime, g.EndTime)]
        If [TRUE]
          AppendShape [result <- ResultShape0(EventId: g.Id, QueryId: q.Id)]
    SortOwnedBuffer [result by EventId ASC, QueryId ASC, stable sequence __musoqSequence]
    ReturnDeferredTable [resultSorted: ResultShape0 from owned buffer result]
*/

// === Generated C# ===

// === SyntaxTree:  ===
namespace GeneratedSample_B33_PointInRange_BenchmarkTable
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Microsoft.Extensions.Logging;
    using Musoq.Schema;
    using Musoq.Schema.Optimization;
    using Musoq.Evaluator;
    using Musoq.Evaluator.Tables;
    using Musoq.Evaluator.Helpers;
    using Musoq.Evaluator.Runtime;
    using Musoq.Schema.DataSources;
    using System.Linq;

    public sealed class CompiledQuery : BaseOperations, ITableRunnable, IContextTableRunnable, IQueryProgressSource, IParameterizedRunnable, ITypedParameterizedRunnable
    {
        private static readonly IReadOnlyCollection<ISchemaColumn> __schemaColumns_compiled_g_0 = Array.AsReadOnly(new ISchemaColumn[] { new Column("Id", typeof(int), 0), new Column("EndTime", typeof(int), 1) });
        private static readonly IReadOnlyCollection<ISchemaColumn> __schemaColumns_compiled_q_1 = Array.AsReadOnly(new ISchemaColumn[] { new Column("Id", typeof(int), 0), new Column("StartTime", typeof(int), 1), new Column("EndTime", typeof(int), 2) });
        private static readonly Column[] __columns_compiled_result_2 = new Column[]
        {
            new Column("EventId", typeof(int), 0),
            new Column("QueryId", typeof(int), 1)
        };
        public ISchemaProvider Provider { get; set; }
        public IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> SourceRuntimeSettingsBySourceContextId { get; set; }
        public IReadOnlyDictionary<string, IReadOnlyList<SourceRuntimeSettingDescription>> SourceRuntimeSettingDescriptionsBySourceContextId { get; set; }
        public IReadOnlyDictionary<string, SourceExecutionPlan> SourceExecutionPlans { get; set; }
        public ILogger Logger { get; set; }
        public TypedParameterSnapshot TypedParameters { get; set; } = TypedParameterSnapshot.Empty;
        public IReadOnlyList<ScriptParameterDefinition> ParameterDefinitions { get; } = Array.Empty<ScriptParameterDefinition>();
        public IReadOnlyList<ScriptParameterContract> ParameterContracts { get; } = Array.Empty<ScriptParameterContract>();

        public event QueryPhaseEventHandler PhaseChanged;
        public event DataSourceEventHandler DataSourceProgress;
        public event QueryProgressEventHandler QueryProgress;
        public Table Run(CancellationToken token)
        {
            var queryContext = new QueryRunContext(token, TypedParameters, PhaseChanged, DataSourceProgress, this, queryId: "compiled", provider: Provider, sourceRuntimeSettingsBySourceContextId: SourceRuntimeSettingsBySourceContextId, sourceRuntimeSettingDescriptionsBySourceContextId: SourceRuntimeSettingDescriptionsBySourceContextId, sourceExecutionPlans: SourceExecutionPlans, logger: Logger, queryProgress: QueryProgress);
            return QueryRows.DeferredTable<ResultShape0>("resultSorted", __columns_compiled_result_2, (queryToken) => ComputeRows_compiled_0(queryContext.Provider!, queryContext.SourceRuntimeSettingsBySourceContextId, queryContext.SourceExecutionPlans, queryContext.Logger!, queryContext), queryContext.CancellationToken);
        }

        public Table Run(QueryRunContext queryContext)
        {
            return QueryRows.DeferredTable<ResultShape0>("resultSorted", __columns_compiled_result_2, (queryToken) => ComputeRows_compiled_0(queryContext.Provider!, queryContext.SourceRuntimeSettingsBySourceContextId, queryContext.SourceExecutionPlans, queryContext.Logger!, queryContext), queryContext.CancellationToken);
        }

        private IEnumerable<ResultShape0> ComputeShapeRows_compiled_0(ISchemaProvider provider, IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> sourceRuntimeSettingsBySourceContextId, IReadOnlyDictionary<string, SourceExecutionPlan> sourceExecutionPlans, ILogger logger, QueryRunContext queryContext)
        {
            var token = queryContext.CancellationToken;
            var __musoqProgressContext = queryContext.QueryProgress == null ? null : queryContext;
            Action<string, QueryPhase> OnPhaseChanged = queryContext.NotifyPhaseChanged;
            DataSourceEventHandler OnDataSourceProgress = queryContext.NotifyDataSourceProgress;
            QueryProgressEventHandler OnQueryProgress = queryContext.QueryProgress;
            try
            {
                var __musoqExecutionState = ExecutionState.Capture(queryContext.TypedParameters);
                ScriptParameterBinder.ValidateNoUnknownParameters(__musoqExecutionState, Array.Empty<string>());
                OnPhaseChanged("compiled", QueryPhase.Begin);
                OnPhaseChanged("compiled", QueryPhase.From);
                var __gSchema = provider.GetSchema("#bench");
                var gRowsSource = SourceInvocation<Musoq.Benchmarks.Scenarios.IntervalObservation>.Open(__gSchema, "pauses", new SourceExecutionContext("g:1", sourceExecutionPlans["g:1"], token, __schemaColumns_compiled_g_0, sourceRuntimeSettingsBySourceContextId["g:1"], logger, OnDataSourceProgress) { WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["g:1"].Identity) }, global::Musoq.Schema.SourceArguments.Empty);
                var gRows = __musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Benchmarks.Scenarios.IntervalObservation>(gRowsSource.Chunks, __musoqProgressContext, "g:1") : gRowsSource.Chunks;
                var __qSchema = provider.GetSchema("#bench");
                var qRowsSource = SourceInvocation<Musoq.Benchmarks.Scenarios.IntervalObservation>.Open(__qSchema, "executions", new SourceExecutionContext("q:1", sourceExecutionPlans["q:1"], token, __schemaColumns_compiled_q_1, sourceRuntimeSettingsBySourceContextId["q:1"], logger, OnDataSourceProgress) { WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["q:1"].Identity) }, global::Musoq.Schema.SourceArguments.Empty);
                var qRows = __musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Benchmarks.Scenarios.IntervalObservation>(qRowsSource.Chunks, __musoqProgressContext, "q:1") : qRowsSource.Chunks;
                var result = new List<ResultShape0>();
                var resultRangeIndex = EvaluationHelper.CreatePairedRangeIndex<Musoq.Benchmarks.Scenarios.IntervalObservation, int>(qRows, (qRangeCandidate) => qRangeCandidate.EndTime, Musoq.Evaluator.IR.Expressions.BinaryOpKind.LessThan, (qRangeCandidate) => qRangeCandidate.StartTime, Musoq.Evaluator.IR.Expressions.BinaryOpKind.GreaterOrEqual, token);
                OnPhaseChanged("compiled", QueryPhase.Select);
                foreach (var gChunk in gRows)
                {
                    if (gChunk is global::Musoq.Schema.DataSources.RowChunk<Musoq.Benchmarks.Scenarios.IntervalObservation> gChunkView)
                    {
                        if (gChunkView.Source is Musoq.Benchmarks.Scenarios.IntervalObservation[] gChunkViewArray)
                        {
                            int gChunkViewOffset = gChunkView.Offset;
                            for (int gIndex = 0, gIndexCount = gChunkView.Count; gIndex < gIndexCount; ++gIndex)
                            {
                                if ((gIndex & 1023) == 0)
                                {
                                    token.ThrowIfCancellationRequested();
                                }

                                var g = gChunkViewArray[gChunkViewOffset + gIndex];
                                foreach (var q in resultRangeIndex.Find(g.EndTime, g.EndTime))
                                {
                                    if (true)
                                    {
                                        result.Add(new ResultShape0(g.Id, q.Id) { __musoqSequence = result.Count });
                                    }
                                }
                            }

                            continue;
                        }

                        if (gChunkView.Source is List<Musoq.Benchmarks.Scenarios.IntervalObservation> gChunkViewList)
                        {
                            int gChunkViewOffset = gChunkView.Offset;
                            for (int gIndex = 0, gIndexCount = gChunkView.Count; gIndex < gIndexCount; ++gIndex)
                            {
                                if ((gIndex & 1023) == 0)
                                {
                                    token.ThrowIfCancellationRequested();
                                }

                                var g = gChunkViewList[gChunkViewOffset + gIndex];
                                foreach (var q in resultRangeIndex.Find(g.EndTime, g.EndTime))
                                {
                                    if (true)
                                    {
                                        result.Add(new ResultShape0(g.Id, q.Id) { __musoqSequence = result.Count });
                                    }
                                }
                            }

                            continue;
                        }
                    }

                    for (int gIndex = 0, gIndexCount = gChunk.Count; gIndex < gIndexCount; ++gIndex)
                    {
                        if ((gIndex & 1023) == 0)
                        {
                            token.ThrowIfCancellationRequested();
                        }

                        var g = gChunk[gIndex];
                        foreach (var q in resultRangeIndex.Find(g.EndTime, g.EndTime))
                        {
                            if (true)
                            {
                                result.Add(new ResultShape0(g.Id, q.Id) { __musoqSequence = result.Count });
                            }
                        }
                    }
                }

                result.Sort(Comparer<ResultShape0>.Create((left, right) =>
                {
                    var comparison = left.EventId.CompareTo(right.EventId);
                    if (comparison != 0)
                        return comparison;
                    comparison = left.QueryId.CompareTo(right.QueryId);
                    if (comparison != 0)
                        return comparison;
                    return left.__musoqSequence.CompareTo(right.__musoqSequence);
                }));
                return result;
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

        private IEnumerable<ResultShape0> ComputeRows_compiled_0(ISchemaProvider provider, IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> sourceRuntimeSettingsBySourceContextId, IReadOnlyDictionary<string, SourceExecutionPlan> sourceExecutionPlans, ILogger logger, QueryRunContext queryContext)
        {
            foreach (var __musoqShapeRow in ComputeShapeRows_compiled_0(provider, sourceRuntimeSettingsBySourceContextId, sourceExecutionPlans, logger, queryContext))
            {
                yield return __musoqShapeRow;
            }
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        private void OnPhaseChanged(string queryId, QueryPhase phase)
        {
            PhaseChanged?.Invoke(this, new QueryPhaseEventArgs(queryId, phase));
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        private void OnDataSourceProgress(object sender, DataSourceEventArgs e)
        {
            DataSourceProgress?.Invoke(this, e);
        }

        private sealed class ResultShape0 : Row
        {
            public ResultShape0(int EventId, int QueryId)
            {
                this.EventId = EventId;
                this.QueryId = QueryId;
            }

            public int EventId { get; private set; }
            public int QueryId { get; private set; }
            public override int Count => 2;

            public override void VisitColumns<TVisitor>(ref TVisitor visitor)
            {
                global::Musoq.Evaluator.Tables.TypedColumnVisit.Apply(0, this.EventId, ref visitor);
                global::Musoq.Evaluator.Tables.TypedColumnVisit.Apply(1, this.QueryId, ref visitor);
            }

            public override T GetValue<T>(int columnIndex) => columnIndex switch
            {
                0 => global::Musoq.Evaluator.Tables.TypedColumnRead.Read<T, int>(this.EventId),
                1 => global::Musoq.Evaluator.Tables.TypedColumnRead.Read<T, int>(this.QueryId),
                _ => throw new ArgumentOutOfRangeException(nameof(columnIndex))};
            public override bool HasColumn(string name) => name switch
            {
                "EventId" => true,
                "QueryId" => true,
                _ => false
            };
            public override void AssignValue<T>(int columnNumber, T value)
            {
                global::Musoq.Evaluator.Tables.TypedColumnRead.Discard<T>(columnNumber switch
                {
                    0 => global::Musoq.Evaluator.Tables.TypedColumnRead.Read<T, int>(this.EventId = global::Musoq.Evaluator.Tables.TypedColumnRead.Read<int, T>(value)),
                    1 => global::Musoq.Evaluator.Tables.TypedColumnRead.Read<T, int>(this.QueryId = global::Musoq.Evaluator.Tables.TypedColumnRead.Read<int, T>(value)),
                    _ => throw new ArgumentOutOfRangeException(nameof(columnNumber))});
            }

            public int __musoqSequence { get; init; }
        }
    }
}
