// === Parsed Query ===
/*
select CoveredDuration(Interval(q.StartTime,q.EndTime)) as Busy,
    PeakConcurrency(Interval(q.StartTime,q.EndTime)) as Peak
from bench.executions() q
*/

// === Logical Plan ===
/*
MultiStatement
  Project [1 as 1, AggRef(q.PeakConcurrency(Interval(q.StartTime, q.EndTime))) as q.PeakConcurrency(Interval(q.StartTime, q.EndTime)), AggRef(q.CoveredDuration(Interval(q.StartTime, q.EndTime))) as q.CoveredDuration(Interval(q.StartTime, q.EndTime))]
    Aggregate [keys: 1] [aggs: PeakConcurrency(Interval(StartTime, EndTime)), CoveredDuration(Interval(StartTime, EndTime))]
      SchemaScan [#bench.executions() as q]
  Project [q.CoveredDuration(Interval(q.StartTime, q.EndTime)) as Busy, q.PeakConcurrency(Interval(q.StartTime, q.EndTime)) as Peak]
    CteRef [qScore as qScore]
*/

// === Physical Plan ===
/*
PhysicalMultiStatement
  PhysicalProject [AggRef(q.PeakConcurrency(Interval(q.StartTime, q.EndTime))) as q.PeakConcurrency(Interval(q.StartTime, q.EndTime)), AggRef(q.CoveredDuration(Interval(q.StartTime, q.EndTime))) as q.CoveredDuration(Interval(q.StartTime, q.EndTime))]
    PhysicalSingleKeyAggregate [key: 1 (Int16)] [aggs: PeakConcurrency(Interval(StartTime, EndTime)), CoveredDuration(Interval(StartTime, EndTime))]
      PhysicalSchemaScan [#bench.executions() as q]
  PhysicalProject [q.CoveredDuration(Interval(q.StartTime, q.EndTime)) as Busy, q.PeakConcurrency(Interval(q.StartTime, q.EndTime)) as Peak]
    PhysicalCteRef [qScore as qScore]
*/

// === Execution Plan ===
/*
ExecutionPlan [compiled]
  Shapes
    SourceEntity [q: IntervalObservation]
      StartTime: int <- property StartTime
      EndTime: int <- property EndTime
    AggregateGroup [ResultAggregateGroup; keys: 0; typed aggs: 2]
    Generated [ResultRow0]
      Busy: long? <- field Busy
      Peak: long? <- field Peak

  Body
    PhaseBoundary [Begin]
    PhaseBoundary [From]
    SourceScan [q: IntervalObservation] -> qRows
    CreateShapeRows [result: ResultRow0 from ResultRow0]
    CreateAggregateContext [rootGroup, group, groupsToFinalize; typed: ResultAggregateGroup]
    ChunkedForEach [q in qRows]
      EnsureAggregateGroup [group; typed: ResultAggregateGroup]
      Let [startTime: int = q.StartTime]
      Let [endTime: int = q.EndTime]
      Let [create: Interval<int>? = Create(startTime, endTime)]
      TypedAggregateSet [Set(group.__agg0, create)]
      Let [startTime1: int = q.StartTime]
      Let [endTime1: int = q.EndTime]
      Let [create1: Interval<int>? = Create(startTime1, endTime1)]
      TypedAggregateSet [Set(group.__agg1, create1)]
    EnsureShapeCapacity [result <- groupsToFinalize.Count]
    PhaseBoundary [Select]
    ForEach [finalGroup in groupsToFinalize]
      AppendShape [result <- ResultRow0(Busy: q.CoveredDuration(Interval(q.StartTime, q.EndTime)), Peak: q.PeakConcurrency(Interval(q.StartTime, q.EndTime)))]
    ReturnDeferredTable [result: ResultRow0 <- ResultRow0]
*/

// === Generated C# ===

// === SyntaxTree:  ===
namespace GeneratedSample_B34_UnorderedCoverage_BenchmarkTable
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
        private static readonly IReadOnlyCollection<ISchemaColumn> __schemaColumns_compiled_q_0 = Array.AsReadOnly(new ISchemaColumn[] { new Column("StartTime", typeof(int), 0), new Column("EndTime", typeof(int), 1) });
        private static readonly Column[] __columns_compiled_result_1 = new Column[]
        {
            new Column("Busy", typeof(long?), 0),
            new Column("Peak", typeof(long?), 1)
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
            return QueryRows.DeferredTable<ResultRow0>("result", __columns_compiled_result_1, (queryToken) => ComputeRows_compiled_0(queryContext.Provider!, queryContext.SourceRuntimeSettingsBySourceContextId, queryContext.SourceExecutionPlans, queryContext.Logger!, queryContext), queryContext.CancellationToken);
        }

        public Table Run(QueryRunContext queryContext)
        {
            return QueryRows.DeferredTable<ResultRow0>("result", __columns_compiled_result_1, (queryToken) => ComputeRows_compiled_0(queryContext.Provider!, queryContext.SourceRuntimeSettingsBySourceContextId, queryContext.SourceExecutionPlans, queryContext.Logger!, queryContext), queryContext.CancellationToken);
        }

        private IEnumerable<ResultRow0> ComputeShapeRows_compiled_0(ISchemaProvider provider, IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> sourceRuntimeSettingsBySourceContextId, IReadOnlyDictionary<string, SourceExecutionPlan> sourceExecutionPlans, ILogger logger, QueryRunContext queryContext)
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
                var __musoqFinalShapeRows = new List<ResultRow0>();
                OnPhaseChanged("compiled", QueryPhase.Begin);
                OnPhaseChanged("compiled", QueryPhase.From);
                var __qSchema = provider.GetSchema("#bench");
                var qRowsSource = SourceInvocation<Musoq.Benchmarks.Scenarios.IntervalObservation>.Open(__qSchema, "executions", new SourceExecutionContext("q:1", sourceExecutionPlans["q:1"], token, __schemaColumns_compiled_q_0, sourceRuntimeSettingsBySourceContextId["q:1"], logger, OnDataSourceProgress) { WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["q:1"].Identity) }, global::Musoq.Schema.SourceArguments.Empty);
                var qRows = __musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Benchmarks.Scenarios.IntervalObservation>(qRowsSource.Chunks, __musoqProgressContext, "q:1") : qRowsSource.Chunks;
                var groupsToFinalize = new List<ResultAggregateGroup>();
                ResultAggregateGroup group = new ResultAggregateGroup();
                groupsToFinalize.Add(group);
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
                                if (group == null)
                                {
                                    group = new ResultAggregateGroup();
                                    groupsToFinalize.Add(group);
                                }

                                int startTime = q.StartTime;
                                int endTime = q.EndTime;
                                Musoq.Plugins.Interval<int>? create = (Musoq.Plugins.Interval<int>?)Musoq.Evaluator.Helpers.IntervalOperations.Create<int>(startTime, endTime);
                                Musoq.Plugins.PeakConcurrencyKernel<int>.Set(ref group.__agg0, (Musoq.Plugins.Interval<int>?)create);
                                int startTime1 = q.StartTime;
                                int endTime1 = q.EndTime;
                                Musoq.Plugins.Interval<int>? create1 = (Musoq.Plugins.Interval<int>?)Musoq.Evaluator.Helpers.IntervalOperations.Create<int>(startTime1, endTime1);
                                Musoq.Plugins.CoveredDurationKernel<int, long, Musoq.Plugins.IntIntervalMeasure>.Set(ref group.__agg1, (Musoq.Plugins.Interval<int>?)create1);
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
                                if (group == null)
                                {
                                    group = new ResultAggregateGroup();
                                    groupsToFinalize.Add(group);
                                }

                                int startTime = q.StartTime;
                                int endTime = q.EndTime;
                                Musoq.Plugins.Interval<int>? create = (Musoq.Plugins.Interval<int>?)Musoq.Evaluator.Helpers.IntervalOperations.Create<int>(startTime, endTime);
                                Musoq.Plugins.PeakConcurrencyKernel<int>.Set(ref group.__agg0, (Musoq.Plugins.Interval<int>?)create);
                                int startTime1 = q.StartTime;
                                int endTime1 = q.EndTime;
                                Musoq.Plugins.Interval<int>? create1 = (Musoq.Plugins.Interval<int>?)Musoq.Evaluator.Helpers.IntervalOperations.Create<int>(startTime1, endTime1);
                                Musoq.Plugins.CoveredDurationKernel<int, long, Musoq.Plugins.IntIntervalMeasure>.Set(ref group.__agg1, (Musoq.Plugins.Interval<int>?)create1);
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
                        if (group == null)
                        {
                            group = new ResultAggregateGroup();
                            groupsToFinalize.Add(group);
                        }

                        int startTime = q.StartTime;
                        int endTime = q.EndTime;
                        Musoq.Plugins.Interval<int>? create = (Musoq.Plugins.Interval<int>?)Musoq.Evaluator.Helpers.IntervalOperations.Create<int>(startTime, endTime);
                        Musoq.Plugins.PeakConcurrencyKernel<int>.Set(ref group.__agg0, (Musoq.Plugins.Interval<int>?)create);
                        int startTime1 = q.StartTime;
                        int endTime1 = q.EndTime;
                        Musoq.Plugins.Interval<int>? create1 = (Musoq.Plugins.Interval<int>?)Musoq.Evaluator.Helpers.IntervalOperations.Create<int>(startTime1, endTime1);
                        Musoq.Plugins.CoveredDurationKernel<int, long, Musoq.Plugins.IntIntervalMeasure>.Set(ref group.__agg1, (Musoq.Plugins.Interval<int>?)create1);
                    }
                }

                __musoqFinalShapeRows.EnsureCapacity(groupsToFinalize.Count);
                OnPhaseChanged("compiled", QueryPhase.Select);
                foreach (var finalGroup in groupsToFinalize)
                {
                    token.ThrowIfCancellationRequested();
                    __musoqFinalShapeRows.Add(new ResultRow0(Musoq.Plugins.CoveredDurationKernel<int, long, Musoq.Plugins.IntIntervalMeasure>.Get(in finalGroup.__agg1), Musoq.Plugins.PeakConcurrencyKernel<int>.Get(in finalGroup.__agg0)));
                }

                return __musoqFinalShapeRows;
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

        private IEnumerable<ResultRow0> ComputeRows_compiled_0(ISchemaProvider provider, IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> sourceRuntimeSettingsBySourceContextId, IReadOnlyDictionary<string, SourceExecutionPlan> sourceExecutionPlans, ILogger logger, QueryRunContext queryContext)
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

        private sealed class ResultAggregateGroup
        {
            public Musoq.Plugins.PeakConcurrencyKernel<int>.State __agg0;
            public Musoq.Plugins.CoveredDurationKernel<int, long, Musoq.Plugins.IntIntervalMeasure>.State __agg1;
            public ResultAggregateGroup()
            {
                Musoq.Plugins.PeakConcurrencyKernel<int>.Reset(ref this.__agg0);
                Musoq.Plugins.CoveredDurationKernel<int, long, Musoq.Plugins.IntIntervalMeasure>.Reset(ref this.__agg1);
            }

            public void MergeFrom(ResultAggregateGroup source)
            {
                Musoq.Plugins.PeakConcurrencyKernel<int>.Merge(ref this.__agg0, in source.__agg0);
                Musoq.Plugins.CoveredDurationKernel<int, long, Musoq.Plugins.IntIntervalMeasure>.Merge(ref this.__agg1, in source.__agg1);
            }
        }

        private sealed class ResultRow0 : Row
        {
            public long? Busy { get; private set; }
            public long? Peak { get; private set; }

            public ResultRow0(long? __value0, long? __value1)
            {
                Busy = __value0;
                Peak = __value1;
            }

            public override int Count => 2;

            public override void VisitColumns<TVisitor>(ref TVisitor visitor)
            {
                global::Musoq.Evaluator.Tables.TypedColumnVisit.Apply(0, this.Busy, ref visitor);
                global::Musoq.Evaluator.Tables.TypedColumnVisit.Apply(1, this.Peak, ref visitor);
            }

            public override T GetValue<T>(int columnIndex) => columnIndex switch
            {
                0 => global::Musoq.Evaluator.Tables.TypedColumnRead.Read<T, long?>(this.Busy),
                1 => global::Musoq.Evaluator.Tables.TypedColumnRead.Read<T, long?>(this.Peak),
                _ => throw new ArgumentOutOfRangeException(nameof(columnIndex))};
            public override bool HasColumn(string name) => name switch
            {
                "Busy" => true,
                "Peak" => true,
                _ => false
            };
            public override void AssignValue<T>(int columnNumber, T value)
            {
                global::Musoq.Evaluator.Tables.TypedColumnRead.Discard<T>(columnNumber switch
                {
                    0 => global::Musoq.Evaluator.Tables.TypedColumnRead.Read<T, long?>(this.Busy = global::Musoq.Evaluator.Tables.TypedColumnRead.Read<long?, T>(value)),
                    1 => global::Musoq.Evaluator.Tables.TypedColumnRead.Read<T, long?>(this.Peak = global::Musoq.Evaluator.Tables.TypedColumnRead.Read<long?, T>(value)),
                    _ => throw new ArgumentOutOfRangeException(nameof(columnNumber))});
            }
        }
    }
}
