// === Parsed Query ===
/*
with Coverage as (
    select IntervalUnion(Interval(q.StartTime,q.EndTime)) as Occupied
    from bench.executions() q
)
select Duration(c.Occupied) as Busy from Coverage c
*/

// === Logical Plan ===
/*
Cte
  Definition [Coverage]
    MultiStatement
      Project [1 as 1, AggRef(q.IntervalUnion(Interval(q.StartTime, q.EndTime))) as q.IntervalUnion(Interval(q.StartTime, q.EndTime))]
        Aggregate [keys: 1] [aggs: IntervalUnion(Interval(StartTime, EndTime))]
          SchemaScan [#bench.executions() as q]
      Project [q.IntervalUnion(Interval(q.StartTime, q.EndTime)) as Occupied]
        CteRef [qScore as qScore]
  Query
    MultiStatement
      Project [Duration(c.Occupied) as Busy]
        CteRef [Coverage as c]
*/

// === Physical Plan ===
/*
PhysicalCte
  Definition [Coverage]
    PhysicalMultiStatement
      PhysicalProject [AggRef(q.IntervalUnion(Interval(q.StartTime, q.EndTime))) as q.IntervalUnion(Interval(q.StartTime, q.EndTime))]
        PhysicalSingleKeyAggregate [key: 1 (Int16)] [aggs: IntervalUnion(Interval(StartTime, EndTime))]
          PhysicalSchemaScan [#bench.executions() as q]
      PhysicalProject [q.IntervalUnion(Interval(q.StartTime, q.EndTime)) as Occupied]
        PhysicalCteRef [qScore as qScore]
  Query
    PhysicalMultiStatement
      PhysicalProject [Duration(c.Occupied) as Busy]
        PhysicalCteRef [Coverage as c]
*/

// === Execution Plan ===
/*
ExecutionPlan [compiled]
  Shapes
    SourceEntity [q: IntervalObservation]
      StartTime: int <- property StartTime
      EndTime: int <- property EndTime
    AggregateGroup [Cte0AggregateGroup; keys: 0; typed aggs: 1]
    Generated [Cte0Row0]
      Occupied: IntervalSet<int>? <- field Occupied
    TableRow [c]
      Occupied: IntervalSet<int>? <- field Occupied
    Generated [ResultRow0]
      Busy: long? <- field Busy

  Body
    PhaseBoundary [Begin]
    PhaseBoundary [Begin:cte0]
    PhaseBoundary [From:cte0]
    SourceScan [q: IntervalObservation] -> cte0_qRows
    CreateTable [cte0: Cte0Row0]
    CreateAggregateContext [cte0RootGroup, cte0Group, cte0GroupsToFinalize; typed: Cte0AggregateGroup]
    ChunkedForEach [q in cte0_qRows]
      EnsureAggregateGroup [cte0Group; typed: Cte0AggregateGroup]
      Let [startTime: int = q.StartTime]
      Let [endTime: int = q.EndTime]
      Let [create: Interval<int>? = Create(startTime, endTime)]
      TypedAggregateSet [Set(cte0Group.__agg0, create)]
    EnsureCapacity [cte0 <- cte0GroupsToFinalize.Count]
    PhaseBoundary [Select:cte0]
    ForEach [cte0FinalGroup in cte0GroupsToFinalize]
      AppendRow [cte0 <- Cte0Row0(Occupied: q.IntervalUnion(Interval(q.StartTime, q.EndTime)))]
    StoreTable [cte0 -> _cteRowResults.Slot0: List<Cte0Row0>]
    PhaseBoundary [End:cte0]
    CreateShapeRows [result: ResultRow0 from ResultRow0]
    PhaseBoundary [From]
    ForEach [c in _cteRowResults.Slot0]
      AppendShape [result <- ResultRow0(Busy: Duration(c.Occupied))]
    PhaseBoundary [Select]
    ReturnDeferredTable [result: ResultRow0 <- ResultRow0]
*/

// === Generated C# ===

// === SyntaxTree:  ===
namespace GeneratedSample_B34_IntervalSetCte_BenchmarkTable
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
        private static readonly Column[] __columns_compiled_cte0_1 = new Column[]
        {
            new Column("Occupied", typeof(Musoq.Plugins.IntervalSet<int>?), 0)
        };
        private static readonly Column[] __columns_compiled_result_2 = new Column[]
        {
            new Column("Busy", typeof(long?), 0)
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
            return QueryRows.DeferredTable<ResultRow0>("result", __columns_compiled_result_2, (queryToken) => ComputeRows_compiled_0(queryContext.Provider!, queryContext.SourceRuntimeSettingsBySourceContextId, queryContext.SourceExecutionPlans, queryContext.Logger!, queryContext), queryContext.CancellationToken);
        }

        public Table Run(QueryRunContext queryContext)
        {
            return QueryRows.DeferredTable<ResultRow0>("result", __columns_compiled_result_2, (queryToken) => ComputeRows_compiled_0(queryContext.Provider!, queryContext.SourceRuntimeSettingsBySourceContextId, queryContext.SourceExecutionPlans, queryContext.Logger!, queryContext), queryContext.CancellationToken);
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
                var _cteRowResults = new CteRowResults();
                var __musoqExecutionState = ExecutionState.Capture(queryContext.TypedParameters);
                ScriptParameterBinder.ValidateNoUnknownParameters(__musoqExecutionState, Array.Empty<string>());
                var __musoqFinalShapeRows = new List<ResultRow0>();
                OnPhaseChanged("compiled", QueryPhase.Begin);
                _cteRowResults.Slot0 = BuildCte0(provider, sourceRuntimeSettingsBySourceContextId, sourceExecutionPlans, logger, token, __musoqProgressContext, OnDataSourceProgress, OnQueryProgress, OnPhaseChanged, _cteRowResults);
                OnPhaseChanged("compiled", QueryPhase.From);
                var __storedTable0Rows = _cteRowResults.Slot0;
                for (int __storedTable0Index = 0; __storedTable0Index < __storedTable0Rows.Count; ++__storedTable0Index)
                {
                    if ((__storedTable0Index & 1023) == 0)
                    {
                        token.ThrowIfCancellationRequested();
                    }

                    Cte0Row0 c = __storedTable0Rows[__storedTable0Index];
                    __musoqFinalShapeRows.Add(new ResultRow0((long?)Musoq.Evaluator.Helpers.IntervalOperations.Duration(c.Occupied)));
                }

                OnPhaseChanged("compiled", QueryPhase.Select);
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

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        private static List<Cte0Row0> BuildCte0(Musoq.Schema.ISchemaProvider provider, IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> sourceRuntimeSettingsBySourceContextId, IReadOnlyDictionary<string, SourceExecutionPlan> sourceExecutionPlans, Microsoft.Extensions.Logging.ILogger logger, CancellationToken token, QueryRunContext? __musoqProgressContext, Musoq.Schema.DataSourceEventHandler OnDataSourceProgress, Musoq.Evaluator.QueryProgressEventHandler OnQueryProgress, Action<string, QueryPhase> OnPhaseChanged, CteRowResults _cteRowResults)
        {
            OnPhaseChanged("compiled:cte0", QueryPhase.Begin);
            try
            {
                var __cte0_qSchema = provider.GetSchema("#bench");
                var cte0_qRowsSource = SourceInvocation<Musoq.Benchmarks.Scenarios.IntervalObservation>.Open(__cte0_qSchema, "executions", new SourceExecutionContext("q:1", sourceExecutionPlans["q:1"], token, __schemaColumns_compiled_q_0, sourceRuntimeSettingsBySourceContextId["q:1"], logger, OnDataSourceProgress) { WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["q:1"].Identity) }, global::Musoq.Schema.SourceArguments.Empty);
                var cte0_qRows = __musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Benchmarks.Scenarios.IntervalObservation>(cte0_qRowsSource.Chunks, __musoqProgressContext, "q:1") : cte0_qRowsSource.Chunks;
                var cte0 = new List<Cte0Row0>();
                var cte0GroupsToFinalize = new List<Cte0AggregateGroup>();
                Cte0AggregateGroup cte0Group = new Cte0AggregateGroup();
                cte0GroupsToFinalize.Add(cte0Group);
                foreach (var qChunk in cte0_qRows)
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
                                if (cte0Group == null)
                                {
                                    cte0Group = new Cte0AggregateGroup();
                                    cte0GroupsToFinalize.Add(cte0Group);
                                }

                                int startTime = q.StartTime;
                                int endTime = q.EndTime;
                                Musoq.Plugins.Interval<int>? create = (Musoq.Plugins.Interval<int>?)Musoq.Evaluator.Helpers.IntervalOperations.Create<int>(startTime, endTime);
                                Musoq.Plugins.IntervalUnionKernel<int>.Set(ref cte0Group.__agg0, (Musoq.Plugins.Interval<int>?)create);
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
                                if (cte0Group == null)
                                {
                                    cte0Group = new Cte0AggregateGroup();
                                    cte0GroupsToFinalize.Add(cte0Group);
                                }

                                int startTime = q.StartTime;
                                int endTime = q.EndTime;
                                Musoq.Plugins.Interval<int>? create = (Musoq.Plugins.Interval<int>?)Musoq.Evaluator.Helpers.IntervalOperations.Create<int>(startTime, endTime);
                                Musoq.Plugins.IntervalUnionKernel<int>.Set(ref cte0Group.__agg0, (Musoq.Plugins.Interval<int>?)create);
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
                        if (cte0Group == null)
                        {
                            cte0Group = new Cte0AggregateGroup();
                            cte0GroupsToFinalize.Add(cte0Group);
                        }

                        int startTime = q.StartTime;
                        int endTime = q.EndTime;
                        Musoq.Plugins.Interval<int>? create = (Musoq.Plugins.Interval<int>?)Musoq.Evaluator.Helpers.IntervalOperations.Create<int>(startTime, endTime);
                        Musoq.Plugins.IntervalUnionKernel<int>.Set(ref cte0Group.__agg0, (Musoq.Plugins.Interval<int>?)create);
                    }
                }

                cte0.EnsureCapacity(cte0GroupsToFinalize.Count);
                foreach (var cte0FinalGroup in cte0GroupsToFinalize)
                {
                    token.ThrowIfCancellationRequested();
                    cte0.Add(new Cte0Row0(Musoq.Plugins.IntervalUnionKernel<int>.Get(in cte0FinalGroup.__agg0)));
                }

                return cte0;
            }
            finally
            {
                OnPhaseChanged("compiled:cte0", QueryPhase.End);
            }
        }

        private sealed class Cte0AggregateGroup
        {
            public Musoq.Plugins.IntervalUnionKernel<int>.State __agg0;
            public Cte0AggregateGroup()
            {
                Musoq.Plugins.IntervalUnionKernel<int>.Reset(ref this.__agg0);
            }

            public void MergeFrom(Cte0AggregateGroup source)
            {
                Musoq.Plugins.IntervalUnionKernel<int>.Merge(ref this.__agg0, in source.__agg0);
            }
        }

        private sealed class Cte0Row0
        {
            public Musoq.Plugins.IntervalSet<int>? Occupied { get; }

            public Cte0Row0(Musoq.Plugins.IntervalSet<int>? __value0)
            {
                Occupied = __value0;
            }
        }

        private sealed class ResultRow0 : Row
        {
            public long? Busy { get; private set; }

            public ResultRow0(long? __value0)
            {
                Busy = __value0;
            }

            public override int Count => 1;

            public override void VisitColumns<TVisitor>(ref TVisitor visitor)
            {
                global::Musoq.Evaluator.Tables.TypedColumnVisit.Apply(0, this.Busy, ref visitor);
            }

            public override T GetValue<T>(int columnIndex) => columnIndex switch
            {
                0 => global::Musoq.Evaluator.Tables.TypedColumnRead.Read<T, long?>(this.Busy),
                _ => throw new ArgumentOutOfRangeException(nameof(columnIndex))};
            public override bool HasColumn(string name) => name switch
            {
                "Busy" => true,
                _ => false
            };
            public override void AssignValue<T>(int columnNumber, T value)
            {
                global::Musoq.Evaluator.Tables.TypedColumnRead.Discard<T>(columnNumber switch
                {
                    0 => global::Musoq.Evaluator.Tables.TypedColumnRead.Read<T, long?>(this.Busy = global::Musoq.Evaluator.Tables.TypedColumnRead.Read<long?, T>(value)),
                    _ => throw new ArgumentOutOfRangeException(nameof(columnNumber))});
            }
        }

        private sealed class CteRowResults
        {
            public List<Cte0Row0> Slot0;
        }
    }
}
