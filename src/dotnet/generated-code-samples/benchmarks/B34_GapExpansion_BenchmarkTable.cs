// === Parsed Query ===
/*
with Gaps as (
    select Difference(Interval(Min(p.StartTime),Max(p.EndTime)),
        IntervalUnion(Interval(p.StartTime,p.EndTime))) as Missing
    from bench.pauses() p
)
select s.Start as GapStart,s.End as GapEnd,s.End-s.Start as GapLength
from Gaps g cross apply g.Missing s
*/

// === Logical Plan ===
/*
Cte
  Definition [Gaps]
    MultiStatement
      Project [1 as 1, AggRef(p.Min(p.StartTime)) as p.Min(p.StartTime), AggRef(p.Max(p.EndTime)) as p.Max(p.EndTime), AggRef(p.IntervalUnion(Interval(p.StartTime, p.EndTime))) as p.IntervalUnion(Interval(p.StartTime, p.EndTime))]
        Aggregate [keys: 1] [aggs: Min(StartTime), Max(EndTime), IntervalUnion(Interval(StartTime, EndTime))]
          SchemaScan [#bench.pauses() as p]
      Project [SetDifference(ToSet(Create(p.Min(p.StartTime), p.Max(p.EndTime))), p.IntervalUnion(Interval(p.StartTime, p.EndTime))) as Missing]
        CteRef [pScore as pScore]
  Query
    MultiStatement
      Project [g.Missing as g.Missing, s.Start as s.Start, s.End as s.End]
        Apply [Cross]
          CteRef [Gaps as g]
          PropertySource [g.Missing as s] [apply: Cross] [type: Nullable`1]
      Project [s.Start as GapStart, s.End as GapEnd, (s.End - s.Start) as GapLength]
        CteRef [gs as gs]
*/

// === Physical Plan ===
/*
PhysicalCte
  Definition [Gaps]
    PhysicalMultiStatement
      PhysicalProject [AggRef(p.Min(p.StartTime)) as p.Min(p.StartTime), AggRef(p.Max(p.EndTime)) as p.Max(p.EndTime), AggRef(p.IntervalUnion(Interval(p.StartTime, p.EndTime))) as p.IntervalUnion(Interval(p.StartTime, p.EndTime))]
        PhysicalSingleKeyAggregate [key: 1 (Int16)] [aggs: Min(StartTime), Max(EndTime), IntervalUnion(Interval(StartTime, EndTime))]
          PhysicalSchemaScan [#bench.pauses() as p]
      PhysicalProject [SetDifference(ToSet(Create(p.Min(p.StartTime), p.Max(p.EndTime))), p.IntervalUnion(Interval(p.StartTime, p.EndTime))) as Missing]
        PhysicalCteRef [pScore as pScore]
  Query
    PhysicalMultiStatement
      PhysicalProject [s.Start as s.Start, s.End as s.End]
        PhysicalNestedLoopApply [Cross]
          PhysicalCteRef [Gaps as g]
          PhysicalPropertySource [g.Missing as s] [apply: Cross] [type: Nullable`1]
      PhysicalProject [s.Start as GapStart, s.End as GapEnd, (s.End - s.Start) as GapLength]
        PhysicalCteRef [gs as gs]
*/

// === Execution Plan ===
/*
ExecutionPlan [compiled]
  Shapes
    SourceEntity [p: IntervalObservation]
      StartTime: int <- property StartTime
      EndTime: int <- property EndTime
    AggregateGroup [Cte0Statement0AggregateGroup; keys: 0; typed aggs: 3]
    Generated [Cte0Statement0Row0]
      p.Min(p.StartTime): int? <- field p_Min_p_StartTime_
      p.Max(p.EndTime): int? <- field p_Max_p_EndTime_
      p.IntervalUnion(Interval(p.StartTime, p.EndTime)): IntervalSet<int>? <- field p_IntervalUnion_Interval_p_StartTime__p_EndTime__
    TableRow [pScore]
      p.Min(p.StartTime): int? <- field p_Min_p_StartTime_
      p.Max(p.EndTime): int? <- field p_Max_p_EndTime_
      p.IntervalUnion(Interval(p.StartTime, p.EndTime)): IntervalSet<int>? <- field p_IntervalUnion_Interval_p_StartTime__p_EndTime__
    Generated [Cte0Row0]
      Missing: IntervalSet<int>? <- field Missing
    TableRow [g]
      Missing: IntervalSet<int>? <- field Missing
    SourceEntity [s: Interval<int>]
      Start: int <- property Start
      End: int <- property End
      IsEmpty: bool <- property IsEmpty
    Generated [ResultRow0]
      GapStart: int <- field GapStart
      GapEnd: int <- field GapEnd
      GapLength: int <- field GapLength

  Body
    PhaseBoundary [Begin]
    PhaseBoundary [From]
    PhaseBoundary [Begin:cte1]
    PhaseBoundary [From:cte0]
    SourceScan [p: IntervalObservation] -> cte0_statement0_pRows
    CreateTable [cte0_statement0: Cte0Statement0Row0]
    CreateAggregateContext [cte0_statement0RootGroup, cte0_statement0Group, cte0_statement0GroupsToFinalize; typed: Cte0Statement0AggregateGroup]
    ChunkedForEach [p in cte0_statement0_pRows]
      EnsureAggregateGroup [cte0_statement0Group; typed: Cte0Statement0AggregateGroup]
      Let [startTime: int = p.StartTime]
      TypedAggregateSet [Set(cte0_statement0Group.__agg0, startTime)]
      Let [endTime: int = p.EndTime]
      TypedAggregateSet [Set(cte0_statement0Group.__agg1, endTime)]
      Let [startTime1: int = p.StartTime]
      Let [endTime1: int = p.EndTime]
      Let [create: Interval<int>? = Create(startTime1, endTime1)]
      TypedAggregateSet [Set(cte0_statement0Group.__agg2, create)]
    EnsureCapacity [cte0_statement0 <- cte0_statement0GroupsToFinalize.Count]
    PhaseBoundary [Select:cte0]
    ForEach [cte0_statement0FinalGroup in cte0_statement0GroupsToFinalize]
      AppendRow [cte0_statement0 <- Cte0Statement0Row0(p.Min(p.StartTime): p.Min(p.StartTime), p.Max(p.EndTime): p.Max(p.EndTime), p.IntervalUnion(Interval(p.StartTime, p.EndTime)): p.IntervalUnion(Interval(p.StartTime, p.EndTime)))]
    StoreTable [cte0_statement0 -> _cteRowResults.Slot1: List<Cte0Statement0Row0>]
    PhaseBoundary [End:cte1]
    PhaseBoundary [Begin:cte0]
    CreateTable [cte0: Cte0Row0]
    ForEach [pScore in _cteRowResults.Slot1]
      AppendRow [cte0 <- Cte0Row0(Missing: SetDifference(ToSet(Create(pScore.p.Min(p.StartTime), pScore.p.Max(p.EndTime))), pScore.p.IntervalUnion(Interval(p.StartTime, p.EndTime))))]
    StoreTable [cte0 -> _cteRowResults.Slot0: List<Cte0Row0>]
    PhaseBoundary [End:cte0]
    PhaseBoundary [Select]
    PhaseBoundary [Begin:cte1]
    CreateShapeRows [result: ResultRow0 from ResultRow0]
    ForEach [g in _cteRowResults.Slot0]
      EnumerableSource [g.Missing -> sRows]
      ChunkedForEach [s in sRows]
        Let [start: int = s.Start]
        Let [end: int = s.End]
        AppendShape [result <- ResultRow0(GapStart: start, GapEnd: end, GapLength: (end - start))]
    PhaseBoundary [End:cte1]
    ReturnDeferredTable [result: ResultRow0 <- ResultRow0]
*/

// === Generated C# ===

// === SyntaxTree:  ===
namespace GeneratedSample_B34_GapExpansion_BenchmarkTable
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
        private static readonly IReadOnlyCollection<ISchemaColumn> __schemaColumns_compiled_p_0 = Array.AsReadOnly(new ISchemaColumn[] { new Column("StartTime", typeof(int), 0), new Column("EndTime", typeof(int), 1) });
        private static readonly Column[] __columns_compiled_cte0_statement0_1 = new Column[]
        {
            new Column("p.Min(p.StartTime)", typeof(int?), 0),
            new Column("p.Max(p.EndTime)", typeof(int?), 1),
            new Column("p.IntervalUnion(Interval(p.StartTime, p.EndTime))", typeof(Musoq.Plugins.IntervalSet<int>?), 2)
        };
        private static readonly Column[] __columns_compiled_cte0_2 = new Column[]
        {
            new Column("Missing", typeof(Musoq.Plugins.IntervalSet<int>?), 0)
        };
        private static readonly Column[] __columns_compiled_result_3 = new Column[]
        {
            new Column("GapStart", typeof(int), 0),
            new Column("GapEnd", typeof(int), 1),
            new Column("GapLength", typeof(int), 2)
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
            return QueryRows.DeferredTable<ResultRow0>("result", __columns_compiled_result_3, (queryToken) => ComputeRows_compiled_0(queryContext.Provider!, queryContext.SourceRuntimeSettingsBySourceContextId, queryContext.SourceExecutionPlans, queryContext.Logger!, queryContext), queryContext.CancellationToken);
        }

        public Table Run(QueryRunContext queryContext)
        {
            return QueryRows.DeferredTable<ResultRow0>("result", __columns_compiled_result_3, (queryToken) => ComputeRows_compiled_0(queryContext.Provider!, queryContext.SourceRuntimeSettingsBySourceContextId, queryContext.SourceExecutionPlans, queryContext.Logger!, queryContext), queryContext.CancellationToken);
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
                OnPhaseChanged("compiled", QueryPhase.From);
                _cteRowResults.Slot1 = BuildCte1(provider, sourceRuntimeSettingsBySourceContextId, sourceExecutionPlans, logger, token, __musoqProgressContext, OnDataSourceProgress, OnQueryProgress, OnPhaseChanged, _cteRowResults);
                _cteRowResults.Slot0 = BuildCte0(provider, sourceRuntimeSettingsBySourceContextId, sourceExecutionPlans, logger, token, __musoqProgressContext, OnDataSourceProgress, OnQueryProgress, OnPhaseChanged, _cteRowResults);
                OnPhaseChanged("compiled", QueryPhase.Select);
                OnPhaseChanged("compiled:cte1", QueryPhase.Begin);
                try
                {
                    var __storedTable0Rows = _cteRowResults.Slot0;
                    for (int __storedTable0Index = 0; __storedTable0Index < __storedTable0Rows.Count; ++__storedTable0Index)
                    {
                        if ((__storedTable0Index & 1023) == 0)
                        {
                            token.ThrowIfCancellationRequested();
                        }

                        Cte0Row0 g = __storedTable0Rows[__storedTable0Index];
                        var sRows = new global::Musoq.Evaluator.Helpers.RecordApplyRows<Musoq.Plugins.Interval<int>>(g.Missing);
                        foreach (var sChunk in sRows)
                        {
                            for (int sIndex = 0, sIndexCount = sChunk.Count; sIndex < sIndexCount; ++sIndex)
                            {
                                if ((sIndex & 1023) == 0)
                                {
                                    token.ThrowIfCancellationRequested();
                                }

                                var s = sChunk[sIndex];
                                int start = s.Start;
                                int end = s.End;
                                __musoqFinalShapeRows.Add(new ResultRow0(start, end, (end - start)));
                            }
                        }
                    }
                }
                finally
                {
                    OnPhaseChanged("compiled:cte1", QueryPhase.End);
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
        private static List<Cte0Statement0Row0> BuildCte1(Musoq.Schema.ISchemaProvider provider, IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> sourceRuntimeSettingsBySourceContextId, IReadOnlyDictionary<string, SourceExecutionPlan> sourceExecutionPlans, Microsoft.Extensions.Logging.ILogger logger, CancellationToken token, QueryRunContext? __musoqProgressContext, Musoq.Schema.DataSourceEventHandler OnDataSourceProgress, Musoq.Evaluator.QueryProgressEventHandler OnQueryProgress, Action<string, QueryPhase> OnPhaseChanged, CteRowResults _cteRowResults)
        {
            OnPhaseChanged("compiled:cte1", QueryPhase.Begin);
            try
            {
                var __cte0_statement0_pSchema = provider.GetSchema("#bench");
                var cte0_statement0_pRowsSource = SourceInvocation<Musoq.Benchmarks.Scenarios.IntervalObservation>.Open(__cte0_statement0_pSchema, "pauses", new SourceExecutionContext("p:1", sourceExecutionPlans["p:1"], token, __schemaColumns_compiled_p_0, sourceRuntimeSettingsBySourceContextId["p:1"], logger, OnDataSourceProgress) { WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["p:1"].Identity) }, global::Musoq.Schema.SourceArguments.Empty);
                var cte0_statement0_pRows = __musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Benchmarks.Scenarios.IntervalObservation>(cte0_statement0_pRowsSource.Chunks, __musoqProgressContext, "p:1") : cte0_statement0_pRowsSource.Chunks;
                var cte0_statement0 = new List<Cte0Statement0Row0>();
                var cte0_statement0GroupsToFinalize = new List<Cte0Statement0AggregateGroup>();
                Cte0Statement0AggregateGroup cte0_statement0Group = new Cte0Statement0AggregateGroup();
                cte0_statement0GroupsToFinalize.Add(cte0_statement0Group);
                foreach (var pChunk in cte0_statement0_pRows)
                {
                    if (pChunk is global::Musoq.Schema.DataSources.RowChunk<Musoq.Benchmarks.Scenarios.IntervalObservation> pChunkView)
                    {
                        if (pChunkView.Source is Musoq.Benchmarks.Scenarios.IntervalObservation[] pChunkViewArray)
                        {
                            int pChunkViewOffset = pChunkView.Offset;
                            for (int pIndex = 0, pIndexCount = pChunkView.Count; pIndex < pIndexCount; ++pIndex)
                            {
                                if ((pIndex & 1023) == 0)
                                {
                                    token.ThrowIfCancellationRequested();
                                }

                                var p = pChunkViewArray[pChunkViewOffset + pIndex];
                                if (cte0_statement0Group == null)
                                {
                                    cte0_statement0Group = new Cte0Statement0AggregateGroup();
                                    cte0_statement0GroupsToFinalize.Add(cte0_statement0Group);
                                }

                                int startTime = p.StartTime;
                                {
                                    var __agg0Input = (int?)startTime;
                                    if (__agg0Input.HasValue)
                                    {
                                        var __agg0Current = __agg0Input.GetValueOrDefault();
                                        if (!cte0_statement0Group.__agg0.HasValue || __agg0Current < cte0_statement0Group.__agg0.Value)
                                        {
                                            cte0_statement0Group.__agg0.Value = __agg0Current;
                                        }

                                        cte0_statement0Group.__agg0.HasValue = true;
                                    }
                                }

                                int endTime = p.EndTime;
                                {
                                    var __agg1Input = (int?)endTime;
                                    if (__agg1Input.HasValue)
                                    {
                                        var __agg1Current = __agg1Input.GetValueOrDefault();
                                        if (!cte0_statement0Group.__agg1.HasValue || __agg1Current > cte0_statement0Group.__agg1.Value)
                                        {
                                            cte0_statement0Group.__agg1.Value = __agg1Current;
                                        }

                                        cte0_statement0Group.__agg1.HasValue = true;
                                    }
                                }

                                int startTime1 = p.StartTime;
                                int endTime1 = p.EndTime;
                                Musoq.Plugins.Interval<int>? create = (Musoq.Plugins.Interval<int>?)Musoq.Evaluator.Helpers.IntervalOperations.Create<int>(startTime1, endTime1);
                                Musoq.Plugins.IntervalUnionKernel<int>.Set(ref cte0_statement0Group.__agg2, (Musoq.Plugins.Interval<int>?)create);
                            }

                            continue;
                        }

                        if (pChunkView.Source is List<Musoq.Benchmarks.Scenarios.IntervalObservation> pChunkViewList)
                        {
                            int pChunkViewOffset = pChunkView.Offset;
                            for (int pIndex = 0, pIndexCount = pChunkView.Count; pIndex < pIndexCount; ++pIndex)
                            {
                                if ((pIndex & 1023) == 0)
                                {
                                    token.ThrowIfCancellationRequested();
                                }

                                var p = pChunkViewList[pChunkViewOffset + pIndex];
                                if (cte0_statement0Group == null)
                                {
                                    cte0_statement0Group = new Cte0Statement0AggregateGroup();
                                    cte0_statement0GroupsToFinalize.Add(cte0_statement0Group);
                                }

                                int startTime = p.StartTime;
                                {
                                    var __agg0Input = (int?)startTime;
                                    if (__agg0Input.HasValue)
                                    {
                                        var __agg0Current = __agg0Input.GetValueOrDefault();
                                        if (!cte0_statement0Group.__agg0.HasValue || __agg0Current < cte0_statement0Group.__agg0.Value)
                                        {
                                            cte0_statement0Group.__agg0.Value = __agg0Current;
                                        }

                                        cte0_statement0Group.__agg0.HasValue = true;
                                    }
                                }

                                int endTime = p.EndTime;
                                {
                                    var __agg1Input = (int?)endTime;
                                    if (__agg1Input.HasValue)
                                    {
                                        var __agg1Current = __agg1Input.GetValueOrDefault();
                                        if (!cte0_statement0Group.__agg1.HasValue || __agg1Current > cte0_statement0Group.__agg1.Value)
                                        {
                                            cte0_statement0Group.__agg1.Value = __agg1Current;
                                        }

                                        cte0_statement0Group.__agg1.HasValue = true;
                                    }
                                }

                                int startTime1 = p.StartTime;
                                int endTime1 = p.EndTime;
                                Musoq.Plugins.Interval<int>? create = (Musoq.Plugins.Interval<int>?)Musoq.Evaluator.Helpers.IntervalOperations.Create<int>(startTime1, endTime1);
                                Musoq.Plugins.IntervalUnionKernel<int>.Set(ref cte0_statement0Group.__agg2, (Musoq.Plugins.Interval<int>?)create);
                            }

                            continue;
                        }
                    }

                    for (int pIndex = 0, pIndexCount = pChunk.Count; pIndex < pIndexCount; ++pIndex)
                    {
                        if ((pIndex & 1023) == 0)
                        {
                            token.ThrowIfCancellationRequested();
                        }

                        var p = pChunk[pIndex];
                        if (cte0_statement0Group == null)
                        {
                            cte0_statement0Group = new Cte0Statement0AggregateGroup();
                            cte0_statement0GroupsToFinalize.Add(cte0_statement0Group);
                        }

                        int startTime = p.StartTime;
                        {
                            var __agg0Input = (int?)startTime;
                            if (__agg0Input.HasValue)
                            {
                                var __agg0Current = __agg0Input.GetValueOrDefault();
                                if (!cte0_statement0Group.__agg0.HasValue || __agg0Current < cte0_statement0Group.__agg0.Value)
                                {
                                    cte0_statement0Group.__agg0.Value = __agg0Current;
                                }

                                cte0_statement0Group.__agg0.HasValue = true;
                            }
                        }

                        int endTime = p.EndTime;
                        {
                            var __agg1Input = (int?)endTime;
                            if (__agg1Input.HasValue)
                            {
                                var __agg1Current = __agg1Input.GetValueOrDefault();
                                if (!cte0_statement0Group.__agg1.HasValue || __agg1Current > cte0_statement0Group.__agg1.Value)
                                {
                                    cte0_statement0Group.__agg1.Value = __agg1Current;
                                }

                                cte0_statement0Group.__agg1.HasValue = true;
                            }
                        }

                        int startTime1 = p.StartTime;
                        int endTime1 = p.EndTime;
                        Musoq.Plugins.Interval<int>? create = (Musoq.Plugins.Interval<int>?)Musoq.Evaluator.Helpers.IntervalOperations.Create<int>(startTime1, endTime1);
                        Musoq.Plugins.IntervalUnionKernel<int>.Set(ref cte0_statement0Group.__agg2, (Musoq.Plugins.Interval<int>?)create);
                    }
                }

                cte0_statement0.EnsureCapacity(cte0_statement0GroupsToFinalize.Count);
                foreach (var cte0_statement0FinalGroup in cte0_statement0GroupsToFinalize)
                {
                    token.ThrowIfCancellationRequested();
                    cte0_statement0.Add(new Cte0Statement0Row0((cte0_statement0FinalGroup.__agg0.HasValue ? (int?)cte0_statement0FinalGroup.__agg0.Value : null), (cte0_statement0FinalGroup.__agg1.HasValue ? (int?)cte0_statement0FinalGroup.__agg1.Value : null), Musoq.Plugins.IntervalUnionKernel<int>.Get(in cte0_statement0FinalGroup.__agg2)));
                }

                return cte0_statement0;
            }
            finally
            {
                OnPhaseChanged("compiled:cte1", QueryPhase.End);
            }
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        private static List<Cte0Row0> BuildCte0(Musoq.Schema.ISchemaProvider provider, IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> sourceRuntimeSettingsBySourceContextId, IReadOnlyDictionary<string, SourceExecutionPlan> sourceExecutionPlans, Microsoft.Extensions.Logging.ILogger logger, CancellationToken token, QueryRunContext? __musoqProgressContext, Musoq.Schema.DataSourceEventHandler OnDataSourceProgress, Musoq.Evaluator.QueryProgressEventHandler OnQueryProgress, Action<string, QueryPhase> OnPhaseChanged, CteRowResults _cteRowResults)
        {
            OnPhaseChanged("compiled:cte0", QueryPhase.Begin);
            try
            {
                var cte0 = new List<Cte0Row0>(_cteRowResults.Slot1.Count);
                var __storedTable1Rows = _cteRowResults.Slot1;
                for (int __storedTable1Index = 0; __storedTable1Index < __storedTable1Rows.Count; ++__storedTable1Index)
                {
                    if ((__storedTable1Index & 1023) == 0)
                    {
                        token.ThrowIfCancellationRequested();
                    }

                    Cte0Statement0Row0 pScore = __storedTable1Rows[__storedTable1Index];
                    cte0.Add(new Cte0Row0((Musoq.Plugins.IntervalSet<int>?)Musoq.Evaluator.Helpers.IntervalOperations.SetDifference<int>((Musoq.Plugins.IntervalSet<int>?)Musoq.Evaluator.Helpers.IntervalOperations.ToSet<int>((Musoq.Plugins.Interval<int>?)Musoq.Evaluator.Helpers.IntervalOperations.Create<int>(pScore.p_Min_p_StartTime_, pScore.p_Max_p_EndTime_)), pScore.p_IntervalUnion_Interval_p_StartTime__p_EndTime__)));
                }

                return cte0;
            }
            finally
            {
                OnPhaseChanged("compiled:cte0", QueryPhase.End);
            }
        }

        private sealed class Cte0Statement0AggregateGroup
        {
            public Musoq.Plugins.MinAggregateKernel<int>.State __agg0;
            public Musoq.Plugins.MaxAggregateKernel<int>.State __agg1;
            public Musoq.Plugins.IntervalUnionKernel<int>.State __agg2;
            public Cte0Statement0AggregateGroup()
            {
                Musoq.Plugins.MinAggregateKernel<int>.Reset(ref this.__agg0);
                Musoq.Plugins.MaxAggregateKernel<int>.Reset(ref this.__agg1);
                Musoq.Plugins.IntervalUnionKernel<int>.Reset(ref this.__agg2);
            }

            public void MergeFrom(Cte0Statement0AggregateGroup source)
            {
                Musoq.Plugins.MinAggregateKernel<int>.Merge(ref this.__agg0, in source.__agg0);
                Musoq.Plugins.MaxAggregateKernel<int>.Merge(ref this.__agg1, in source.__agg1);
                Musoq.Plugins.IntervalUnionKernel<int>.Merge(ref this.__agg2, in source.__agg2);
            }
        }

        private sealed class Cte0Statement0Row0
        {
            public int? p_Min_p_StartTime_ { get; }
            public int? p_Max_p_EndTime_ { get; }
            public Musoq.Plugins.IntervalSet<int>? p_IntervalUnion_Interval_p_StartTime__p_EndTime__ { get; }

            public Cte0Statement0Row0(int? __value0, int? __value1, Musoq.Plugins.IntervalSet<int>? __value2)
            {
                p_Min_p_StartTime_ = __value0;
                p_Max_p_EndTime_ = __value1;
                p_IntervalUnion_Interval_p_StartTime__p_EndTime__ = __value2;
            }
        }

        private sealed class Cte0Row0
        {
            public Musoq.Plugins.IntervalSet<int>? Missing { get; }

            public Cte0Row0(Musoq.Plugins.IntervalSet<int>? __value0)
            {
                Missing = __value0;
            }
        }

        private sealed class ResultRow0 : Row
        {
            public int GapStart { get; private set; }
            public int GapEnd { get; private set; }
            public int GapLength { get; private set; }

            public ResultRow0(int __value0, int __value1, int __value2)
            {
                GapStart = __value0;
                GapEnd = __value1;
                GapLength = __value2;
            }

            public override int Count => 3;

            public override void VisitColumns<TVisitor>(ref TVisitor visitor)
            {
                global::Musoq.Evaluator.Tables.TypedColumnVisit.Apply(0, this.GapStart, ref visitor);
                global::Musoq.Evaluator.Tables.TypedColumnVisit.Apply(1, this.GapEnd, ref visitor);
                global::Musoq.Evaluator.Tables.TypedColumnVisit.Apply(2, this.GapLength, ref visitor);
            }

            public override T GetValue<T>(int columnIndex) => columnIndex switch
            {
                0 => global::Musoq.Evaluator.Tables.TypedColumnRead.Read<T, int>(this.GapStart),
                1 => global::Musoq.Evaluator.Tables.TypedColumnRead.Read<T, int>(this.GapEnd),
                2 => global::Musoq.Evaluator.Tables.TypedColumnRead.Read<T, int>(this.GapLength),
                _ => throw new ArgumentOutOfRangeException(nameof(columnIndex))};
            public override bool HasColumn(string name) => name switch
            {
                "GapStart" => true,
                "GapEnd" => true,
                "GapLength" => true,
                _ => false
            };
            public override void AssignValue<T>(int columnNumber, T value)
            {
                global::Musoq.Evaluator.Tables.TypedColumnRead.Discard<T>(columnNumber switch
                {
                    0 => global::Musoq.Evaluator.Tables.TypedColumnRead.Read<T, int>(this.GapStart = global::Musoq.Evaluator.Tables.TypedColumnRead.Read<int, T>(value)),
                    1 => global::Musoq.Evaluator.Tables.TypedColumnRead.Read<T, int>(this.GapEnd = global::Musoq.Evaluator.Tables.TypedColumnRead.Read<int, T>(value)),
                    2 => global::Musoq.Evaluator.Tables.TypedColumnRead.Read<T, int>(this.GapLength = global::Musoq.Evaluator.Tables.TypedColumnRead.Read<int, T>(value)),
                    _ => throw new ArgumentOutOfRangeException(nameof(columnNumber))});
            }
        }

        private sealed class CteRowResults
        {
            public List<Cte0Row0> Slot0;
            public List<Cte0Statement0Row0> Slot1;
        }
    }
}
