// === Parsed Query ===
/*
binary Sensor { Flags: byte, Channel: short be, Magnitude: int le, Size: byte, Info: byte[Size] }; binary Frame { Samples: Sensor repeat until eof }; select Count(*) as Frames from perf.rows() r cross apply Interpret<Frame>(r.Payload) f
*/

// === Logical Plan ===
/*
MultiStatement
  Project [r.Payload as r.Payload]
    Apply [Cross]
      SchemaScan [#perf.rows() as r]
      InterpretSource [#Frame(r.Payload) as f]
  Project [1 as 1, AggRef(rf.Count(*)) as rf.Count(*)]
    Aggregate [keys: 1] [aggs: Count(*)]
      CteRef [rf as rf]
  Project [rf.Count(*) as Frames]
    CteRef [rfScore as rfScore]
*/

// === Physical Plan ===
/*
PhysicalMultiStatement
  PhysicalProject [r.Payload as r.Payload]
    PhysicalNestedLoopApply [Cross]
      PhysicalSchemaScan [#perf.rows() as r]
      PhysicalInterpretSource [#Frame(r.Payload) as f] [reusable scalar reader] [validate binary batch] [byte fields: Samples=Discard]
  PhysicalProject [AggRef(rf.Count(*)) as rf.Count(*)]
    PhysicalSingleKeyAggregate [key: 1 (Int16)] [aggs: Count(*)]
      PhysicalCteRef [rf as rf]
  PhysicalProject [rf.Count(*) as Frames]
    PhysicalCteRef [rfScore as rfScore]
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
      r.Payload: byte[] <- field r_Payload
    TableRow [rf]
      r.Payload: byte[] <- field r_Payload
    AggregateGroup [Statement1AggregateGroup; keys: 0; typed aggs: 1]
    Generated [Statement1Row0]
      rf.Count(*): long <- field rf_Count___
    TableRow [rfScore]
      rf.Count(*): long <- field rf_Count___
    Generated [ResultRow0]
      Frames: long <- field Frames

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
        AppendRow [statement0 <- Statement0Row0(r.Payload: r.Payload)]
    StoreTable [statement0 -> _cteRowResults.Slot0: List<Statement0Row0>]
    CreateTable [statement1: Statement1Row0]
    CreateAggregateContext [statement1RootGroup, statement1Group, statement1GroupsToFinalize; typed: Statement1AggregateGroup]
    ForEach [rf in _cteRowResults.Slot0]
      EnsureAggregateGroup [statement1Group; typed: Statement1AggregateGroup]
      TypedAggregateSet [Set(statement1Group.__agg0)]
    EnsureCapacity [statement1 <- statement1GroupsToFinalize.Count]
    ForEach [statement1FinalGroup in statement1GroupsToFinalize]
      AppendRow [statement1 <- Statement1Row0(rf.Count(*): rf.Count(*))]
    StoreTable [statement1 -> _cteRowResults.Slot1: List<Statement1Row0>]
    BeginResult [result: ResultRow0 from ResultRow0]
    PhaseBoundary [Select]
    ForEach [rfScore in _cteRowResults.Slot1]
      EmitRow [result <- ResultRow0(Frames: rfScore.rf.Count(*))]
    CompleteResult [result: ResultRow0 <- ResultRow0]
*/

// === Generated C# ===

// === SyntaxTree:  ===
namespace Sample_EP_Binary_Validate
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
            new Column("r.Payload", typeof(byte[]), 0)
        };
        private static readonly Column[] __columns_compiled_statement1_2 = new Column[]
        {
            new Column("rf.Count(*)", typeof(long), 0)
        };
        private static readonly Column[] __columns_compiled_result_3 = new Column[]
        {
            new Column("Frames", typeof(long), 0)
        };
        public ISchemaProvider Provider { get; set; }
        public IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> SourceRuntimeSettingsBySourceContextId { get; set; }
        public IReadOnlyDictionary<string, IReadOnlyList<SourceRuntimeSettingDescription>> SourceRuntimeSettingDescriptionsBySourceContextId { get; set; }
        public IReadOnlyDictionary<string, SourceExecutionPlan> SourceExecutionPlans { get; set; }
        public ILogger Logger { get; set; }
        public TypedParameterSnapshot TypedParameters { get; set; } = TypedParameterSnapshot.Empty;
        public IReadOnlyList<ScriptParameterDefinition> ParameterDefinitions { get; } = Array.Empty<ScriptParameterDefinition>();
        public IReadOnlyList<ScriptParameterContract> ParameterContracts { get; } = Array.Empty<ScriptParameterContract>();
        public ResultColumns ResultColumns { get; } = new ResultColumns(__columns_compiled_result_3);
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
                OnPhaseChanged("compiled", QueryPhase.Select);
                var __storedTable1Rows = _cteRowResults.Slot1;
                for (int __storedTable1Index = 0; __storedTable1Index < __storedTable1Rows.Count; ++__storedTable1Index)
                {
                    if ((__storedTable1Index & 1023) == 0)
                    {
                        token.ThrowIfCancellationRequested();
                    }

                    Statement1Row0 rfScore = __storedTable1Rows[__storedTable1Index];
                    yield return new ResultRow0(rfScore.rf_Count___);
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
                var __op19Handle = profileRecorder?.GetOperatorHandle("op19", "PhaseBoundary") ?? OperatorProfileHandle.None;
                var __op20Handle = profileRecorder?.GetOperatorHandle("op20", "PhaseBoundary") ?? OperatorProfileHandle.None;
                var __op40Handle = profileRecorder?.GetOperatorHandle("op40", "PhaseBoundary") ?? OperatorProfileHandle.None;
                var __op41Handle = profileRecorder?.GetOperatorHandle("op41", "ForEach") ?? OperatorProfileHandle.None;
                var __op42Handle = profileRecorder?.GetOperatorHandle("op42", "EmitRow") ?? OperatorProfileHandle.None;
                long __op42OutputRows = 0L;
                try
                {
                    var __op19Scope = profileRecorder?.BeginOperatorValue(__op19Handle) ?? OperatorProfileValueScope.None;
                    OnPhaseChanged("compiled", QueryPhase.Begin);
                    __op19Scope.Dispose();
                    var __op20Scope = profileRecorder?.BeginOperatorValue(__op20Handle) ?? OperatorProfileValueScope.None;
                    OnPhaseChanged("compiled", QueryPhase.From);
                    __op20Scope.Dispose();
                    _cteRowResults.Slot0 = BuildCte0(provider, sourceRuntimeSettingsBySourceContextId, sourceExecutionPlans, logger, token, __musoqProgressContext, OnDataSourceProgress, OnQueryProgress, OnPhaseChanged, profileRecorder, _cteRowResults);
                    _cteRowResults.Slot1 = BuildCte1(provider, sourceRuntimeSettingsBySourceContextId, sourceExecutionPlans, logger, token, __musoqProgressContext, OnDataSourceProgress, OnQueryProgress, OnPhaseChanged, profileRecorder, _cteRowResults);
                    var __op40Scope = profileRecorder?.BeginOperatorValue(__op40Handle) ?? OperatorProfileValueScope.None;
                    OnPhaseChanged("compiled", QueryPhase.Select);
                    __op40Scope.Dispose();
                    long __op41InputRows = 0L;
                    long __op41OutputRows = 0L;
                    var __op41Scope = profileRecorder?.BeginOperatorValue(__op41Handle) ?? OperatorProfileValueScope.None;
                    try
                    {
                        var __storedTable1Rows = _cteRowResults.Slot1;
                        for (int __storedTable1Index = 0; __storedTable1Index < __storedTable1Rows.Count; ++__storedTable1Index)
                        {
                            if ((__storedTable1Index & 1023) == 0)
                            {
                                token.ThrowIfCancellationRequested();
                            }

                            Statement1Row0 rfScore = __storedTable1Rows[__storedTable1Index];
                            __op41InputRows++;
                            __op41OutputRows++;
                            __op42OutputRows += 1;
                            yield return new ResultRow0(rfScore.rf_Count___);
                        }
                    }
                    finally
                    {
                        __op41Scope.AddInputRows(__op41InputRows);
                        __op41Scope.AddOutputRows(__op41OutputRows);
                        __op41Scope.Dispose();
                    }
                }
                finally
                {
                    if (__op42OutputRows > 0L)
                        profileRecorder?.AddOperatorOutputRows(__op42Handle, __op42OutputRows);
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
                                statement0.Add(new Statement0Row0(r.Payload));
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
                                statement0.Add(new Statement0Row0(r.Payload));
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
                        statement0.Add(new Statement0Row0(r.Payload));
                    }
                }
            }

            return statement0;
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        private static List<Statement1Row0> BuildCte1(Musoq.Schema.ISchemaProvider provider, IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> sourceRuntimeSettingsBySourceContextId, IReadOnlyDictionary<string, SourceExecutionPlan> sourceExecutionPlans, Microsoft.Extensions.Logging.ILogger logger, CancellationToken token, QueryRunContext? __musoqProgressContext, Musoq.Schema.DataSourceEventHandler OnDataSourceProgress, Musoq.Runtime.QueryProgressEventHandler OnQueryProgress, Action<string, QueryPhase> OnPhaseChanged, CteRowResults _cteRowResults)
        {
            var statement1 = new List<Statement1Row0>();
            var statement1GroupsToFinalize = new List<Statement1AggregateGroup>();
            Statement1AggregateGroup statement1Group = new Statement1AggregateGroup();
            statement1GroupsToFinalize.Add(statement1Group);
            var __storedTable0Rows = _cteRowResults.Slot0;
            for (int __storedTable0Index = 0; __storedTable0Index < __storedTable0Rows.Count; ++__storedTable0Index)
            {
                if ((__storedTable0Index & 1023) == 0)
                {
                    token.ThrowIfCancellationRequested();
                }

                Statement0Row0 rf = __storedTable0Rows[__storedTable0Index];
                if (statement1Group == null)
                {
                    statement1Group = new Statement1AggregateGroup();
                    statement1GroupsToFinalize.Add(statement1Group);
                }

                statement1Group.__agg0.Count = checked(statement1Group.__agg0.Count + 1L);
            }

            statement1.EnsureCapacity(statement1GroupsToFinalize.Count);
            foreach (var statement1FinalGroup in statement1GroupsToFinalize)
            {
                token.ThrowIfCancellationRequested();
                statement1.Add(new Statement1Row0(statement1FinalGroup.__agg0.Count));
            }

            return statement1;
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        private static List<Statement0Row0> BuildCte0(Musoq.Schema.ISchemaProvider provider, IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> sourceRuntimeSettingsBySourceContextId, IReadOnlyDictionary<string, SourceExecutionPlan> sourceExecutionPlans, Microsoft.Extensions.Logging.ILogger logger, CancellationToken token, QueryRunContext? __musoqProgressContext, Musoq.Schema.DataSourceEventHandler OnDataSourceProgress, Musoq.Runtime.QueryProgressEventHandler OnQueryProgress, Action<string, QueryPhase> OnPhaseChanged, Musoq.Runtime.Diagnostics.QueryProfileRecorder profileRecorder, CteRowResults _cteRowResults)
        {
            var __profileScopeDepth = profileRecorder?.GetCurrentOperatorScopeDepth() ?? 0;
            try
            {
                var __op21Handle = profileRecorder?.GetOperatorHandle("op21", "SourceScan") ?? OperatorProfileHandle.None;
                var __op23Handle = profileRecorder?.GetOperatorHandle("op23", "CreateTable") ?? OperatorProfileHandle.None;
                var __op24Handle = profileRecorder?.GetOperatorHandle("op24", "ChunkedForEach") ?? OperatorProfileHandle.None;
                var __op25Handle = profileRecorder?.GetOperatorHandle("op25", "InterpretSource") ?? OperatorProfileHandle.None;
                var __op27Handle = profileRecorder?.GetOperatorHandle("op27", "ScalarForEach") ?? OperatorProfileHandle.None;
                var __op28Handle = profileRecorder?.GetOperatorHandle("op28", "AppendRow") ?? OperatorProfileHandle.None;
                long __op28OutputRows = 0L;
                var __op21Scope = profileRecorder?.BeginOperatorValue(__op21Handle) ?? OperatorProfileValueScope.None;
                var __statement0_rSchema = provider.GetSchema("#perf");
                var statement0_rRowsProfile = profileRecorder?.CreateSourceRecorder("r");
                var statement0_rRowsSource = SourceInvocation<Musoq.Benchmarks.Scenarios.PerformanceRow>.Open(__statement0_rSchema, "rows", new SourceExecutionContext("r:1", sourceExecutionPlans["r:1"], token, __schemaColumns_compiled_r_0, sourceRuntimeSettingsBySourceContextId["r:1"], logger, OnDataSourceProgress, statement0_rRowsProfile == null ? SourceDiagnostics.None : statement0_rRowsProfile.CreateDiagnostics()) { WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["r:1"].Identity) }, global::Musoq.Schema.SourceArguments.Empty);
                var statement0_rRows = statement0_rRowsProfile == null ? __musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Benchmarks.Scenarios.PerformanceRow>(statement0_rRowsSource.Chunks, __musoqProgressContext, "r:1") : statement0_rRowsSource.Chunks : ProfiledChunkedEnumerable<Musoq.Benchmarks.Scenarios.PerformanceRow>.Create(__musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Benchmarks.Scenarios.PerformanceRow>(statement0_rRowsSource.Chunks, __musoqProgressContext, "r:1") : statement0_rRowsSource.Chunks, statement0_rRowsProfile);
                __op21Scope.Dispose();
                Musoq.Generated.Interpreters.__MusoqBatchReader0.Frame statement0_fRowsReaderBuffer = null;
                var __op23Scope = profileRecorder?.BeginOperatorValue(__op23Handle) ?? OperatorProfileValueScope.None;
                var statement0 = new List<Statement0Row0>();
                __op23Scope.Dispose();
                long __op24InputRows = 0L;
                long __op24OutputRows = 0L;
                var __op24Scope = profileRecorder?.BeginOperatorValue(__op24Handle) ?? OperatorProfileValueScope.None;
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
                                    __op24InputRows++;
                                    __op24OutputRows++;
                                    var __op25Scope = profileRecorder?.BeginOperatorValue(__op25Handle) ?? OperatorProfileValueScope.None;
                                    var _interpreter_Frame = (statement0_fRowsReaderBuffer ?? new Musoq.Generated.Interpreters.__MusoqBatchReader0.Frame());
                                    var statement0_fRows = _interpreter_Frame.Interpret(r.Payload);
                                    __op25Scope.Dispose();
                                    statement0_fRowsReaderBuffer = statement0_fRows;
                                    long __op27InputRows = 0L;
                                    long __op27OutputRows = 0L;
                                    var __op27Scope = profileRecorder?.BeginOperatorValue(__op27Handle) ?? OperatorProfileValueScope.None;
                                    try
                                    {
                                        if (statement0_fRows != null)
                                        {
                                            token.ThrowIfCancellationRequested();
                                            var f = statement0_fRows;
                                            __op27InputRows++;
                                            __op27OutputRows++;
                                            statement0.Add(new Statement0Row0(r.Payload));
                                            __op28OutputRows += 1;
                                        }
                                    }
                                    finally
                                    {
                                        __op27Scope.AddInputRows(__op27InputRows);
                                        __op27Scope.AddOutputRows(__op27OutputRows);
                                        __op27Scope.Dispose();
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
                                    __op24InputRows++;
                                    __op24OutputRows++;
                                    var __op25Scope = profileRecorder?.BeginOperatorValue(__op25Handle) ?? OperatorProfileValueScope.None;
                                    var _interpreter_Frame = (statement0_fRowsReaderBuffer ?? new Musoq.Generated.Interpreters.__MusoqBatchReader0.Frame());
                                    var statement0_fRows = _interpreter_Frame.Interpret(r.Payload);
                                    __op25Scope.Dispose();
                                    statement0_fRowsReaderBuffer = statement0_fRows;
                                    long __op27InputRows = 0L;
                                    long __op27OutputRows = 0L;
                                    var __op27Scope = profileRecorder?.BeginOperatorValue(__op27Handle) ?? OperatorProfileValueScope.None;
                                    try
                                    {
                                        if (statement0_fRows != null)
                                        {
                                            token.ThrowIfCancellationRequested();
                                            var f = statement0_fRows;
                                            __op27InputRows++;
                                            __op27OutputRows++;
                                            statement0.Add(new Statement0Row0(r.Payload));
                                            __op28OutputRows += 1;
                                        }
                                    }
                                    finally
                                    {
                                        __op27Scope.AddInputRows(__op27InputRows);
                                        __op27Scope.AddOutputRows(__op27OutputRows);
                                        __op27Scope.Dispose();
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
                            __op24InputRows++;
                            __op24OutputRows++;
                            var __op25Scope = profileRecorder?.BeginOperatorValue(__op25Handle) ?? OperatorProfileValueScope.None;
                            var _interpreter_Frame = (statement0_fRowsReaderBuffer ?? new Musoq.Generated.Interpreters.__MusoqBatchReader0.Frame());
                            var statement0_fRows = _interpreter_Frame.Interpret(r.Payload);
                            __op25Scope.Dispose();
                            statement0_fRowsReaderBuffer = statement0_fRows;
                            long __op27InputRows = 0L;
                            long __op27OutputRows = 0L;
                            var __op27Scope = profileRecorder?.BeginOperatorValue(__op27Handle) ?? OperatorProfileValueScope.None;
                            try
                            {
                                if (statement0_fRows != null)
                                {
                                    token.ThrowIfCancellationRequested();
                                    var f = statement0_fRows;
                                    __op27InputRows++;
                                    __op27OutputRows++;
                                    statement0.Add(new Statement0Row0(r.Payload));
                                    __op28OutputRows += 1;
                                }
                            }
                            finally
                            {
                                __op27Scope.AddInputRows(__op27InputRows);
                                __op27Scope.AddOutputRows(__op27OutputRows);
                                __op27Scope.Dispose();
                            }
                        }
                    }
                }
                finally
                {
                    __op24Scope.AddInputRows(__op24InputRows);
                    __op24Scope.AddOutputRows(__op24OutputRows);
                    __op24Scope.Dispose();
                }

                if (__op28OutputRows > 0L)
                    profileRecorder?.AddOperatorOutputRows(__op28Handle, __op28OutputRows);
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
                var __op30Handle = profileRecorder?.GetOperatorHandle("op30", "CreateTable") ?? OperatorProfileHandle.None;
                var __op31Handle = profileRecorder?.GetOperatorHandle("op31", "CreateAggregateContext") ?? OperatorProfileHandle.None;
                var __op32Handle = profileRecorder?.GetOperatorHandle("op32", "ForEach") ?? OperatorProfileHandle.None;
                var __op33Handle = profileRecorder?.GetOperatorHandle("op33", "EnsureAggregateGroup") ?? OperatorProfileHandle.None;
                var __op34Handle = profileRecorder?.GetOperatorHandle("op34", "TypedAggregateSet") ?? OperatorProfileHandle.None;
                var __op35Handle = profileRecorder?.GetOperatorHandle("op35", "EnsureCapacity") ?? OperatorProfileHandle.None;
                var __op36Handle = profileRecorder?.GetOperatorHandle("op36", "ForEach") ?? OperatorProfileHandle.None;
                var __op37Handle = profileRecorder?.GetOperatorHandle("op37", "AppendRow") ?? OperatorProfileHandle.None;
                long __op34OutputRows = 0L;
                long __op37OutputRows = 0L;
                var __op30Scope = profileRecorder?.BeginOperatorValue(__op30Handle) ?? OperatorProfileValueScope.None;
                var statement1 = new List<Statement1Row0>();
                __op30Scope.Dispose();
                var __op31Scope = profileRecorder?.BeginOperatorValue(__op31Handle) ?? OperatorProfileValueScope.None;
                var statement1GroupsToFinalize = new List<Statement1AggregateGroup>();
                Statement1AggregateGroup statement1Group = new Statement1AggregateGroup();
                statement1GroupsToFinalize.Add(statement1Group);
                __op31Scope.Dispose();
                long __op32InputRows = 0L;
                long __op32OutputRows = 0L;
                var __op32Scope = profileRecorder?.BeginOperatorValue(__op32Handle) ?? OperatorProfileValueScope.None;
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
                        __op32InputRows++;
                        __op32OutputRows++;
                        var __op33Scope = profileRecorder?.BeginOperatorValue(__op33Handle) ?? OperatorProfileValueScope.None;
                        if (statement1Group == null)
                        {
                            statement1Group = new Statement1AggregateGroup();
                            statement1GroupsToFinalize.Add(statement1Group);
                        }

                        __op33Scope.Dispose();
                        statement1Group.__agg0.Count = checked(statement1Group.__agg0.Count + 1L);
                        __op34OutputRows += 1;
                    }
                }
                finally
                {
                    __op32Scope.AddInputRows(__op32InputRows);
                    __op32Scope.AddOutputRows(__op32OutputRows);
                    __op32Scope.Dispose();
                }

                var __op35Scope = profileRecorder?.BeginOperatorValue(__op35Handle) ?? OperatorProfileValueScope.None;
                try
                {
                    statement1.EnsureCapacity(statement1GroupsToFinalize.Count);
                }
                finally
                {
                    __op35Scope.Dispose();
                }

                long __op36InputRows = 0L;
                long __op36OutputRows = 0L;
                var __op36Scope = profileRecorder?.BeginOperatorValue(__op36Handle) ?? OperatorProfileValueScope.None;
                try
                {
                    foreach (var statement1FinalGroup in statement1GroupsToFinalize)
                    {
                        token.ThrowIfCancellationRequested();
                        __op36InputRows++;
                        __op36OutputRows++;
                        statement1.Add(new Statement1Row0(statement1FinalGroup.__agg0.Count));
                        __op37OutputRows += 1;
                    }
                }
                finally
                {
                    __op36Scope.AddInputRows(__op36InputRows);
                    __op36Scope.AddOutputRows(__op36OutputRows);
                    __op36Scope.Dispose();
                }

                if (__op34OutputRows > 0L)
                    profileRecorder?.AddOperatorOutputRows(__op34Handle, __op34OutputRows);
                if (__op37OutputRows > 0L)
                    profileRecorder?.AddOperatorOutputRows(__op37Handle, __op37OutputRows);
                return statement1;
            }
            catch (Exception __profileException)when (profileRecorder != null && profileRecorder.RecordActiveOperatorException(__profileException, __profileScopeDepth))
            {
                profileRecorder.DisposeActiveOperatorScopes(__profileScopeDepth);
                throw;
            }
        }

        private sealed class Statement0Row0
        {
            public byte[] r_Payload { get; }

            public Statement0Row0(byte[] __value0)
            {
                r_Payload = __value0;
            }
        }

        private sealed class Statement1AggregateGroup
        {
            public Musoq.Plugins.CountAllAggregateKernel.State __agg0;
            public Statement1AggregateGroup()
            {
                Musoq.Plugins.CountAllAggregateKernel.Reset(ref this.__agg0);
            }

            public void MergeFrom(Statement1AggregateGroup source)
            {
                Musoq.Plugins.CountAllAggregateKernel.Merge(ref this.__agg0, in source.__agg0);
            }
        }

        private sealed class Statement1Row0
        {
            public long rf_Count___ { get; }

            public Statement1Row0(long __value0)
            {
                rf_Count___ = __value0;
            }
        }

        private sealed class ResultRow0 : Row
        {
            public long Frames { get; }

            public ResultRow0(long __value0)
            {
                Frames = __value0;
            }

            public override int Count => 1;

            public override void VisitColumns<TVisitor>(ref TVisitor visitor)
            {
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(0, this.Frames, ref visitor);
            }

            public override T GetValue<T>(int columnIndex) => columnIndex switch
            {
                0 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, long>(this.Frames),
                _ => throw new ArgumentOutOfRangeException(nameof(columnIndex))};
        }

        private sealed class CteRowResults
        {
            public List<Statement0Row0> Slot0;
            public List<Statement1Row0> Slot1;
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
    /// Generated interpreter for binary schema 'Sensor'.
    /// </summary>
    [global::System.Text.Json.Serialization.JsonConverter(typeof(global::Musoq.Plugins.JsonPayloadConverterFactory))]
    public sealed class Sensor : BytesInterpreterBase<Sensor>, IBytesInterpreterStatus<Sensor>, IParserCompletionLayoutSource, global::Musoq.Plugins.IJsonPayload
    {
        public byte Flags { get; set; }
        public short Channel { get; set; }
        public int Magnitude { get; set; }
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
                if (base.PrepareByteInputStatus(data, 4)is { } __musoqReadFailure3)
                {
                    return global::Musoq.Schema.Interpreters.ParseAttempt<Sensor>.Failed(__parsedValue, __musoqReadFailure3);
                }

                var _field9_Magnitude = global::System.Buffers.Binary.BinaryPrimitives.ReadInt32LittleEndian(base.TakePreparedBytes(data, 4));
                __parsedValue.Magnitude = _field9_Magnitude;
                base.RecordParsedFieldSlot(2);
                SetCurrentField("Size");
                if (base.PrepareByteInputStatus(data, 1)is { } __musoqReadFailure4)
                {
                    return global::Musoq.Schema.Interpreters.ParseAttempt<Sensor>.Failed(__parsedValue, __musoqReadFailure4);
                }

                var _field4_Size = base.TakePreparedBytes(data, 1)[0];
                __parsedValue.Size = _field4_Size;
                base.RecordParsedFieldSlot(3);
                SetCurrentField("Info");
                var __musoqReadResult6 = base.ResolveSizeValueStatus<byte>((byte?)(_field4_Size), ParseErrorCode.InvalidSize);
                if (!__musoqReadResult6.Succeeded)
                {
                    return global::Musoq.Schema.Interpreters.ParseAttempt<Sensor>.Failed(__parsedValue, __musoqReadResult6.Failure!);
                }

                var __musoqReadSize5 = __musoqReadResult6.Value!;
                if (base.PrepareByteArrayStatus(data, __musoqReadSize5)is { } __musoqReadFailure7)
                {
                    return global::Musoq.Schema.Interpreters.ParseAttempt<Sensor>.Failed(__parsedValue, __musoqReadFailure7);
                }

                var _field4_Info = base.ReadPreparedByteArray(data, __musoqReadSize5);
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
