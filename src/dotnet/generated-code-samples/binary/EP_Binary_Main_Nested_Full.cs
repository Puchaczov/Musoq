// === Parsed Query ===
/*
binary Reading { Delta: int le }; binary Sensor { Flags: byte, Channel: short be, Magnitude: substream[4] as Reading exact, Size: byte, Info: byte[Size] }; binary Frame { Samples: Sensor repeat until eof }; select Count(*) as SamplesRead, Sum(ToInt64(x.Magnitude.Delta)) as Total from perf.rows() r cross apply Interpret<Frame>(r.Payload) f cross apply f.Samples x
*/

// === Logical Plan ===
/*
MultiStatement
  Project [r.Payload as r.Payload, f.Samples as f.Samples]
    Apply [Cross]
      SchemaScan [#perf.rows() as r]
      InterpretSource [#Frame(r.Payload) as f]
  Project [rf.r.Payload as r.Payload, rf.f.Samples as f.Samples, x.Magnitude as x.Magnitude]
    Apply [Cross]
      CteRef [rf as rf]
      PropertySource [rf.f.Samples as x] [apply: Cross] [type: Object[]]
  Project [1 as 1, AggRef(rfx.Sum(rfx.ToInt64(x.Magnitude.Delta))) as rfx.Sum(rfx.ToInt64(x.Magnitude.Delta)), AggRef(rfx.Count(*)) as rfx.Count(*)]
    Aggregate [keys: 1] [aggs: Sum(ToInt64(Delta)), Count(*)]
      CteRef [rfx as rfx]
  Project [rfx.Count(*) as SamplesRead, rfx.Sum(rfx.ToInt64(x.Magnitude.Delta)) as Total]
    CteRef [rfxScore as rfxScore]
*/

// === Physical Plan ===
/*
PhysicalMultiStatement
  PhysicalProject [f.Samples as f.Samples]
    PhysicalNestedLoopApply [Cross]
      PhysicalSchemaScan [#perf.rows() as r]
      PhysicalInterpretSource [#Frame(r.Payload) as f] [reusable scalar reader] [owned binary batch] [byte fields: Samples=Value]
  PhysicalProject [x.Magnitude as x.Magnitude]
    PhysicalNestedLoopApply [Cross]
      PhysicalCteRef [rf as rf]
      PhysicalPropertySource [rf.f.Samples as x] [apply: Cross] [type: Object[]]
  PhysicalProject [AggRef(rfx.Sum(rfx.ToInt64(x.Magnitude.Delta))) as rfx.Sum(rfx.ToInt64(x.Magnitude.Delta)), AggRef(rfx.Count(*)) as rfx.Count(*)]
    PhysicalSingleKeyAggregate [key: 1 (Int16)] [aggs: Sum(ToInt64(Delta)), Count(*)]
      PhysicalCteRef [rfx as rfx]
  PhysicalProject [rfx.Count(*) as SamplesRead, rfx.Sum(rfx.ToInt64(x.Magnitude.Delta)) as Total]
    PhysicalCteRef [rfxScore as rfxScore]
*/

// === Execution Plan ===
/*
ExecutionPlan [compiled]
  Shapes
    SourceEntity [r: PerformanceRow]
      Payload: byte[] <- property Payload
    SourceEntity [f: object]
      Samples: object[] <- property Samples
    Generated [Statement0Row0]
      f.Samples: object[] <- field f_Samples
    TableRow [rf]
      f.Samples: object[] <- field f_Samples
    SourceEntity [x: object]
      Flags: byte <- property Flags
      Channel: short <- property Channel
      Magnitude: object <- property Magnitude
      Size: byte <- property Size
      Info: byte[] <- property Info
    Generated [Statement1Row0]
      x.Magnitude: object <- field x_Magnitude
    TableRow [rfx]
      x.Magnitude: object <- field x_Magnitude
    AggregateGroup [Statement2AggregateGroup; keys: 0; typed aggs: 2]
    Generated [Statement2Row0]
      rfx.Sum(rfx.ToInt64(x.Magnitude.Delta)): long? <- field rfx_Sum_rfx_ToInt64_x_Magnitude_Delta__
      rfx.Count(*): long <- field rfx_Count___
    TableRow [rfxScore]
      rfx.Sum(rfx.ToInt64(x.Magnitude.Delta)): long? <- field rfx_Sum_rfx_ToInt64_x_Magnitude_Delta__
      rfx.Count(*): long <- field rfx_Count___
    Generated [ResultRow0]
      SamplesRead: long <- field SamplesRead
      Total: long? <- field Total

  Body
    PhaseBoundary [Begin]
    PhaseBoundary [From]
    SourceScan [r: PerformanceRow] -> statement0_rRows
    Let [statement0_fRowsReaderBuffer: object = NULL]
    CreateTable [statement0: Statement0Row0]
    ChunkedForEach [r in statement0_rRows]
      InterpretSource [Frame.Interpret(r.Payload) -> statement0_fRows]
      Assign [statement0_fRowsReaderBuffer = statement0_fRows]
      ScalarForEach [f in statement0_fRows]
        AppendRow [statement0 <- Statement0Row0(f.Samples: f.Samples)]
    StoreTable [statement0 -> _cteRowResults.Slot0: List<Statement0Row0>]
    CreateTable [statement1: Statement1Row0]
    ForEach [rf in _cteRowResults.Slot0]
      EnumerableSource [rf.f.Samples -> statement1_xRows]
      ChunkedForEach [x in statement1_xRows]
        AppendRow [statement1 <- Statement1Row0(x.Magnitude: x.Magnitude)]
    StoreTable [statement1 -> _cteRowResults.Slot1: List<Statement1Row0>]
    CreateAggregateLibrary [statement2LibraryBase0: LibraryBase]
    CreateTable [statement2: Statement2Row0]
    CreateAggregateContext [statement2RootGroup, statement2Group, statement2GroupsToFinalize; typed: Statement2AggregateGroup]
    ForEach [rfx in _cteRowResults.Slot1]
      EnsureAggregateGroup [statement2Group; typed: Statement2AggregateGroup]
      Let [x_Magnitude_Delta: int = rfx.x.Magnitude.Delta]
      Let [toInt64: long? = ToInt64(x_Magnitude_Delta)]
      TypedAggregateSet [Set(statement2Group.__agg0, toInt64)]
      TypedAggregateSet [Set(statement2Group.__agg1)]
    EnsureCapacity [statement2 <- statement2GroupsToFinalize.Count]
    ForEach [statement2FinalGroup in statement2GroupsToFinalize]
      AppendRow [statement2 <- Statement2Row0(rfx.Sum(rfx.ToInt64(x.Magnitude.Delta)): rfx.Sum(rfx.ToInt64(x.Magnitude.Delta)), rfx.Count(*): rfx.Count(*))]
    StoreTable [statement2 -> _cteRowResults.Slot2: List<Statement2Row0>]
    BeginResult [result: ResultRow0 from ResultRow0]
    PhaseBoundary [Select]
    ForEach [rfxScore in _cteRowResults.Slot2]
      EmitRow [result <- ResultRow0(SamplesRead: rfxScore.rfx.Count(*), Total: rfxScore.rfx.Sum(rfx.ToInt64(x.Magnitude.Delta)))]
    CompleteResult [result: ResultRow0 <- ResultRow0]
*/

// === Generated C# ===

// === SyntaxTree:  ===
namespace Sample_EP_Binary_Main_Nested
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Microsoft.Extensions.Logging;
    using Musoq.Schema;
    using Musoq.Schema.Diagnostics;
    using Musoq.Schema.Optimization;
    using Musoq.Runtime;
    using Musoq.Runtime.Diagnostics;
    using Musoq.Runtime.Tables;
    using Musoq.Runtime.Helpers;
    using Musoq.Schema.DataSources;
    using System.Linq;

    public sealed class CompiledQuery : BaseOperations, IRowRunnable, IQueryProgressSource, IParameterizedRunnable, ITypedParameterizedRunnable, IProfiledRunnable
    {
        private static readonly IReadOnlyCollection<ISchemaColumn> __schemaColumns_compiled_r_0 = Array.AsReadOnly(new ISchemaColumn[] { new Column("Payload", typeof(byte[]), 0) });
        private static readonly Column[] __columns_compiled_statement0_1 = new Column[]
        {
            new Column("f.Samples", typeof(Musoq.Generated.Interpreters.Sensor[]), 0)
        };
        private static readonly Column[] __columns_compiled_statement1_2 = new Column[]
        {
            new Column("x.Magnitude", typeof(Musoq.Generated.Interpreters.Reading), 0)
        };
        private static readonly Column[] __columns_compiled_statement2_3 = new Column[]
        {
            new Column("rfx.Sum(rfx.ToInt64(x.Magnitude.Delta))", typeof(long?), 0),
            new Column("rfx.Count(*)", typeof(long), 1)
        };
        private static readonly Column[] __columns_compiled_result_4 = new Column[]
        {
            new Column("SamplesRead", typeof(long), 0),
            new Column("Total", typeof(long?), 1)
        };
        public ISchemaProvider Provider { get; set; }
        public IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> SourceRuntimeSettingsBySourceContextId { get; set; }
        public IReadOnlyDictionary<string, IReadOnlyList<SourceRuntimeSettingDescription>> SourceRuntimeSettingDescriptionsBySourceContextId { get; set; }
        public IReadOnlyDictionary<string, SourceExecutionPlan> SourceExecutionPlans { get; set; }
        public ILogger Logger { get; set; }
        public TypedParameterSnapshot TypedParameters { get; set; } = TypedParameterSnapshot.Empty;
        public IReadOnlyList<ScriptParameterDefinition> ParameterDefinitions { get; } = Array.Empty<ScriptParameterDefinition>();
        public IReadOnlyList<ScriptParameterContract> ParameterContracts { get; } = Array.Empty<ScriptParameterContract>();
        public ResultColumns ResultColumns { get; } = new ResultColumns(__columns_compiled_result_4);
        public ResultColumns ProfileColumns => ResultColumns;

        public event QueryPhaseEventHandler PhaseChanged;
        public event DataSourceEventHandler DataSourceProgress;
        public event QueryProgressEventHandler QueryProgress;
        public IEnumerable<IReadOnlyRow> Stream(QueryRunContext queryContext)
        {
            return ComputeRows_compiled_0(queryContext);
        }

        public IEnumerable<Row> RunWithProfile(QueryRunContext queryContext, QueryProfileRecorder profileRecorder)
        {
            ArgumentNullException.ThrowIfNull(profileRecorder);
            return ComputeRows_compiled_0_Profiled(queryContext, profileRecorder);
        }

        private IEnumerable<ResultRow0> ComputeShapeRows_compiled_0(QueryRunContext queryContext)
        {
            var provider = queryContext.Provider!;
            var sourceRuntimeSettingsBySourceContextId = queryContext.SourceRuntimeSettingsBySourceContextId;
            var sourceExecutionPlans = queryContext.SourceExecutionPlans;
            var logger = queryContext.Logger!;
            var token = queryContext.CancellationToken;
            var __musoqProgressContext = queryContext.QueryProgress == null ? null : queryContext;
            Action<string, QueryPhase> OnPhaseChanged = queryContext.NotifyPhaseChanged;
            DataSourceEventHandler OnDataSourceProgress = queryContext.NotifyDataSourceProgress;
            QueryProgressEventHandler OnQueryProgress = queryContext.QueryProgress;
            try
            {
                var _cteRowResults = new CteRowResults();
                ScriptParameterBinder.ValidateNoParameters(queryContext.TypedParameters);
                OnPhaseChanged("compiled", QueryPhase.Begin);
                OnPhaseChanged("compiled", QueryPhase.From);
                _cteRowResults.Slot0 = BuildCte0(provider, sourceRuntimeSettingsBySourceContextId, sourceExecutionPlans, logger, token, __musoqProgressContext, OnDataSourceProgress, OnQueryProgress, OnPhaseChanged, _cteRowResults);
                _cteRowResults.Slot1 = BuildCte1(provider, sourceRuntimeSettingsBySourceContextId, sourceExecutionPlans, logger, token, __musoqProgressContext, OnDataSourceProgress, OnQueryProgress, OnPhaseChanged, _cteRowResults);
                _cteRowResults.Slot2 = BuildCte2(provider, sourceRuntimeSettingsBySourceContextId, sourceExecutionPlans, logger, token, __musoqProgressContext, OnDataSourceProgress, OnQueryProgress, OnPhaseChanged, _cteRowResults);
                OnPhaseChanged("compiled", QueryPhase.Select);
                var __storedTable2Rows = _cteRowResults.Slot2;
                for (int __storedTable2Index = 0; __storedTable2Index < __storedTable2Rows.Count; ++__storedTable2Index)
                {
                    if ((__storedTable2Index & 1023) == 0)
                    {
                        token.ThrowIfCancellationRequested();
                    }

                    Statement2Row0 rfxScore = __storedTable2Rows[__storedTable2Index];
                    yield return new ResultRow0(rfxScore.rfx_Count___, rfxScore.rfx_Sum_rfx_ToInt64_x_Magnitude_Delta__);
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

        private IEnumerable<ResultRow0> ComputeShapeRows_compiled_0_Profiled(QueryRunContext queryContext, QueryProfileRecorder profileRecorder)
        {
            var provider = queryContext.Provider!;
            var sourceRuntimeSettingsBySourceContextId = queryContext.SourceRuntimeSettingsBySourceContextId;
            var sourceExecutionPlans = queryContext.SourceExecutionPlans;
            var logger = queryContext.Logger!;
            var token = queryContext.CancellationToken;
            var __musoqProgressContext = queryContext.QueryProgress == null ? null : queryContext;
            Action<string, QueryPhase> OnPhaseChanged = queryContext.NotifyPhaseChanged;
            DataSourceEventHandler OnDataSourceProgress = queryContext.NotifyDataSourceProgress;
            QueryProgressEventHandler OnQueryProgress = queryContext.QueryProgress;
            try
            {
                var _cteRowResults = new CteRowResults();
                ScriptParameterBinder.ValidateNoParameters(queryContext.TypedParameters);
                var __op32Handle = profileRecorder?.GetOperatorHandle("op32", "PhaseBoundary") ?? OperatorProfileHandle.None;
                var __op33Handle = profileRecorder?.GetOperatorHandle("op33", "PhaseBoundary") ?? OperatorProfileHandle.None;
                var __op63Handle = profileRecorder?.GetOperatorHandle("op63", "PhaseBoundary") ?? OperatorProfileHandle.None;
                var __op64Handle = profileRecorder?.GetOperatorHandle("op64", "ForEach") ?? OperatorProfileHandle.None;
                var __op65Handle = profileRecorder?.GetOperatorHandle("op65", "EmitRow") ?? OperatorProfileHandle.None;
                long __op65OutputRows = 0L;
                try
                {
                    var __op32Scope = profileRecorder?.BeginOperatorValue(__op32Handle) ?? OperatorProfileValueScope.None;
                    OnPhaseChanged("compiled", QueryPhase.Begin);
                    __op32Scope.Dispose();
                    var __op33Scope = profileRecorder?.BeginOperatorValue(__op33Handle) ?? OperatorProfileValueScope.None;
                    OnPhaseChanged("compiled", QueryPhase.From);
                    __op33Scope.Dispose();
                    _cteRowResults.Slot0 = BuildCte0(provider, sourceRuntimeSettingsBySourceContextId, sourceExecutionPlans, logger, token, __musoqProgressContext, OnDataSourceProgress, OnQueryProgress, OnPhaseChanged, profileRecorder, _cteRowResults);
                    _cteRowResults.Slot1 = BuildCte1(provider, sourceRuntimeSettingsBySourceContextId, sourceExecutionPlans, logger, token, __musoqProgressContext, OnDataSourceProgress, OnQueryProgress, OnPhaseChanged, profileRecorder, _cteRowResults);
                    _cteRowResults.Slot2 = BuildCte2(provider, sourceRuntimeSettingsBySourceContextId, sourceExecutionPlans, logger, token, __musoqProgressContext, OnDataSourceProgress, OnQueryProgress, OnPhaseChanged, profileRecorder, _cteRowResults);
                    var __op63Scope = profileRecorder?.BeginOperatorValue(__op63Handle) ?? OperatorProfileValueScope.None;
                    OnPhaseChanged("compiled", QueryPhase.Select);
                    __op63Scope.Dispose();
                    long __op64InputRows = 0L;
                    long __op64OutputRows = 0L;
                    var __op64Scope = profileRecorder?.BeginOperatorValue(__op64Handle) ?? OperatorProfileValueScope.None;
                    try
                    {
                        var __storedTable2Rows = _cteRowResults.Slot2;
                        for (int __storedTable2Index = 0; __storedTable2Index < __storedTable2Rows.Count; ++__storedTable2Index)
                        {
                            if ((__storedTable2Index & 1023) == 0)
                            {
                                token.ThrowIfCancellationRequested();
                            }

                            Statement2Row0 rfxScore = __storedTable2Rows[__storedTable2Index];
                            __op64InputRows++;
                            __op64OutputRows++;
                            __op65OutputRows += 1;
                            yield return new ResultRow0(rfxScore.rfx_Count___, rfxScore.rfx_Sum_rfx_ToInt64_x_Magnitude_Delta__);
                        }
                    }
                    finally
                    {
                        __op64Scope.AddInputRows(__op64InputRows);
                        __op64Scope.AddOutputRows(__op64OutputRows);
                        __op64Scope.Dispose();
                    }
                }
                finally
                {
                    if (__op65OutputRows > 0L)
                        profileRecorder?.AddOperatorOutputRows(__op65Handle, __op65OutputRows);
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

        private IEnumerable<ResultRow0> ComputeRows_compiled_0_Profiled(QueryRunContext queryContext, QueryProfileRecorder profileRecorder)
        {
            return ProfiledOperatorEnumerable<ResultRow0>.Create(ComputeShapeRows_compiled_0_Profiled(queryContext, profileRecorder), profileRecorder, profileRecorder?.GetCurrentOperatorScopeDepth() ?? 0);
        }

        private IEnumerable<ResultRow0> ComputeRows_compiled_0(QueryRunContext queryContext)
        {
            return ComputeShapeRows_compiled_0(queryContext);
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        private static List<Statement0Row0> BuildCte0(Musoq.Schema.ISchemaProvider provider, IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> sourceRuntimeSettingsBySourceContextId, IReadOnlyDictionary<string, SourceExecutionPlan> sourceExecutionPlans, Microsoft.Extensions.Logging.ILogger logger, CancellationToken token, QueryRunContext? __musoqProgressContext, Musoq.Schema.DataSourceEventHandler OnDataSourceProgress, Musoq.Runtime.QueryProgressEventHandler OnQueryProgress, Action<string, QueryPhase> OnPhaseChanged, CteRowResults _cteRowResults)
        {
            var __statement0_rSchema = provider.GetSchema("#perf");
            var statement0_rRowsSource = SourceInvocation<Musoq.Benchmarks.Scenarios.PerformanceRow>.Open(__statement0_rSchema, "rows", new SourceExecutionContext("r:1", sourceExecutionPlans["r:1"], token, __schemaColumns_compiled_r_0, sourceRuntimeSettingsBySourceContextId["r:1"], logger, OnDataSourceProgress) { WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["r:1"].Identity) }, global::Musoq.Schema.SourceArguments.Empty);
            var statement0_rRows = __musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Benchmarks.Scenarios.PerformanceRow>(statement0_rRowsSource.Chunks, __musoqProgressContext, "r:1") : statement0_rRowsSource.Chunks;
            Musoq.Generated.Interpreters.__MusoqBatchReader0.Frame statement0_fRowsReaderBuffer = null;
            var statement0 = new List<Statement0Row0>();
            foreach (var rChunk in statement0_rRows)
            {
                if (rChunk is global::Musoq.Schema.DataSources.RowChunk<Musoq.Benchmarks.Scenarios.PerformanceRow> rChunkView)
                {
                    if (rChunkView.Source is Musoq.Benchmarks.Scenarios.PerformanceRow[] rChunkViewArray)
                    {
                        int rChunkViewOffset = rChunkView.Offset;
                        for (int rIndex = 0, rIndexCount = rChunkView.Count; rIndex < rIndexCount; ++rIndex)
                        {
                            if ((rIndex & 1023) == 0)
                            {
                                token.ThrowIfCancellationRequested();
                            }

                            var r = rChunkViewArray[rChunkViewOffset + rIndex];
                            var _interpreter_Frame = (statement0_fRowsReaderBuffer ?? new Musoq.Generated.Interpreters.__MusoqBatchReader0.Frame());
                            var statement0_fRows = _interpreter_Frame.Interpret(r.Payload);
                            statement0_fRowsReaderBuffer = statement0_fRows;
                            if (statement0_fRows != null)
                            {
                                token.ThrowIfCancellationRequested();
                                var f = statement0_fRows;
                                statement0.Add(new Statement0Row0(f.Samples));
                            }
                        }

                        continue;
                    }

                    if (rChunkView.Source is List<Musoq.Benchmarks.Scenarios.PerformanceRow> rChunkViewList)
                    {
                        int rChunkViewOffset = rChunkView.Offset;
                        for (int rIndex = 0, rIndexCount = rChunkView.Count; rIndex < rIndexCount; ++rIndex)
                        {
                            if ((rIndex & 1023) == 0)
                            {
                                token.ThrowIfCancellationRequested();
                            }

                            var r = rChunkViewList[rChunkViewOffset + rIndex];
                            var _interpreter_Frame = (statement0_fRowsReaderBuffer ?? new Musoq.Generated.Interpreters.__MusoqBatchReader0.Frame());
                            var statement0_fRows = _interpreter_Frame.Interpret(r.Payload);
                            statement0_fRowsReaderBuffer = statement0_fRows;
                            if (statement0_fRows != null)
                            {
                                token.ThrowIfCancellationRequested();
                                var f = statement0_fRows;
                                statement0.Add(new Statement0Row0(f.Samples));
                            }
                        }

                        continue;
                    }
                }

                for (int rIndex = 0, rIndexCount = rChunk.Count; rIndex < rIndexCount; ++rIndex)
                {
                    if ((rIndex & 1023) == 0)
                    {
                        token.ThrowIfCancellationRequested();
                    }

                    var r = rChunk[rIndex];
                    var _interpreter_Frame = (statement0_fRowsReaderBuffer ?? new Musoq.Generated.Interpreters.__MusoqBatchReader0.Frame());
                    var statement0_fRows = _interpreter_Frame.Interpret(r.Payload);
                    statement0_fRowsReaderBuffer = statement0_fRows;
                    if (statement0_fRows != null)
                    {
                        token.ThrowIfCancellationRequested();
                        var f = statement0_fRows;
                        statement0.Add(new Statement0Row0(f.Samples));
                    }
                }
            }

            return statement0;
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        private static List<Statement1Row0> BuildCte1(Musoq.Schema.ISchemaProvider provider, IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> sourceRuntimeSettingsBySourceContextId, IReadOnlyDictionary<string, SourceExecutionPlan> sourceExecutionPlans, Microsoft.Extensions.Logging.ILogger logger, CancellationToken token, QueryRunContext? __musoqProgressContext, Musoq.Schema.DataSourceEventHandler OnDataSourceProgress, Musoq.Runtime.QueryProgressEventHandler OnQueryProgress, Action<string, QueryPhase> OnPhaseChanged, CteRowResults _cteRowResults)
        {
            var statement1 = new List<Statement1Row0>();
            var __storedTable0Rows = _cteRowResults.Slot0;
            for (int __storedTable0Index = 0; __storedTable0Index < __storedTable0Rows.Count; ++__storedTable0Index)
            {
                if ((__storedTable0Index & 1023) == 0)
                {
                    token.ThrowIfCancellationRequested();
                }

                Statement0Row0 rf = __storedTable0Rows[__storedTable0Index];
                var statement1_xRows = new global::Musoq.Runtime.Helpers.RecordApplyRows<Musoq.Generated.Interpreters.Sensor>(rf.f_Samples);
                foreach (var xChunk in statement1_xRows)
                {
                    for (int xIndex = 0, xIndexCount = xChunk.Count; xIndex < xIndexCount; ++xIndex)
                    {
                        if ((xIndex & 1023) == 0)
                        {
                            token.ThrowIfCancellationRequested();
                        }

                        var x = xChunk[xIndex];
                        statement1.Add(new Statement1Row0(x.Magnitude));
                    }
                }
            }

            return statement1;
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        private static List<Statement2Row0> BuildCte2(Musoq.Schema.ISchemaProvider provider, IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> sourceRuntimeSettingsBySourceContextId, IReadOnlyDictionary<string, SourceExecutionPlan> sourceExecutionPlans, Microsoft.Extensions.Logging.ILogger logger, CancellationToken token, QueryRunContext? __musoqProgressContext, Musoq.Schema.DataSourceEventHandler OnDataSourceProgress, Musoq.Runtime.QueryProgressEventHandler OnQueryProgress, Action<string, QueryPhase> OnPhaseChanged, CteRowResults _cteRowResults)
        {
            var statement2LibraryBase0 = new Musoq.Plugins.LibraryBase();
            var statement2 = new List<Statement2Row0>();
            var statement2GroupsToFinalize = new List<Statement2AggregateGroup>();
            Statement2AggregateGroup statement2Group = new Statement2AggregateGroup();
            statement2GroupsToFinalize.Add(statement2Group);
            var __storedTable1Rows = _cteRowResults.Slot1;
            for (int __storedTable1Index = 0; __storedTable1Index < __storedTable1Rows.Count; ++__storedTable1Index)
            {
                if ((__storedTable1Index & 1023) == 0)
                {
                    token.ThrowIfCancellationRequested();
                }

                Statement1Row0 rfx = __storedTable1Rows[__storedTable1Index];
                if (statement2Group == null)
                {
                    statement2Group = new Statement2AggregateGroup();
                    statement2GroupsToFinalize.Add(statement2Group);
                }

                int x_Magnitude_Delta = rfx.x_Magnitude.Delta;
                long? toInt64 = (long?)statement2LibraryBase0.ToInt64(x_Magnitude_Delta);
                {
                    var __agg0Input = (long?)toInt64;
                    if (__agg0Input.HasValue)
                    {
                        var __agg0Current = __agg0Input.GetValueOrDefault();
                        statement2Group.__agg0.Value = statement2Group.__agg0.HasValue ? checked(statement2Group.__agg0.Value + __agg0Current) : __agg0Current;
                        statement2Group.__agg0.HasValue = true;
                    }
                }

                statement2Group.__agg1.Count = checked(statement2Group.__agg1.Count + 1L);
            }

            statement2.EnsureCapacity(statement2GroupsToFinalize.Count);
            foreach (var statement2FinalGroup in statement2GroupsToFinalize)
            {
                token.ThrowIfCancellationRequested();
                statement2.Add(new Statement2Row0((statement2FinalGroup.__agg0.HasValue ? (long?)statement2FinalGroup.__agg0.Value : null), statement2FinalGroup.__agg1.Count));
            }

            return statement2;
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        private static List<Statement0Row0> BuildCte0(Musoq.Schema.ISchemaProvider provider, IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> sourceRuntimeSettingsBySourceContextId, IReadOnlyDictionary<string, SourceExecutionPlan> sourceExecutionPlans, Microsoft.Extensions.Logging.ILogger logger, CancellationToken token, QueryRunContext? __musoqProgressContext, Musoq.Schema.DataSourceEventHandler OnDataSourceProgress, Musoq.Runtime.QueryProgressEventHandler OnQueryProgress, Action<string, QueryPhase> OnPhaseChanged, Musoq.Runtime.Diagnostics.QueryProfileRecorder profileRecorder, CteRowResults _cteRowResults)
        {
            var __profileScopeDepth = profileRecorder?.GetCurrentOperatorScopeDepth() ?? 0;
            try
            {
                var __op34Handle = profileRecorder?.GetOperatorHandle("op34", "SourceScan") ?? OperatorProfileHandle.None;
                var __op36Handle = profileRecorder?.GetOperatorHandle("op36", "CreateTable") ?? OperatorProfileHandle.None;
                var __op37Handle = profileRecorder?.GetOperatorHandle("op37", "ChunkedForEach") ?? OperatorProfileHandle.None;
                var __op38Handle = profileRecorder?.GetOperatorHandle("op38", "InterpretSource") ?? OperatorProfileHandle.None;
                var __op40Handle = profileRecorder?.GetOperatorHandle("op40", "ScalarForEach") ?? OperatorProfileHandle.None;
                var __op41Handle = profileRecorder?.GetOperatorHandle("op41", "AppendRow") ?? OperatorProfileHandle.None;
                long __op41OutputRows = 0L;
                var __op34Scope = profileRecorder?.BeginOperatorValue(__op34Handle) ?? OperatorProfileValueScope.None;
                var __statement0_rSchema = provider.GetSchema("#perf");
                var statement0_rRowsProfile = profileRecorder?.CreateSourceRecorder("r");
                var statement0_rRowsSource = SourceInvocation<Musoq.Benchmarks.Scenarios.PerformanceRow>.Open(__statement0_rSchema, "rows", new SourceExecutionContext("r:1", sourceExecutionPlans["r:1"], token, __schemaColumns_compiled_r_0, sourceRuntimeSettingsBySourceContextId["r:1"], logger, OnDataSourceProgress, statement0_rRowsProfile == null ? SourceDiagnostics.None : statement0_rRowsProfile.CreateDiagnostics()) { WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["r:1"].Identity) }, global::Musoq.Schema.SourceArguments.Empty);
                var statement0_rRows = statement0_rRowsProfile == null ? __musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Benchmarks.Scenarios.PerformanceRow>(statement0_rRowsSource.Chunks, __musoqProgressContext, "r:1") : statement0_rRowsSource.Chunks : ProfiledChunkedEnumerable<Musoq.Benchmarks.Scenarios.PerformanceRow>.Create(__musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Benchmarks.Scenarios.PerformanceRow>(statement0_rRowsSource.Chunks, __musoqProgressContext, "r:1") : statement0_rRowsSource.Chunks, statement0_rRowsProfile);
                __op34Scope.Dispose();
                Musoq.Generated.Interpreters.__MusoqBatchReader0.Frame statement0_fRowsReaderBuffer = null;
                var __op36Scope = profileRecorder?.BeginOperatorValue(__op36Handle) ?? OperatorProfileValueScope.None;
                var statement0 = new List<Statement0Row0>();
                __op36Scope.Dispose();
                long __op37InputRows = 0L;
                long __op37OutputRows = 0L;
                var __op37Scope = profileRecorder?.BeginOperatorValue(__op37Handle) ?? OperatorProfileValueScope.None;
                try
                {
                    foreach (var rChunk in statement0_rRows)
                    {
                        if (rChunk is global::Musoq.Schema.DataSources.RowChunk<Musoq.Benchmarks.Scenarios.PerformanceRow> rChunkView)
                        {
                            if (rChunkView.Source is Musoq.Benchmarks.Scenarios.PerformanceRow[] rChunkViewArray)
                            {
                                int rChunkViewOffset = rChunkView.Offset;
                                for (int rIndex = 0, rIndexCount = rChunkView.Count; rIndex < rIndexCount; ++rIndex)
                                {
                                    if ((rIndex & 1023) == 0)
                                    {
                                        token.ThrowIfCancellationRequested();
                                    }

                                    var r = rChunkViewArray[rChunkViewOffset + rIndex];
                                    __op37InputRows++;
                                    __op37OutputRows++;
                                    var __op38Scope = profileRecorder?.BeginOperatorValue(__op38Handle) ?? OperatorProfileValueScope.None;
                                    var _interpreter_Frame = (statement0_fRowsReaderBuffer ?? new Musoq.Generated.Interpreters.__MusoqBatchReader0.Frame());
                                    var statement0_fRows = _interpreter_Frame.Interpret(r.Payload);
                                    __op38Scope.Dispose();
                                    statement0_fRowsReaderBuffer = statement0_fRows;
                                    long __op40InputRows = 0L;
                                    long __op40OutputRows = 0L;
                                    var __op40Scope = profileRecorder?.BeginOperatorValue(__op40Handle) ?? OperatorProfileValueScope.None;
                                    try
                                    {
                                        if (statement0_fRows != null)
                                        {
                                            token.ThrowIfCancellationRequested();
                                            var f = statement0_fRows;
                                            __op40InputRows++;
                                            __op40OutputRows++;
                                            statement0.Add(new Statement0Row0(f.Samples));
                                            __op41OutputRows += 1;
                                        }
                                    }
                                    finally
                                    {
                                        __op40Scope.AddInputRows(__op40InputRows);
                                        __op40Scope.AddOutputRows(__op40OutputRows);
                                        __op40Scope.Dispose();
                                    }
                                }

                                continue;
                            }

                            if (rChunkView.Source is List<Musoq.Benchmarks.Scenarios.PerformanceRow> rChunkViewList)
                            {
                                int rChunkViewOffset = rChunkView.Offset;
                                for (int rIndex = 0, rIndexCount = rChunkView.Count; rIndex < rIndexCount; ++rIndex)
                                {
                                    if ((rIndex & 1023) == 0)
                                    {
                                        token.ThrowIfCancellationRequested();
                                    }

                                    var r = rChunkViewList[rChunkViewOffset + rIndex];
                                    __op37InputRows++;
                                    __op37OutputRows++;
                                    var __op38Scope = profileRecorder?.BeginOperatorValue(__op38Handle) ?? OperatorProfileValueScope.None;
                                    var _interpreter_Frame = (statement0_fRowsReaderBuffer ?? new Musoq.Generated.Interpreters.__MusoqBatchReader0.Frame());
                                    var statement0_fRows = _interpreter_Frame.Interpret(r.Payload);
                                    __op38Scope.Dispose();
                                    statement0_fRowsReaderBuffer = statement0_fRows;
                                    long __op40InputRows = 0L;
                                    long __op40OutputRows = 0L;
                                    var __op40Scope = profileRecorder?.BeginOperatorValue(__op40Handle) ?? OperatorProfileValueScope.None;
                                    try
                                    {
                                        if (statement0_fRows != null)
                                        {
                                            token.ThrowIfCancellationRequested();
                                            var f = statement0_fRows;
                                            __op40InputRows++;
                                            __op40OutputRows++;
                                            statement0.Add(new Statement0Row0(f.Samples));
                                            __op41OutputRows += 1;
                                        }
                                    }
                                    finally
                                    {
                                        __op40Scope.AddInputRows(__op40InputRows);
                                        __op40Scope.AddOutputRows(__op40OutputRows);
                                        __op40Scope.Dispose();
                                    }
                                }

                                continue;
                            }
                        }

                        for (int rIndex = 0, rIndexCount = rChunk.Count; rIndex < rIndexCount; ++rIndex)
                        {
                            if ((rIndex & 1023) == 0)
                            {
                                token.ThrowIfCancellationRequested();
                            }

                            var r = rChunk[rIndex];
                            __op37InputRows++;
                            __op37OutputRows++;
                            var __op38Scope = profileRecorder?.BeginOperatorValue(__op38Handle) ?? OperatorProfileValueScope.None;
                            var _interpreter_Frame = (statement0_fRowsReaderBuffer ?? new Musoq.Generated.Interpreters.__MusoqBatchReader0.Frame());
                            var statement0_fRows = _interpreter_Frame.Interpret(r.Payload);
                            __op38Scope.Dispose();
                            statement0_fRowsReaderBuffer = statement0_fRows;
                            long __op40InputRows = 0L;
                            long __op40OutputRows = 0L;
                            var __op40Scope = profileRecorder?.BeginOperatorValue(__op40Handle) ?? OperatorProfileValueScope.None;
                            try
                            {
                                if (statement0_fRows != null)
                                {
                                    token.ThrowIfCancellationRequested();
                                    var f = statement0_fRows;
                                    __op40InputRows++;
                                    __op40OutputRows++;
                                    statement0.Add(new Statement0Row0(f.Samples));
                                    __op41OutputRows += 1;
                                }
                            }
                            finally
                            {
                                __op40Scope.AddInputRows(__op40InputRows);
                                __op40Scope.AddOutputRows(__op40OutputRows);
                                __op40Scope.Dispose();
                            }
                        }
                    }
                }
                finally
                {
                    __op37Scope.AddInputRows(__op37InputRows);
                    __op37Scope.AddOutputRows(__op37OutputRows);
                    __op37Scope.Dispose();
                }

                if (__op41OutputRows > 0L)
                    profileRecorder?.AddOperatorOutputRows(__op41Handle, __op41OutputRows);
                return statement0;
            }
            catch (Exception __profileException)when (profileRecorder != null && profileRecorder.RecordActiveOperatorException(__profileException, __profileScopeDepth))
            {
                profileRecorder.DisposeActiveOperatorScopes(__profileScopeDepth);
                throw;
            }
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        private static List<Statement1Row0> BuildCte1(Musoq.Schema.ISchemaProvider provider, IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> sourceRuntimeSettingsBySourceContextId, IReadOnlyDictionary<string, SourceExecutionPlan> sourceExecutionPlans, Microsoft.Extensions.Logging.ILogger logger, CancellationToken token, QueryRunContext? __musoqProgressContext, Musoq.Schema.DataSourceEventHandler OnDataSourceProgress, Musoq.Runtime.QueryProgressEventHandler OnQueryProgress, Action<string, QueryPhase> OnPhaseChanged, Musoq.Runtime.Diagnostics.QueryProfileRecorder profileRecorder, CteRowResults _cteRowResults)
        {
            var __profileScopeDepth = profileRecorder?.GetCurrentOperatorScopeDepth() ?? 0;
            try
            {
                var __op43Handle = profileRecorder?.GetOperatorHandle("op43", "CreateTable") ?? OperatorProfileHandle.None;
                var __op44Handle = profileRecorder?.GetOperatorHandle("op44", "ForEach") ?? OperatorProfileHandle.None;
                var __op45Handle = profileRecorder?.GetOperatorHandle("op45", "EnumerableSource") ?? OperatorProfileHandle.None;
                var __op46Handle = profileRecorder?.GetOperatorHandle("op46", "ChunkedForEach") ?? OperatorProfileHandle.None;
                var __op47Handle = profileRecorder?.GetOperatorHandle("op47", "AppendRow") ?? OperatorProfileHandle.None;
                long __op47OutputRows = 0L;
                var __op43Scope = profileRecorder?.BeginOperatorValue(__op43Handle) ?? OperatorProfileValueScope.None;
                var statement1 = new List<Statement1Row0>();
                __op43Scope.Dispose();
                long __op44InputRows = 0L;
                long __op44OutputRows = 0L;
                var __op44Scope = profileRecorder?.BeginOperatorValue(__op44Handle) ?? OperatorProfileValueScope.None;
                try
                {
                    var __storedTable0Rows = _cteRowResults.Slot0;
                    for (int __storedTable0Index = 0; __storedTable0Index < __storedTable0Rows.Count; ++__storedTable0Index)
                    {
                        if ((__storedTable0Index & 1023) == 0)
                        {
                            token.ThrowIfCancellationRequested();
                        }

                        Statement0Row0 rf = __storedTable0Rows[__storedTable0Index];
                        __op44InputRows++;
                        __op44OutputRows++;
                        var __op45Scope = profileRecorder?.BeginOperatorValue(__op45Handle) ?? OperatorProfileValueScope.None;
                        var statement1_xRows = new global::Musoq.Runtime.Helpers.RecordApplyRows<Musoq.Generated.Interpreters.Sensor>(rf.f_Samples);
                        __op45Scope.Dispose();
                        long __op46InputRows = 0L;
                        long __op46OutputRows = 0L;
                        var __op46Scope = profileRecorder?.BeginOperatorValue(__op46Handle) ?? OperatorProfileValueScope.None;
                        try
                        {
                            foreach (var xChunk in statement1_xRows)
                            {
                                for (int xIndex = 0, xIndexCount = xChunk.Count; xIndex < xIndexCount; ++xIndex)
                                {
                                    if ((xIndex & 1023) == 0)
                                    {
                                        token.ThrowIfCancellationRequested();
                                    }

                                    var x = xChunk[xIndex];
                                    __op46InputRows++;
                                    __op46OutputRows++;
                                    statement1.Add(new Statement1Row0(x.Magnitude));
                                    __op47OutputRows += 1;
                                }
                            }
                        }
                        finally
                        {
                            __op46Scope.AddInputRows(__op46InputRows);
                            __op46Scope.AddOutputRows(__op46OutputRows);
                            __op46Scope.Dispose();
                        }
                    }
                }
                finally
                {
                    __op44Scope.AddInputRows(__op44InputRows);
                    __op44Scope.AddOutputRows(__op44OutputRows);
                    __op44Scope.Dispose();
                }

                if (__op47OutputRows > 0L)
                    profileRecorder?.AddOperatorOutputRows(__op47Handle, __op47OutputRows);
                return statement1;
            }
            catch (Exception __profileException)when (profileRecorder != null && profileRecorder.RecordActiveOperatorException(__profileException, __profileScopeDepth))
            {
                profileRecorder.DisposeActiveOperatorScopes(__profileScopeDepth);
                throw;
            }
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        private static List<Statement2Row0> BuildCte2(Musoq.Schema.ISchemaProvider provider, IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> sourceRuntimeSettingsBySourceContextId, IReadOnlyDictionary<string, SourceExecutionPlan> sourceExecutionPlans, Microsoft.Extensions.Logging.ILogger logger, CancellationToken token, QueryRunContext? __musoqProgressContext, Musoq.Schema.DataSourceEventHandler OnDataSourceProgress, Musoq.Runtime.QueryProgressEventHandler OnQueryProgress, Action<string, QueryPhase> OnPhaseChanged, Musoq.Runtime.Diagnostics.QueryProfileRecorder profileRecorder, CteRowResults _cteRowResults)
        {
            var __profileScopeDepth = profileRecorder?.GetCurrentOperatorScopeDepth() ?? 0;
            try
            {
                var __op49Handle = profileRecorder?.GetOperatorHandle("op49", "CreateAggregateLibrary") ?? OperatorProfileHandle.None;
                var __op50Handle = profileRecorder?.GetOperatorHandle("op50", "CreateTable") ?? OperatorProfileHandle.None;
                var __op51Handle = profileRecorder?.GetOperatorHandle("op51", "CreateAggregateContext") ?? OperatorProfileHandle.None;
                var __op52Handle = profileRecorder?.GetOperatorHandle("op52", "ForEach") ?? OperatorProfileHandle.None;
                var __op53Handle = profileRecorder?.GetOperatorHandle("op53", "EnsureAggregateGroup") ?? OperatorProfileHandle.None;
                var __op56Handle = profileRecorder?.GetOperatorHandle("op56", "TypedAggregateSet") ?? OperatorProfileHandle.None;
                var __op57Handle = profileRecorder?.GetOperatorHandle("op57", "TypedAggregateSet") ?? OperatorProfileHandle.None;
                var __op58Handle = profileRecorder?.GetOperatorHandle("op58", "EnsureCapacity") ?? OperatorProfileHandle.None;
                var __op59Handle = profileRecorder?.GetOperatorHandle("op59", "ForEach") ?? OperatorProfileHandle.None;
                var __op60Handle = profileRecorder?.GetOperatorHandle("op60", "AppendRow") ?? OperatorProfileHandle.None;
                long __op56OutputRows = 0L;
                long __op57OutputRows = 0L;
                long __op60OutputRows = 0L;
                var __op49Scope = profileRecorder?.BeginOperatorValue(__op49Handle) ?? OperatorProfileValueScope.None;
                var statement2LibraryBase0 = new Musoq.Plugins.LibraryBase();
                __op49Scope.Dispose();
                var __op50Scope = profileRecorder?.BeginOperatorValue(__op50Handle) ?? OperatorProfileValueScope.None;
                var statement2 = new List<Statement2Row0>();
                __op50Scope.Dispose();
                var __op51Scope = profileRecorder?.BeginOperatorValue(__op51Handle) ?? OperatorProfileValueScope.None;
                var statement2GroupsToFinalize = new List<Statement2AggregateGroup>();
                Statement2AggregateGroup statement2Group = new Statement2AggregateGroup();
                statement2GroupsToFinalize.Add(statement2Group);
                __op51Scope.Dispose();
                long __op52InputRows = 0L;
                long __op52OutputRows = 0L;
                var __op52Scope = profileRecorder?.BeginOperatorValue(__op52Handle) ?? OperatorProfileValueScope.None;
                try
                {
                    var __storedTable1Rows = _cteRowResults.Slot1;
                    for (int __storedTable1Index = 0; __storedTable1Index < __storedTable1Rows.Count; ++__storedTable1Index)
                    {
                        if ((__storedTable1Index & 1023) == 0)
                        {
                            token.ThrowIfCancellationRequested();
                        }

                        Statement1Row0 rfx = __storedTable1Rows[__storedTable1Index];
                        __op52InputRows++;
                        __op52OutputRows++;
                        var __op53Scope = profileRecorder?.BeginOperatorValue(__op53Handle) ?? OperatorProfileValueScope.None;
                        if (statement2Group == null)
                        {
                            statement2Group = new Statement2AggregateGroup();
                            statement2GroupsToFinalize.Add(statement2Group);
                        }

                        __op53Scope.Dispose();
                        int x_Magnitude_Delta = rfx.x_Magnitude.Delta;
                        long? toInt64 = (long?)statement2LibraryBase0.ToInt64(x_Magnitude_Delta);
                        {
                            var __agg0Input = (long?)toInt64;
                            if (__agg0Input.HasValue)
                            {
                                var __agg0Current = __agg0Input.GetValueOrDefault();
                                statement2Group.__agg0.Value = statement2Group.__agg0.HasValue ? checked(statement2Group.__agg0.Value + __agg0Current) : __agg0Current;
                                statement2Group.__agg0.HasValue = true;
                            }
                        }

                        __op56OutputRows += 1;
                        statement2Group.__agg1.Count = checked(statement2Group.__agg1.Count + 1L);
                        __op57OutputRows += 1;
                    }
                }
                finally
                {
                    __op52Scope.AddInputRows(__op52InputRows);
                    __op52Scope.AddOutputRows(__op52OutputRows);
                    __op52Scope.Dispose();
                }

                var __op58Scope = profileRecorder?.BeginOperatorValue(__op58Handle) ?? OperatorProfileValueScope.None;
                try
                {
                    statement2.EnsureCapacity(statement2GroupsToFinalize.Count);
                }
                finally
                {
                    __op58Scope.Dispose();
                }

                long __op59InputRows = 0L;
                long __op59OutputRows = 0L;
                var __op59Scope = profileRecorder?.BeginOperatorValue(__op59Handle) ?? OperatorProfileValueScope.None;
                try
                {
                    foreach (var statement2FinalGroup in statement2GroupsToFinalize)
                    {
                        token.ThrowIfCancellationRequested();
                        __op59InputRows++;
                        __op59OutputRows++;
                        statement2.Add(new Statement2Row0((statement2FinalGroup.__agg0.HasValue ? (long?)statement2FinalGroup.__agg0.Value : null), statement2FinalGroup.__agg1.Count));
                        __op60OutputRows += 1;
                    }
                }
                finally
                {
                    __op59Scope.AddInputRows(__op59InputRows);
                    __op59Scope.AddOutputRows(__op59OutputRows);
                    __op59Scope.Dispose();
                }

                if (__op56OutputRows > 0L)
                    profileRecorder?.AddOperatorOutputRows(__op56Handle, __op56OutputRows);
                if (__op57OutputRows > 0L)
                    profileRecorder?.AddOperatorOutputRows(__op57Handle, __op57OutputRows);
                if (__op60OutputRows > 0L)
                    profileRecorder?.AddOperatorOutputRows(__op60Handle, __op60OutputRows);
                return statement2;
            }
            catch (Exception __profileException)when (profileRecorder != null && profileRecorder.RecordActiveOperatorException(__profileException, __profileScopeDepth))
            {
                profileRecorder.DisposeActiveOperatorScopes(__profileScopeDepth);
                throw;
            }
        }

        private sealed class Statement0Row0
        {
            public Musoq.Generated.Interpreters.Sensor[] f_Samples { get; }

            public Statement0Row0(Musoq.Generated.Interpreters.Sensor[] __value0)
            {
                f_Samples = __value0;
            }
        }

        private sealed class Statement1Row0
        {
            public Musoq.Generated.Interpreters.Reading x_Magnitude { get; }

            public Statement1Row0(Musoq.Generated.Interpreters.Reading __value0)
            {
                x_Magnitude = __value0;
            }
        }

        private sealed class Statement2AggregateGroup
        {
            public Musoq.Plugins.SumAggregateKernel<long>.State __agg0;
            public Musoq.Plugins.CountAllAggregateKernel.State __agg1;
            public Statement2AggregateGroup()
            {
                Musoq.Plugins.SumAggregateKernel<long>.Reset(ref this.__agg0);
                Musoq.Plugins.CountAllAggregateKernel.Reset(ref this.__agg1);
            }

            public void MergeFrom(Statement2AggregateGroup source)
            {
                Musoq.Plugins.SumAggregateKernel<long>.Merge(ref this.__agg0, in source.__agg0);
                Musoq.Plugins.CountAllAggregateKernel.Merge(ref this.__agg1, in source.__agg1);
            }
        }

        private sealed class Statement2Row0
        {
            public long? rfx_Sum_rfx_ToInt64_x_Magnitude_Delta__ { get; }
            public long rfx_Count___ { get; }

            public Statement2Row0(long? __value0, long __value1)
            {
                rfx_Sum_rfx_ToInt64_x_Magnitude_Delta__ = __value0;
                rfx_Count___ = __value1;
            }
        }

        private sealed class ResultRow0 : Row
        {
            public long SamplesRead { get; }
            public long? Total { get; }

            public ResultRow0(long __value0, long? __value1)
            {
                SamplesRead = __value0;
                Total = __value1;
            }

            public override int Count => 2;

            public override void VisitColumns<TVisitor>(ref TVisitor visitor)
            {
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(0, this.SamplesRead, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(1, this.Total, ref visitor);
            }

            public override T GetValue<T>(int columnIndex) => columnIndex switch
            {
                0 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, long>(this.SamplesRead),
                1 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, long?>(this.Total),
                _ => throw new ArgumentOutOfRangeException(nameof(columnIndex))};
        }

        private sealed class CteRowResults
        {
            public List<Statement0Row0> Slot0;
            public List<Statement1Row0> Slot1;
            public List<Statement2Row0> Slot2;
        }
    }
}

// === SyntaxTree:  ===
// <auto-generated>
// This code was generated by Musoq Interpretation Schema code generator.
// Do not modify this file directly.
// </auto-generated>
#nullable enable
using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Dynamic;
using Musoq.Schema.Interpreters;

namespace Musoq.Generated.Interpreters
{
    /// <summary>
    /// Generated interpreter for binary schema 'Reading'.
    /// </summary>
    [global::System.Text.Json.Serialization.JsonConverter(typeof(global::Musoq.Plugins.JsonPayloadConverterFactory))]
    public sealed class Reading : BytesInterpreterBase<Reading>, IBytesInterpreterStatus<Reading>, IParserCompletionLayoutSource, global::Musoq.Plugins.IJsonPayload
    {
        public int Delta { get; set; }

        private static readonly global::Musoq.Schema.Interpreters.ParserCompletionLayout __musoqCompletionLayout = new(new string[] { "Delta" });
        global::Musoq.Schema.Interpreters.ParserCompletionLayout global::Musoq.Schema.Interpreters.IParserCompletionLayoutSource.CompletionLayout => __musoqCompletionLayout;

        private System.Collections.Generic.IReadOnlySet<string>? __completedFieldNames;
        public bool IsFieldComplete(string name) => __completedFieldNames?.Contains(name) ?? true;
        protected override void AttachPartialFieldNames(Reading value, System.Collections.Generic.IReadOnlySet<string> completedFields)
        {
            value.__completedFieldNames = completedFields;
        }

        public void WriteJson(global::System.Text.Json.Utf8JsonWriter writer, global::System.Text.Json.JsonSerializerOptions? options = null)
        {
            writer.WriteStartObject();
            if (IsFieldComplete("Delta"))
            {
                writer.WritePropertyName("Delta");
                var fieldValue = this.Delta;
                global::Musoq.Plugins.JsonPayloadWriter.Write(writer, in fieldValue, options);
            }

            writer.WriteEndObject();
        }

        public override string SchemaName => "Reading";

        public override Reading InterpretAt(ReadOnlySpan<byte> data, int offset) => ((global::Musoq.Schema.Interpreters.IBytesInterpreterStatus<Reading>)this).ReadAt(data, offset).GetValueOrThrow();
        global::Musoq.Schema.Interpreters.ParseAttempt<Reading> global::Musoq.Schema.Interpreters.IBytesInterpreterStatus<Reading>.ReadAt(ReadOnlySpan<byte> data, int offset)
        {
            Reading? __parsedValue = null;
            try
            {
                if (base.InitializeParsePositionStatus(data, offset)is { } __musoqReadFailure0)
                {
                    return global::Musoq.Schema.Interpreters.ParseAttempt<Reading>.Failed(__parsedValue, __musoqReadFailure0);
                }

                SetCurrentField(null);
                __parsedValue = new Reading();
                RecordParsedValue(__parsedValue);
                SetCurrentField("Delta");
                if (base.PrepareByteInputStatus(data, 4)is { } __musoqReadFailure1)
                {
                    return global::Musoq.Schema.Interpreters.ParseAttempt<Reading>.Failed(__parsedValue, __musoqReadFailure1);
                }

                var _field5_Delta = global::System.Buffers.Binary.BinaryPrimitives.ReadInt32LittleEndian(base.TakePreparedBytes(data, 4));
                __parsedValue.Delta = _field5_Delta;
                base.RecordParsedFieldSlot(0);
                return global::Musoq.Schema.Interpreters.ParseAttempt<Reading>.Success(__parsedValue);
            }
            catch (global::Musoq.Schema.Interpreters.ParseException __parseFailure)
            {
                return global::Musoq.Schema.Interpreters.ParseAttempt<Reading>.Failed(__parsedValue, global::Musoq.Schema.Interpreters.ParseFailure.FromException(__parseFailure));
            }
        }
    }

    /// <summary>
    /// Generated interpreter for binary schema 'Sensor'.
    /// </summary>
    [global::System.Text.Json.Serialization.JsonConverter(typeof(global::Musoq.Plugins.JsonPayloadConverterFactory))]
    public sealed class Sensor : BytesInterpreterBase<Sensor>, IBytesInterpreterStatus<Sensor>, IParserCompletionLayoutSource, global::Musoq.Plugins.IJsonPayload
    {
        public byte Flags { get; set; }
        public short Channel { get; set; }
        public Reading Magnitude { get; set; }
        public byte Size { get; set; }
        public byte[] Info { get; set; }

        private static readonly global::Musoq.Schema.Interpreters.ParserCompletionLayout __musoqCompletionLayout = new(new string[] { "Flags", "Channel", "Magnitude", "Size", "Info" });
        global::Musoq.Schema.Interpreters.ParserCompletionLayout global::Musoq.Schema.Interpreters.IParserCompletionLayoutSource.CompletionLayout => __musoqCompletionLayout;

        private System.Collections.Generic.IReadOnlySet<string>? __completedFieldNames;
        public bool IsFieldComplete(string name) => __completedFieldNames?.Contains(name) ?? true;
        protected override void AttachPartialFieldNames(Sensor value, System.Collections.Generic.IReadOnlySet<string> completedFields)
        {
            value.__completedFieldNames = completedFields;
        }

        public void WriteJson(global::System.Text.Json.Utf8JsonWriter writer, global::System.Text.Json.JsonSerializerOptions? options = null)
        {
            writer.WriteStartObject();
            if (IsFieldComplete("Flags"))
            {
                writer.WritePropertyName("Flags");
                var fieldValue = this.Flags;
                global::Musoq.Plugins.JsonPayloadWriter.Write(writer, in fieldValue, options);
            }

            if (IsFieldComplete("Channel"))
            {
                writer.WritePropertyName("Channel");
                var fieldValue = this.Channel;
                global::Musoq.Plugins.JsonPayloadWriter.Write(writer, in fieldValue, options);
            }

            if (IsFieldComplete("Magnitude"))
            {
                writer.WritePropertyName("Magnitude");
                var fieldValue = this.Magnitude;
                global::Musoq.Plugins.JsonPayloadWriter.Write(writer, in fieldValue, options);
            }

            if (IsFieldComplete("Size"))
            {
                writer.WritePropertyName("Size");
                var fieldValue = this.Size;
                global::Musoq.Plugins.JsonPayloadWriter.Write(writer, in fieldValue, options);
            }

            if (IsFieldComplete("Info"))
            {
                writer.WritePropertyName("Info");
                var fieldValue = this.Info;
                global::Musoq.Plugins.JsonPayloadWriter.Write(writer, in fieldValue, options);
            }

            writer.WriteEndObject();
        }

        public override string SchemaName => "Sensor";

        public override Sensor InterpretAt(ReadOnlySpan<byte> data, int offset) => ((global::Musoq.Schema.Interpreters.IBytesInterpreterStatus<Sensor>)this).ReadAt(data, offset).GetValueOrThrow();
        global::Musoq.Schema.Interpreters.ParseAttempt<Sensor> global::Musoq.Schema.Interpreters.IBytesInterpreterStatus<Sensor>.ReadAt(ReadOnlySpan<byte> data, int offset)
        {
            Sensor? __parsedValue = null;
            try
            {
                if (base.InitializeParsePositionStatus(data, offset)is { } __musoqReadFailure0)
                {
                    return global::Musoq.Schema.Interpreters.ParseAttempt<Sensor>.Failed(__parsedValue, __musoqReadFailure0);
                }

                SetCurrentField(null);
                __parsedValue = new Sensor();
                RecordParsedValue(__parsedValue);
                SetCurrentField("Flags");
                if (base.PrepareByteInputStatus(data, 1)is { } __musoqReadFailure1)
                {
                    return global::Musoq.Schema.Interpreters.ParseAttempt<Sensor>.Failed(__parsedValue, __musoqReadFailure1);
                }

                var _field5_Flags = base.TakePreparedBytes(data, 1)[0];
                __parsedValue.Flags = _field5_Flags;
                base.RecordParsedFieldSlot(0);
                SetCurrentField("Channel");
                if (base.PrepareByteInputStatus(data, 2)is { } __musoqReadFailure2)
                {
                    return global::Musoq.Schema.Interpreters.ParseAttempt<Sensor>.Failed(__parsedValue, __musoqReadFailure2);
                }

                var _field7_Channel = global::System.Buffers.Binary.BinaryPrimitives.ReadInt16BigEndian(base.TakePreparedBytes(data, 2));
                __parsedValue.Channel = _field7_Channel;
                base.RecordParsedFieldSlot(1);
                SetCurrentField("Magnitude");
                var __field9_Magnitude_substreamLength = 4;
                if (base.PrepareSubstreamStatus(data, __field9_Magnitude_substreamLength)is { } __musoqReadFailure3)
                {
                    return global::Musoq.Schema.Interpreters.ParseAttempt<Sensor>.Failed(__parsedValue, __musoqReadFailure3);
                }

                var __field9_Magnitude_substreamSlice = data.Slice(ParsePosition, __field9_Magnitude_substreamLength);
                var __field9_Magnitude_substreamStart = ParsePosition;
                var __field9_Magnitude_substreamInterpreter = new Reading();
                var __musoqReadResult4 = base.InterpretNestedAtStatus(__field9_Magnitude_substreamInterpreter, __field9_Magnitude_substreamSlice, 0, "Magnitude");
                if (!__musoqReadResult4.Succeeded)
                {
                    return global::Musoq.Schema.Interpreters.ParseAttempt<Sensor>.Failed(__parsedValue, __musoqReadResult4.Failure!);
                }

                var _field9_Magnitude = __musoqReadResult4.Value!;
                if (base.CheckSubstreamConsumptionStatus("Magnitude", __field9_Magnitude_substreamLength, __field9_Magnitude_substreamInterpreter)is { } __musoqReadFailure5)
                {
                    return global::Musoq.Schema.Interpreters.ParseAttempt<Sensor>.Failed(__parsedValue, __musoqReadFailure5);
                }

                ParsePosition = __field9_Magnitude_substreamStart + __field9_Magnitude_substreamLength;
                BitOffset = 0;
                __parsedValue.Magnitude = _field9_Magnitude;
                base.RecordParsedFieldSlot(2);
                SetCurrentField("Size");
                if (base.PrepareByteInputStatus(data, 1)is { } __musoqReadFailure6)
                {
                    return global::Musoq.Schema.Interpreters.ParseAttempt<Sensor>.Failed(__parsedValue, __musoqReadFailure6);
                }

                var _field4_Size = base.TakePreparedBytes(data, 1)[0];
                __parsedValue.Size = _field4_Size;
                base.RecordParsedFieldSlot(3);
                SetCurrentField("Info");
                var __musoqReadResult8 = base.ResolveSizeValueStatus<byte>((byte?)(_field4_Size), ParseErrorCode.InvalidSize);
                if (!__musoqReadResult8.Succeeded)
                {
                    return global::Musoq.Schema.Interpreters.ParseAttempt<Sensor>.Failed(__parsedValue, __musoqReadResult8.Failure!);
                }

                var __musoqReadSize7 = __musoqReadResult8.Value!;
                if (base.PrepareByteArrayStatus(data, __musoqReadSize7)is { } __musoqReadFailure9)
                {
                    return global::Musoq.Schema.Interpreters.ParseAttempt<Sensor>.Failed(__parsedValue, __musoqReadFailure9);
                }

                var _field4_Info = base.ReadPreparedByteArray(data, __musoqReadSize7);
                __parsedValue.Info = _field4_Info;
                base.RecordParsedFieldSlot(4);
                return global::Musoq.Schema.Interpreters.ParseAttempt<Sensor>.Success(__parsedValue);
            }
            catch (global::Musoq.Schema.Interpreters.ParseException __parseFailure)
            {
                return global::Musoq.Schema.Interpreters.ParseAttempt<Sensor>.Failed(__parsedValue, global::Musoq.Schema.Interpreters.ParseFailure.FromException(__parseFailure));
            }
        }
    }

    /// <summary>
    /// Generated interpreter for binary schema 'Frame'.
    /// </summary>
    [global::System.Text.Json.Serialization.JsonConverter(typeof(global::Musoq.Plugins.JsonPayloadConverterFactory))]
    public sealed class Frame : BytesInterpreterBase<Frame>, IBytesInterpreterStatus<Frame>, IParserCompletionLayoutSource, global::Musoq.Plugins.IJsonPayload
    {
        public Sensor[] Samples { get; set; }

        private static readonly global::Musoq.Schema.Interpreters.ParserCompletionLayout __musoqCompletionLayout = new(new string[] { "Samples" });
        global::Musoq.Schema.Interpreters.ParserCompletionLayout global::Musoq.Schema.Interpreters.IParserCompletionLayoutSource.CompletionLayout => __musoqCompletionLayout;

        private System.Collections.Generic.IReadOnlySet<string>? __completedFieldNames;
        public bool IsFieldComplete(string name) => __completedFieldNames?.Contains(name) ?? true;
        protected override void AttachPartialFieldNames(Frame value, System.Collections.Generic.IReadOnlySet<string> completedFields)
        {
            value.__completedFieldNames = completedFields;
        }

        public void WriteJson(global::System.Text.Json.Utf8JsonWriter writer, global::System.Text.Json.JsonSerializerOptions? options = null)
        {
            writer.WriteStartObject();
            if (IsFieldComplete("Samples"))
            {
                writer.WritePropertyName("Samples");
                var fieldValue = this.Samples;
                global::Musoq.Plugins.JsonPayloadWriter.Write(writer, in fieldValue, options);
            }

            writer.WriteEndObject();
        }

        public override string SchemaName => "Frame";

        public override Frame InterpretAt(ReadOnlySpan<byte> data, int offset) => ((global::Musoq.Schema.Interpreters.IBytesInterpreterStatus<Frame>)this).ReadAt(data, offset).GetValueOrThrow();
        global::Musoq.Schema.Interpreters.ParseAttempt<Frame> global::Musoq.Schema.Interpreters.IBytesInterpreterStatus<Frame>.ReadAt(ReadOnlySpan<byte> data, int offset)
        {
            Frame? __parsedValue = null;
            try
            {
                if (base.InitializeParsePositionStatus(data, offset)is { } __musoqReadFailure0)
                {
                    return global::Musoq.Schema.Interpreters.ParseAttempt<Frame>.Failed(__parsedValue, __musoqReadFailure0);
                }

                SetCurrentField(null);
                __parsedValue = new Frame();
                RecordParsedValue(__parsedValue);
                SetCurrentField("Samples");
                var __field7_Samples_list = new System.Collections.Generic.List<Sensor>();
                Sensor __field7_Samples_lastElem;
                var __field7_Samples_iteration = 0;
                while (!IsAtEnd(data))
                {
                    if (base.CheckRepeatIterationStatus("Samples", __field7_Samples_iteration++, 10000)is { } __musoqReadFailure1)
                    {
                        return global::Musoq.Schema.Interpreters.ParseAttempt<Frame>.Failed(__parsedValue, __musoqReadFailure1);
                    }

                    var __field7_Samples_startPos = ParsePosition;
                    var __field7_Samples_startBit = BitOffset;
                    var ___field7_Samples_lastElem_value_interpreter = new Sensor();
                    var __musoqReadResult2 = base.InterpretNestedStatus(___field7_Samples_lastElem_value_interpreter, data, "Samples");
                    if (!__musoqReadResult2.Succeeded)
                    {
                        return global::Musoq.Schema.Interpreters.ParseAttempt<Frame>.Failed(__parsedValue, __musoqReadResult2.Failure!);
                    }

                    var __field7_Samples_lastElem_value = __musoqReadResult2.Value!;
                    __field7_Samples_lastElem = __field7_Samples_lastElem_value;
                    __field7_Samples_list.Add(__field7_Samples_lastElem);
                    if (base.CheckRepeatProgressStatus("Samples", __field7_Samples_startPos, __field7_Samples_startBit)is { } __musoqReadFailure3)
                    {
                        return global::Musoq.Schema.Interpreters.ParseAttempt<Frame>.Failed(__parsedValue, __musoqReadFailure3);
                    }
                }

                var _field7_Samples = __field7_Samples_list.ToArray();
                __parsedValue.Samples = _field7_Samples;
                base.RecordParsedFieldSlot(0);
                return global::Musoq.Schema.Interpreters.ParseAttempt<Frame>.Success(__parsedValue);
            }
            catch (global::Musoq.Schema.Interpreters.ParseException __parseFailure)
            {
                return global::Musoq.Schema.Interpreters.ParseAttempt<Frame>.Failed(__parsedValue, global::Musoq.Schema.Interpreters.ParseFailure.FromException(__parseFailure));
            }
        }
    }

    internal static class __MusoqBatchReader0
    {
        /// <summary>
        /// Generated interpreter for binary schema 'Frame'.
        /// </summary>
        [global::System.Text.Json.Serialization.JsonConverter(typeof(global::Musoq.Plugins.JsonPayloadConverterFactory))]
        public sealed class Frame : BytesInterpreterBase<Frame>, IBytesInterpreterStatus<Frame>, IParserCompletionLayoutSource, global::Musoq.Plugins.IJsonPayload
        {
            public Sensor[] Samples { get; set; }

            private static readonly global::Musoq.Schema.Interpreters.ParserCompletionLayout __musoqCompletionLayout = new(new string[] { "Samples" });
            global::Musoq.Schema.Interpreters.ParserCompletionLayout global::Musoq.Schema.Interpreters.IParserCompletionLayoutSource.CompletionLayout => __musoqCompletionLayout;

            private System.Collections.Generic.IReadOnlySet<string>? __completedFieldNames;
            public bool IsFieldComplete(string name) => __completedFieldNames?.Contains(name) ?? true;
            protected override void AttachPartialFieldNames(Frame value, System.Collections.Generic.IReadOnlySet<string> completedFields)
            {
                value.__completedFieldNames = completedFields;
            }

            public void WriteJson(global::System.Text.Json.Utf8JsonWriter writer, global::System.Text.Json.JsonSerializerOptions? options = null)
            {
                writer.WriteStartObject();
                if (IsFieldComplete("Samples"))
                {
                    writer.WritePropertyName("Samples");
                    var fieldValue = this.Samples;
                    global::Musoq.Plugins.JsonPayloadWriter.Write(writer, in fieldValue, options);
                }

                writer.WriteEndObject();
            }

            public override string SchemaName => "Frame";

            private static int __MusoqCountRecords(ReadOnlySpan<byte> bytes)
            {
                var count = 0;
                while (!bytes.IsEmpty)
                {
                    if (bytes.Length < 8 || count >= 10000)
                        return -1;
                    var size = 8 + bytes[7];
                    if (size > bytes.Length)
                        return -1;
                    bytes = bytes.Slice(size);
                    count++;
                }

                return count;
            }

            public override Frame InterpretAt(ReadOnlySpan<byte> data, int offset) => ((global::Musoq.Schema.Interpreters.IBytesInterpreterStatus<Frame>)this).ReadAt(data, offset).GetValueOrThrow();
            global::Musoq.Schema.Interpreters.ParseAttempt<Frame> global::Musoq.Schema.Interpreters.IBytesInterpreterStatus<Frame>.ReadAt(ReadOnlySpan<byte> data, int offset)
            {
                Frame? __parsedValue = null;
                try
                {
                    if (base.InitializeParsePositionStatus(data, offset)is { } __musoqReadFailure0)
                    {
                        return global::Musoq.Schema.Interpreters.ParseAttempt<Frame>.Failed(__parsedValue, __musoqReadFailure0);
                    }

                    SetCurrentField(null);
                    var __recordCount = __MusoqCountRecords(data.Slice(offset));
                    if (__recordCount >= 0)
                    {
                        var __remaining = data.Slice(offset);
                        var __records = new global::Musoq.Generated.Interpreters.Sensor[__recordCount];
                        for (var __index = 0; __index < __recordCount; __index++)
                        {
                            var __item = new global::Musoq.Generated.Interpreters.Sensor();
                            var __tail = __remaining[7];
                            __item.Flags = __remaining.Slice(0, 1)[0];
                            __item.Channel = global::System.Buffers.Binary.BinaryPrimitives.ReadInt16BigEndian(__remaining.Slice(1, 2));
                            __item.Magnitude = new global::Musoq.Generated.Interpreters.Reading();
                            __item.Magnitude.Delta = global::System.Buffers.Binary.BinaryPrimitives.ReadInt32LittleEndian(__remaining.Slice(3, 4));
                            __item.Size = __remaining.Slice(7, 1)[0];
                            __item.Info = __remaining.Slice(8, __tail).ToArray();
                            __records[__index] = __item;
                            __remaining = __remaining.Slice(8 + __tail);
                        }

                        ((Frame)this).Samples = __records;
                        return global::Musoq.Schema.Interpreters.ParseAttempt<Frame>.Success((Frame)this);
                    }

                    __parsedValue = new Frame();
                    RecordParsedValue(__parsedValue);
                    SetCurrentField("Samples");
                    var __field7_Samples_list = new System.Collections.Generic.List<Sensor>();
                    Sensor __field7_Samples_lastElem;
                    var __field7_Samples_iteration = 0;
                    while (!IsAtEnd(data))
                    {
                        if (base.CheckRepeatIterationStatus("Samples", __field7_Samples_iteration++, 10000)is { } __musoqReadFailure1)
                        {
                            return global::Musoq.Schema.Interpreters.ParseAttempt<Frame>.Failed(__parsedValue, __musoqReadFailure1);
                        }

                        var __field7_Samples_startPos = ParsePosition;
                        var __field7_Samples_startBit = BitOffset;
                        var ___field7_Samples_lastElem_value_interpreter = new Sensor();
                        var __musoqReadResult2 = base.InterpretNestedStatus(___field7_Samples_lastElem_value_interpreter, data, "Samples");
                        if (!__musoqReadResult2.Succeeded)
                        {
                            return global::Musoq.Schema.Interpreters.ParseAttempt<Frame>.Failed(__parsedValue, __musoqReadResult2.Failure!);
                        }

                        var __field7_Samples_lastElem_value = __musoqReadResult2.Value!;
                        __field7_Samples_lastElem = __field7_Samples_lastElem_value;
                        __field7_Samples_list.Add(__field7_Samples_lastElem);
                        if (base.CheckRepeatProgressStatus("Samples", __field7_Samples_startPos, __field7_Samples_startBit)is { } __musoqReadFailure3)
                        {
                            return global::Musoq.Schema.Interpreters.ParseAttempt<Frame>.Failed(__parsedValue, __musoqReadFailure3);
                        }
                    }

                    var _field7_Samples = __field7_Samples_list.ToArray();
                    __parsedValue.Samples = _field7_Samples;
                    base.RecordParsedFieldSlot(0);
                    return global::Musoq.Schema.Interpreters.ParseAttempt<Frame>.Success(__parsedValue);
                }
                catch (global::Musoq.Schema.Interpreters.ParseException __parseFailure)
                {
                    return global::Musoq.Schema.Interpreters.ParseAttempt<Frame>.Failed(__parsedValue, global::Musoq.Schema.Interpreters.ParseFailure.FromException(__parseFailure));
                }
            }
        }
    }
}
