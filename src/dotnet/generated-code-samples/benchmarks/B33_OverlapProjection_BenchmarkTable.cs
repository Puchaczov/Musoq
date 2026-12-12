// === Parsed Query ===
/*
select q.Id as QueryId, g.Id as PauseId,
       OverlapStart(q.StartTime,q.EndTime,g.StartTime,g.EndTime) as SharedStart,
       OverlapEnd(q.StartTime,q.EndTime,g.StartTime,g.EndTime) as SharedEnd,
       OverlapDuration(q.StartTime,q.EndTime,g.StartTime,g.EndTime) as SharedDuration
from bench.executions() q
inner join bench.pauses() g
    on (q.StartTime, q.EndTime) overlaps (g.StartTime, g.EndTime)
order by q.Id, g.Id
*/

// === Logical Plan ===
/*
MultiStatement
  Project [q.Id as q.Id, q.StartTime as q.StartTime, q.EndTime as q.EndTime, g.Id as g.Id, g.StartTime as g.StartTime, g.EndTime as g.EndTime]
    Join [Inner] [Overlaps(q.StartTime, q.EndTime, g.StartTime, g.EndTime)]
      SchemaScan [#bench.executions() as q]
      SchemaScan [#bench.pauses() as g]
  Sort [q.Id, g.Id]
    Project [q.Id as QueryId, g.Id as PauseId, OverlapStart(q.StartTime, q.EndTime, g.StartTime, g.EndTime) as SharedStart, OverlapEnd(q.StartTime, q.EndTime, g.StartTime, g.EndTime) as SharedEnd, OverlapDuration(q.StartTime, q.EndTime, g.StartTime, g.EndTime) as SharedDuration]
      CteRef [qg as qg]
*/

// === Physical Plan ===
/*
PhysicalSort [q.Id, g.Id]
  PhysicalProject [q.Id as QueryId, g.Id as PauseId, OverlapStart(q.StartTime, q.EndTime, g.StartTime, g.EndTime) as SharedStart, OverlapEnd(q.StartTime, q.EndTime, g.StartTime, g.EndTime) as SharedEnd, OverlapDuration(q.StartTime, q.EndTime, g.StartTime, g.EndTime) as SharedDuration]
    PhysicalSortMergeJoin [Inner] [left: q.StartTime] [right: g.EndTime] [op: <] [paired: q.EndTime > g.StartTime] [residual: Overlaps(q.StartTime, q.EndTime, g.StartTime, g.EndTime)]
      PhysicalSchemaScan [#bench.executions() as q]
      PhysicalSchemaScan [#bench.pauses() as g]
*/

// === Execution Plan ===
/*
ExecutionPlan [compiled]
  Shapes
    SourceEntity [q: IntervalObservation]
      Id: int <- property Id
      StartTime: int <- property StartTime
      EndTime: int <- property EndTime
    SourceEntity [g: IntervalObservation]
      Id: int <- property Id
      StartTime: int <- property StartTime
      EndTime: int <- property EndTime
    Generated [ResultRow0]
      QueryId: int <- field QueryId
      PauseId: int <- field PauseId
      SharedStart: int? <- field SharedStart
      SharedEnd: int? <- field SharedEnd
      SharedDuration: long? <- field SharedDuration

  Body
    PhaseBoundary [Begin]
    PhaseBoundary [From]
    SourceScan [q: IntervalObservation] -> qRows
    SourceScan [g: IntervalObservation] -> gRows
    CreateShapeRows [result: ResultShape0 from ResultRow0]
    CreateRangeIndex [resultRangeIndex <- gRows by gRangeCandidate.EndTime <, gRangeCandidate.StartTime >]
    PhaseBoundary [Select]
    ChunkedForEach [q in qRows]
      RangeProbe [g <- resultRangeIndex where (q.StartTime, q.EndTime)]
        Let [startTime: int = q.StartTime]
        Let [endTime: int = q.EndTime]
        Let [startTime1: int = g.StartTime]
        Let [endTime1: int = g.EndTime]
        If [Overlaps(startTime, endTime, startTime1, endTime1, 1511828488250)]
          Let [resultIntervalStart: int? = MatchedStart(startTime, startTime1)]
          Let [resultIntervalEnd: int? = MatchedEnd(endTime, endTime1)]
          AppendShape [result <- ResultShape0(QueryId: q.Id, PauseId: g.Id, SharedStart: resultIntervalStart, SharedEnd: resultIntervalEnd, SharedDuration: MatchedDuration(resultIntervalStart, resultIntervalEnd))]
    SortOwnedBuffer [result by QueryId ASC, PauseId ASC, stable sequence __musoqSequence]
    ReturnDeferredTable [resultSorted: ResultShape0 from owned buffer result]
*/

// === Generated C# ===

// === SyntaxTree:  ===
namespace GeneratedSample_B33_OverlapProjection_BenchmarkTable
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
        private static readonly IReadOnlyCollection<ISchemaColumn> __schemaColumns_compiled_q_0 = Array.AsReadOnly(new ISchemaColumn[] { new Column("Id", typeof(int), 0), new Column("StartTime", typeof(int), 1), new Column("EndTime", typeof(int), 2) });
        private static readonly Column[] __columns_compiled_result_1 = new Column[]
        {
            new Column("QueryId", typeof(int), 0),
            new Column("PauseId", typeof(int), 1),
            new Column("SharedStart", typeof(int?), 2),
            new Column("SharedEnd", typeof(int?), 3),
            new Column("SharedDuration", typeof(long?), 4)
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
            return QueryRows.DeferredTable<ResultShape0>("resultSorted", __columns_compiled_result_1, (queryToken) => ComputeRows_compiled_0(queryContext.Provider!, queryContext.SourceRuntimeSettingsBySourceContextId, queryContext.SourceExecutionPlans, queryContext.Logger!, queryContext), queryContext.CancellationToken);
        }

        public Table Run(QueryRunContext queryContext)
        {
            return QueryRows.DeferredTable<ResultShape0>("resultSorted", __columns_compiled_result_1, (queryToken) => ComputeRows_compiled_0(queryContext.Provider!, queryContext.SourceRuntimeSettingsBySourceContextId, queryContext.SourceExecutionPlans, queryContext.Logger!, queryContext), queryContext.CancellationToken);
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
                var __qSchema = provider.GetSchema("#bench");
                var qRowsSource = SourceInvocation<Musoq.Benchmarks.Scenarios.IntervalObservation>.Open(__qSchema, "executions", new SourceExecutionContext("q:1", sourceExecutionPlans["q:1"], token, __schemaColumns_compiled_q_0, sourceRuntimeSettingsBySourceContextId["q:1"], logger, OnDataSourceProgress) { WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["q:1"].Identity) }, global::Musoq.Schema.SourceArguments.Empty);
                var qRows = __musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Benchmarks.Scenarios.IntervalObservation>(qRowsSource.Chunks, __musoqProgressContext, "q:1") : qRowsSource.Chunks;
                var __gSchema = provider.GetSchema("#bench");
                var gRowsSource = SourceInvocation<Musoq.Benchmarks.Scenarios.IntervalObservation>.Open(__gSchema, "pauses", new SourceExecutionContext("g:1", sourceExecutionPlans["g:1"], token, __schemaColumns_compiled_q_0, sourceRuntimeSettingsBySourceContextId["g:1"], logger, OnDataSourceProgress) { WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["g:1"].Identity) }, global::Musoq.Schema.SourceArguments.Empty);
                var gRows = __musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Benchmarks.Scenarios.IntervalObservation>(gRowsSource.Chunks, __musoqProgressContext, "g:1") : gRowsSource.Chunks;
                var result = new List<ResultShape0>();
                var resultRangeIndex = EvaluationHelper.CreatePairedRangeIndex<Musoq.Benchmarks.Scenarios.IntervalObservation, int>(gRows, (gRangeCandidate) => gRangeCandidate.EndTime, Musoq.Evaluator.IR.Expressions.BinaryOpKind.LessThan, (gRangeCandidate) => gRangeCandidate.StartTime, Musoq.Evaluator.IR.Expressions.BinaryOpKind.GreaterThan, token, true);
                OnPhaseChanged("compiled", QueryPhase.Select);
                foreach (var qChunk in qRows)
                {
                    if (qChunk is global::Musoq.Schema.DataSources.RowChunk<Musoq.Benchmarks.Scenarios.IntervalObservation> qChunkView)
                    {
                        if (qChunkView.Source is Musoq.Benchmarks.Scenarios.IntervalObservation[] qChunkViewArray)
                        {
                            int qChunkViewOffset = qChunkView.Offset;
                            for (int qIndex = 0, qIndexCount = qChunkView.Count; qIndex < qIndexCount; ++qIndex)
                            {
                                if ((qIndex & 1023) == 0)
                                {
                                    token.ThrowIfCancellationRequested();
                                }

                                var q = qChunkViewArray[qChunkViewOffset + qIndex];
                                foreach (var g in resultRangeIndex.Find(q.StartTime, q.EndTime))
                                {
                                    int startTime = q.StartTime;
                                    int endTime = q.EndTime;
                                    int startTime1 = g.StartTime;
                                    int endTime1 = g.EndTime;
                                    if (((bool?)Musoq.Evaluator.Helpers.IntervalOperations.Overlaps<int>(startTime, endTime, startTime1, endTime1, 1511828488250L)) == true)
                                    {
                                        int? resultIntervalStart = (int?)Musoq.Evaluator.Helpers.IntervalOperations.MatchedStart<int>(startTime, startTime1);
                                        int? resultIntervalEnd = (int?)Musoq.Evaluator.Helpers.IntervalOperations.MatchedEnd<int>(endTime, endTime1);
                                        result.Add(new ResultShape0(q.Id, g.Id, resultIntervalStart, resultIntervalEnd, (long?)Musoq.Evaluator.Helpers.IntervalOperations.MatchedDuration(resultIntervalStart, resultIntervalEnd)) { __musoqSequence = result.Count });
                                    }
                                }
                            }

                            continue;
                        }

                        if (qChunkView.Source is List<Musoq.Benchmarks.Scenarios.IntervalObservation> qChunkViewList)
                        {
                            int qChunkViewOffset = qChunkView.Offset;
                            for (int qIndex = 0, qIndexCount = qChunkView.Count; qIndex < qIndexCount; ++qIndex)
                            {
                                if ((qIndex & 1023) == 0)
                                {
                                    token.ThrowIfCancellationRequested();
                                }

                                var q = qChunkViewList[qChunkViewOffset + qIndex];
                                foreach (var g in resultRangeIndex.Find(q.StartTime, q.EndTime))
                                {
                                    int startTime = q.StartTime;
                                    int endTime = q.EndTime;
                                    int startTime1 = g.StartTime;
                                    int endTime1 = g.EndTime;
                                    if (((bool?)Musoq.Evaluator.Helpers.IntervalOperations.Overlaps<int>(startTime, endTime, startTime1, endTime1, 1511828488250L)) == true)
                                    {
                                        int? resultIntervalStart = (int?)Musoq.Evaluator.Helpers.IntervalOperations.MatchedStart<int>(startTime, startTime1);
                                        int? resultIntervalEnd = (int?)Musoq.Evaluator.Helpers.IntervalOperations.MatchedEnd<int>(endTime, endTime1);
                                        result.Add(new ResultShape0(q.Id, g.Id, resultIntervalStart, resultIntervalEnd, (long?)Musoq.Evaluator.Helpers.IntervalOperations.MatchedDuration(resultIntervalStart, resultIntervalEnd)) { __musoqSequence = result.Count });
                                    }
                                }
                            }

                            continue;
                        }
                    }

                    for (int qIndex = 0, qIndexCount = qChunk.Count; qIndex < qIndexCount; ++qIndex)
                    {
                        if ((qIndex & 1023) == 0)
                        {
                            token.ThrowIfCancellationRequested();
                        }

                        var q = qChunk[qIndex];
                        foreach (var g in resultRangeIndex.Find(q.StartTime, q.EndTime))
                        {
                            int startTime = q.StartTime;
                            int endTime = q.EndTime;
                            int startTime1 = g.StartTime;
                            int endTime1 = g.EndTime;
                            if (((bool?)Musoq.Evaluator.Helpers.IntervalOperations.Overlaps<int>(startTime, endTime, startTime1, endTime1, 1511828488250L)) == true)
                            {
                                int? resultIntervalStart = (int?)Musoq.Evaluator.Helpers.IntervalOperations.MatchedStart<int>(startTime, startTime1);
                                int? resultIntervalEnd = (int?)Musoq.Evaluator.Helpers.IntervalOperations.MatchedEnd<int>(endTime, endTime1);
                                result.Add(new ResultShape0(q.Id, g.Id, resultIntervalStart, resultIntervalEnd, (long?)Musoq.Evaluator.Helpers.IntervalOperations.MatchedDuration(resultIntervalStart, resultIntervalEnd)) { __musoqSequence = result.Count });
                            }
                        }
                    }
                }

                result.Sort(Comparer<ResultShape0>.Create((left, right) =>
                {
                    var comparison = left.QueryId.CompareTo(right.QueryId);
                    if (comparison != 0)
                        return comparison;
                    comparison = left.PauseId.CompareTo(right.PauseId);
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
            public ResultShape0(int QueryId, int PauseId, int? SharedStart, int? SharedEnd, long? SharedDuration)
            {
                this.QueryId = QueryId;
                this.PauseId = PauseId;
                this.SharedStart = SharedStart;
                this.SharedEnd = SharedEnd;
                this.SharedDuration = SharedDuration;
            }

            public int QueryId { get; private set; }
            public int PauseId { get; private set; }
            public int? SharedStart { get; private set; }
            public int? SharedEnd { get; private set; }
            public long? SharedDuration { get; private set; }
            public override int Count => 5;

            public override void VisitColumns<TVisitor>(ref TVisitor visitor)
            {
                global::Musoq.Evaluator.Tables.TypedColumnVisit.Apply(0, this.QueryId, ref visitor);
                global::Musoq.Evaluator.Tables.TypedColumnVisit.Apply(1, this.PauseId, ref visitor);
                global::Musoq.Evaluator.Tables.TypedColumnVisit.Apply(2, this.SharedStart, ref visitor);
                global::Musoq.Evaluator.Tables.TypedColumnVisit.Apply(3, this.SharedEnd, ref visitor);
                global::Musoq.Evaluator.Tables.TypedColumnVisit.Apply(4, this.SharedDuration, ref visitor);
            }

            public override T GetValue<T>(int columnIndex) => columnIndex switch
            {
                0 => global::Musoq.Evaluator.Tables.TypedColumnRead.Read<T, int>(this.QueryId),
                1 => global::Musoq.Evaluator.Tables.TypedColumnRead.Read<T, int>(this.PauseId),
                2 => global::Musoq.Evaluator.Tables.TypedColumnRead.Read<T, int?>(this.SharedStart),
                3 => global::Musoq.Evaluator.Tables.TypedColumnRead.Read<T, int?>(this.SharedEnd),
                4 => global::Musoq.Evaluator.Tables.TypedColumnRead.Read<T, long?>(this.SharedDuration),
                _ => throw new ArgumentOutOfRangeException(nameof(columnIndex))};
            public override bool HasColumn(string name) => name switch
            {
                "QueryId" => true,
                "PauseId" => true,
                "SharedStart" => true,
                "SharedEnd" => true,
                "SharedDuration" => true,
                _ => false
            };
            public override void AssignValue<T>(int columnNumber, T value)
            {
                global::Musoq.Evaluator.Tables.TypedColumnRead.Discard<T>(columnNumber switch
                {
                    0 => global::Musoq.Evaluator.Tables.TypedColumnRead.Read<T, int>(this.QueryId = global::Musoq.Evaluator.Tables.TypedColumnRead.Read<int, T>(value)),
                    1 => global::Musoq.Evaluator.Tables.TypedColumnRead.Read<T, int>(this.PauseId = global::Musoq.Evaluator.Tables.TypedColumnRead.Read<int, T>(value)),
                    2 => global::Musoq.Evaluator.Tables.TypedColumnRead.Read<T, int?>(this.SharedStart = global::Musoq.Evaluator.Tables.TypedColumnRead.Read<int?, T>(value)),
                    3 => global::Musoq.Evaluator.Tables.TypedColumnRead.Read<T, int?>(this.SharedEnd = global::Musoq.Evaluator.Tables.TypedColumnRead.Read<int?, T>(value)),
                    4 => global::Musoq.Evaluator.Tables.TypedColumnRead.Read<T, long?>(this.SharedDuration = global::Musoq.Evaluator.Tables.TypedColumnRead.Read<long?, T>(value)),
                    _ => throw new ArgumentOutOfRangeException(nameof(columnNumber))});
            }

            public int __musoqSequence { get; init; }
        }
    }
}
