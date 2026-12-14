// === Parsed Query ===
/*
with Processes as (
    select q.ProcessId,IntervalUnion(Interval(q.StartTime,q.EndTime)) as Occupied
    from bench.executions() q group by q.ProcessId
)
select CoveredDuration(p.Occupied) as Busy,PeakConcurrency(p.Occupied) as ActiveProcesses
from Processes p
*/

// === Logical Plan ===
/*
Cte
  Definition [Processes]
    MultiStatement
      Project [q.ProcessId as q.ProcessId, AggRef(q.IntervalUnion(Interval(q.StartTime, q.EndTime))) as q.IntervalUnion(Interval(q.StartTime, q.EndTime))]
        Aggregate [keys: q.ProcessId] [aggs: IntervalUnion(Interval(StartTime, EndTime))]
          SchemaScan [#bench.executions() as q]
      Project [q.ProcessId as ProcessId, q.IntervalUnion(Interval(q.StartTime, q.EndTime)) as Occupied]
        CteRef [qScore as qScore]
  Query
    MultiStatement
      Project [1 as 1, AggRef(p.PeakConcurrency(p.Occupied)) as p.PeakConcurrency(p.Occupied), AggRef(p.CoveredDuration(p.Occupied)) as p.CoveredDuration(p.Occupied)]
        Aggregate [keys: 1] [aggs: PeakConcurrency(Occupied), CoveredDuration(Occupied)]
          CteRef [Processes as p]
      Project [p.CoveredDuration(p.Occupied) as Busy, p.PeakConcurrency(p.Occupied) as ActiveProcesses]
        CteRef [pScore as pScore]
*/

// === Physical Plan ===
/*
PhysicalCte
  Definition [Processes]
    PhysicalMultiStatement
      PhysicalProject [q.ProcessId as q.ProcessId, AggRef(q.IntervalUnion(Interval(q.StartTime, q.EndTime))) as q.IntervalUnion(Interval(q.StartTime, q.EndTime))]
        PhysicalSingleKeyAggregate [key: q.ProcessId (Int32)] [aggs: IntervalUnion(Interval(StartTime, EndTime))]
          PhysicalSchemaScan [#bench.executions() as q]
      PhysicalProject [q.ProcessId as ProcessId, q.IntervalUnion(Interval(q.StartTime, q.EndTime)) as Occupied]
        PhysicalCteRef [qScore as qScore]
  Query
    PhysicalMultiStatement
      PhysicalProject [AggRef(p.PeakConcurrency(p.Occupied)) as p.PeakConcurrency(p.Occupied), AggRef(p.CoveredDuration(p.Occupied)) as p.CoveredDuration(p.Occupied)]
        PhysicalSingleKeyAggregate [key: 1 (Int16)] [aggs: PeakConcurrency(Occupied), CoveredDuration(Occupied)]
          PhysicalCteRef [Processes as p]
      PhysicalProject [p.CoveredDuration(p.Occupied) as Busy, p.PeakConcurrency(p.Occupied) as ActiveProcesses]
        PhysicalCteRef [pScore as pScore]
*/

// === Execution Plan ===
/*
ExecutionPlan [compiled]
  Shapes
    SourceEntity [q: IntervalObservation]
      ProcessId: int <- property ProcessId
      StartTime: int <- property StartTime
      EndTime: int <- property EndTime
    AggregateGroup [Cte0AggregateGroup; keys: 1; typed aggs: 1]
    Generated [Cte0Row0]
      ProcessId: int <- field ProcessId
      Occupied: IntervalSet<int>? <- field Occupied
    TableRow [p]
      ProcessId: int <- field ProcessId
      Occupied: IntervalSet<int>? <- field Occupied
    AggregateGroup [ResultAggregateGroup; keys: 0; typed aggs: 2]
    Generated [ResultRow0]
      Busy: long? <- field Busy
      ActiveProcesses: long? <- field ActiveProcesses

  Body
    PhaseBoundary [Begin]
    PhaseBoundary [Begin:cte0]
    PhaseBoundary [From:cte0]
    SourceScan [q: IntervalObservation] -> cte0_qRows
    CreateTable [cte0: Cte0Row0]
    PhaseBoundary [GroupBy:cte0]
    CreateSingleKeyAggregateContext [cte0Groups: int -> Cte0AggregateGroup]
    ChunkedForEach [q in cte0_qRows]
      GetOrAddSingleKeyAggregateGroup [cte0Group = cte0Groups[q.ProcessId] by q.ProcessId; typed: Cte0AggregateGroup]
      Let [startTime: int = q.StartTime]
      Let [endTime: int = q.EndTime]
      Let [create: Interval<int>? = Create(startTime, endTime)]
      TypedAggregateSet [Set(cte0Group.__agg0, create)]
    EnsureCapacity [cte0 <- cte0GroupsToFinalize.Count]
    PhaseBoundary [Select:cte0]
    ForEach [cte0FinalGroup in cte0GroupsToFinalize]
      AppendRow [cte0 <- Cte0Row0(ProcessId: cte0FinalGroup.q.ProcessId, Occupied: q.IntervalUnion(Interval(q.StartTime, q.EndTime)))]
    StoreTable [cte0 -> _cteRowResults.Slot0: List<Cte0Row0>]
    PhaseBoundary [End:cte0]
    CreateShapeRows [result: ResultRow0 from ResultRow0]
    CreateAggregateContext [rootGroup, group, groupsToFinalize; typed: ResultAggregateGroup]
    PhaseBoundary [From]
    ForEach [p in _cteRowResults.Slot0]
      EnsureAggregateGroup [group; typed: ResultAggregateGroup]
      Let [occupied: IntervalSet<int>? = p.Occupied]
      TypedAggregateSet [Set(group.__agg0, occupied)]
      Let [occupied1: IntervalSet<int>? = p.Occupied]
      TypedAggregateSet [Set(group.__agg1, occupied1)]
    EnsureShapeCapacity [result <- groupsToFinalize.Count]
    PhaseBoundary [Select]
    ForEach [finalGroup in groupsToFinalize]
      AppendShape [result <- ResultRow0(Busy: p.CoveredDuration(p.Occupied), ActiveProcesses: p.PeakConcurrency(p.Occupied))]
    ReturnDeferredTable [result: ResultRow0 <- ResultRow0]
*/

// === Generated C# ===

// === SyntaxTree:  ===
namespace GeneratedSample_B34_GroupedPeakConcurrency_BenchmarkTable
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
        private static readonly IReadOnlyCollection<ISchemaColumn> __schemaColumns_compiled_q_0 = Array.AsReadOnly(new ISchemaColumn[] { new Column("ProcessId", typeof(int), 0), new Column("StartTime", typeof(int), 1), new Column("EndTime", typeof(int), 2) });
        private static readonly Column[] __columns_compiled_cte0_1 = new Column[]
        {
            new Column("ProcessId", typeof(int), 0),
            new Column("Occupied", typeof(Musoq.Plugins.IntervalSet<int>?), 1)
        };
        private static readonly Column[] __columns_compiled_result_2 = new Column[]
        {
            new Column("Busy", typeof(long?), 0),
            new Column("ActiveProcesses", typeof(long?), 1)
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
                var groupsToFinalize = new List<ResultAggregateGroup>();
                ResultAggregateGroup group = new ResultAggregateGroup();
                groupsToFinalize.Add(group);
                OnPhaseChanged("compiled", QueryPhase.From);
                var __storedTable0Rows = _cteRowResults.Slot0;
                for (int __storedTable0Index = 0; __storedTable0Index < __storedTable0Rows.Count; ++__storedTable0Index)
                {
                    if ((__storedTable0Index & 1023) == 0)
                    {
                        token.ThrowIfCancellationRequested();
                    }

                    Cte0Row0 p = __storedTable0Rows[__storedTable0Index];
                    if (group == null)
                    {
                        group = new ResultAggregateGroup();
                        groupsToFinalize.Add(group);
                    }

                    Musoq.Plugins.IntervalSet<int>? occupied = p.Occupied;
                    Musoq.Plugins.PeakConcurrencySetKernel<int>.Set(ref group.__agg0, (Musoq.Plugins.IntervalSet<int>?)occupied);
                    Musoq.Plugins.IntervalSet<int>? occupied1 = p.Occupied;
                    Musoq.Plugins.CoveredDurationSetKernel<int, long, Musoq.Plugins.IntIntervalMeasure>.Set(ref group.__agg1, (Musoq.Plugins.IntervalSet<int>?)occupied1);
                }

                __musoqFinalShapeRows.EnsureCapacity(groupsToFinalize.Count);
                OnPhaseChanged("compiled", QueryPhase.Select);
                foreach (var finalGroup in groupsToFinalize)
                {
                    token.ThrowIfCancellationRequested();
                    __musoqFinalShapeRows.Add(new ResultRow0(Musoq.Plugins.CoveredDurationSetKernel<int, long, Musoq.Plugins.IntIntervalMeasure>.Get(in finalGroup.__agg1), Musoq.Plugins.PeakConcurrencySetKernel<int>.Get(in finalGroup.__agg0)));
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
                var cte0Groups = new Dictionary<int, Cte0AggregateGroup>();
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
                                int groupKey = q.ProcessId;
                                ref var cte0GroupRef = ref System.Runtime.InteropServices.CollectionsMarshal.GetValueRefOrAddDefault(cte0Groups, groupKey, out var cte0GroupExists);
                                if (!cte0GroupExists)
                                {
                                    cte0GroupRef = new Cte0AggregateGroup(groupKey);
                                    cte0GroupsToFinalize.Add(cte0GroupRef);
                                }

                                Cte0AggregateGroup cte0Group = cte0GroupRef;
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
                                int groupKey = q.ProcessId;
                                ref var cte0GroupRef = ref System.Runtime.InteropServices.CollectionsMarshal.GetValueRefOrAddDefault(cte0Groups, groupKey, out var cte0GroupExists);
                                if (!cte0GroupExists)
                                {
                                    cte0GroupRef = new Cte0AggregateGroup(groupKey);
                                    cte0GroupsToFinalize.Add(cte0GroupRef);
                                }

                                Cte0AggregateGroup cte0Group = cte0GroupRef;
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
                        int groupKey = q.ProcessId;
                        ref var cte0GroupRef = ref System.Runtime.InteropServices.CollectionsMarshal.GetValueRefOrAddDefault(cte0Groups, groupKey, out var cte0GroupExists);
                        if (!cte0GroupExists)
                        {
                            cte0GroupRef = new Cte0AggregateGroup(groupKey);
                            cte0GroupsToFinalize.Add(cte0GroupRef);
                        }

                        Cte0AggregateGroup cte0Group = cte0GroupRef;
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
                    cte0.Add(new Cte0Row0(cte0FinalGroup.__key0, Musoq.Plugins.IntervalUnionKernel<int>.Get(in cte0FinalGroup.__agg0)));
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
            public readonly int __key0;
            public Musoq.Plugins.IntervalUnionKernel<int>.State __agg0;
            public Cte0AggregateGroup(int __key0)
            {
                this.__key0 = __key0;
                Musoq.Plugins.IntervalUnionKernel<int>.Reset(ref this.__agg0);
            }

            public void MergeFrom(Cte0AggregateGroup source)
            {
                Musoq.Plugins.IntervalUnionKernel<int>.Merge(ref this.__agg0, in source.__agg0);
            }
        }

        private sealed class Cte0Row0
        {
            public int ProcessId { get; }
            public Musoq.Plugins.IntervalSet<int>? Occupied { get; }

            public Cte0Row0(int __value0, Musoq.Plugins.IntervalSet<int>? __value1)
            {
                ProcessId = __value0;
                Occupied = __value1;
            }
        }

        private sealed class ResultAggregateGroup
        {
            public Musoq.Plugins.PeakConcurrencySetKernel<int>.State __agg0;
            public Musoq.Plugins.CoveredDurationSetKernel<int, long, Musoq.Plugins.IntIntervalMeasure>.State __agg1;
            public ResultAggregateGroup()
            {
                Musoq.Plugins.PeakConcurrencySetKernel<int>.Reset(ref this.__agg0);
                Musoq.Plugins.CoveredDurationSetKernel<int, long, Musoq.Plugins.IntIntervalMeasure>.Reset(ref this.__agg1);
            }

            public void MergeFrom(ResultAggregateGroup source)
            {
                Musoq.Plugins.PeakConcurrencySetKernel<int>.Merge(ref this.__agg0, in source.__agg0);
                Musoq.Plugins.CoveredDurationSetKernel<int, long, Musoq.Plugins.IntIntervalMeasure>.Merge(ref this.__agg1, in source.__agg1);
            }
        }

        private sealed class ResultRow0 : Row
        {
            public long? Busy { get; private set; }
            public long? ActiveProcesses { get; private set; }

            public ResultRow0(long? __value0, long? __value1)
            {
                Busy = __value0;
                ActiveProcesses = __value1;
            }

            public override int Count => 2;

            public override void VisitColumns<TVisitor>(ref TVisitor visitor)
            {
                global::Musoq.Evaluator.Tables.TypedColumnVisit.Apply(0, this.Busy, ref visitor);
                global::Musoq.Evaluator.Tables.TypedColumnVisit.Apply(1, this.ActiveProcesses, ref visitor);
            }

            public override T GetValue<T>(int columnIndex) => columnIndex switch
            {
                0 => global::Musoq.Evaluator.Tables.TypedColumnRead.Read<T, long?>(this.Busy),
                1 => global::Musoq.Evaluator.Tables.TypedColumnRead.Read<T, long?>(this.ActiveProcesses),
                _ => throw new ArgumentOutOfRangeException(nameof(columnIndex))};
            public override bool HasColumn(string name) => name switch
            {
                "Busy" => true,
                "ActiveProcesses" => true,
                _ => false
            };
            public override void AssignValue<T>(int columnNumber, T value)
            {
                global::Musoq.Evaluator.Tables.TypedColumnRead.Discard<T>(columnNumber switch
                {
                    0 => global::Musoq.Evaluator.Tables.TypedColumnRead.Read<T, long?>(this.Busy = global::Musoq.Evaluator.Tables.TypedColumnRead.Read<long?, T>(value)),
                    1 => global::Musoq.Evaluator.Tables.TypedColumnRead.Read<T, long?>(this.ActiveProcesses = global::Musoq.Evaluator.Tables.TypedColumnRead.Read<long?, T>(value)),
                    _ => throw new ArgumentOutOfRangeException(nameof(columnNumber))});
            }
        }

        private sealed class CteRowResults
        {
            public List<Cte0Row0> Slot0;
        }
    }
}
