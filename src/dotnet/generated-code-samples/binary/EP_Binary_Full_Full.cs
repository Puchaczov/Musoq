// === Parsed Query ===
/*
binary Sensor { Flags: byte, Channel: short be, Magnitude: int le, Size: byte, Info: byte[Size] }; binary Frame { Samples: Sensor repeat until eof }; select r.Id as Id, x.Channel as Channel, x.Magnitude as Magnitude, x.Flags as Flags, x.Size as Size, x.Info as Info from perf.rows() r cross apply Interpret<Frame>(r.Payload) f cross apply f.Samples x
*/

// === Logical Plan ===
/*
MultiStatement
  Project [r.Id as r.Id, r.Payload as r.Payload, f.Samples as f.Samples]
    Apply [Cross]
      SchemaScan [#perf.rows() as r]
      InterpretSource [#Frame(r.Payload) as f]
  Project [rf.r.Id as r.Id, rf.r.Payload as r.Payload, rf.f.Samples as f.Samples, x.Flags as x.Flags, x.Channel as x.Channel, x.Magnitude as x.Magnitude, x.Size as x.Size, x.Info as x.Info]
    Apply [Cross]
      CteRef [rf as rf]
      PropertySource [rf.f.Samples as x] [apply: Cross] [type: Object[]]
  Project [r.Id as Id, x.Channel as Channel, x.Magnitude as Magnitude, x.Flags as Flags, x.Size as Size, x.Info as Info]
    CteRef [rfx as rfx]
*/

// === Physical Plan ===
/*
PhysicalMultiStatement
  PhysicalProject [r.Id as r.Id, f.Samples as f.Samples]
    PhysicalNestedLoopApply [Cross]
      PhysicalSchemaScan [#perf.rows() as r]
      PhysicalInterpretSource [#Frame(r.Payload) as f] [reusable scalar reader] [owned binary batch] [byte fields: Samples=Value]
  PhysicalProject [rf.r.Id as r.Id, x.Flags as x.Flags, x.Channel as x.Channel, x.Magnitude as x.Magnitude, x.Size as x.Size, x.Info as x.Info]
    PhysicalNestedLoopApply [Cross]
      PhysicalCteRef [rf as rf]
      PhysicalPropertySource [rf.f.Samples as x] [apply: Cross] [type: Object[]]
  PhysicalProject [r.Id as Id, x.Channel as Channel, x.Magnitude as Magnitude, x.Flags as Flags, x.Size as Size, x.Info as Info]
    PhysicalCteRef [rfx as rfx]
*/

// === Execution Plan ===
/*
ExecutionPlan [compiled]
  Shapes
    SourceEntity [r: PerformanceRow]
      Id: int <- property Id
      Payload: byte[] <- property Payload
    SourceEntity [f: object]
      Samples: object[] <- property Samples
    Generated [Statement0Row0]
      r.Id: int <- field r_Id
      f.Samples: object[] <- field f_Samples
    TableRow [rf]
      r.Id: int <- field r_Id
      f.Samples: object[] <- field f_Samples
    SourceEntity [x: object]
      Flags: byte <- property Flags
      Channel: short <- property Channel
      Magnitude: int <- property Magnitude
      Size: byte <- property Size
      Info: byte[] <- property Info
    Generated [ResultRow0]
      Id: int <- field Id
      Channel: short <- field Channel
      Magnitude: int <- field Magnitude
      Flags: byte <- field Flags
      Size: byte <- field Size
      Info: byte[] <- field Info

  Body
    PhaseBoundary [Begin]
    PhaseBoundary [From]
    SourceScan [r: PerformanceRow] -> statement0_rRows
    Let [statement0_fRowsReaderBuffer: object = NULL]
    CreateTable [statement0: Statement0Row0]
    ChunkedForEach [r in statement0_rRows]
      Let [rId: int = r.Id]
      InterpretSource [Frame.Interpret(r.Payload) -> statement0_fRows]
      Assign [statement0_fRowsReaderBuffer = statement0_fRows]
      ScalarForEach [f in statement0_fRows]
        AppendRow [statement0 <- Statement0Row0(r.Id: rId, f.Samples: f.Samples)]
    StoreTable [statement0 -> _cteRowResults.Slot0: List<Statement0Row0>]
    PhaseBoundary [Select]
    PhaseBoundary [Begin:cte1]
    BeginResult [result: ResultRow0 from ResultRow0]
    ForEach [rf in _cteRowResults.Slot0]
      Let [rfrId: int = rf.r.Id]
      EnumerableSource [rf.f.Samples -> xRows]
      ChunkedForEach [x in xRows]
        EmitRow [result <- ResultRow0(Id: rfrId, Channel: x.Channel, Magnitude: x.Magnitude, Flags: x.Flags, Size: x.Size, Info: x.Info)]
    PhaseBoundary [End:cte1]
    CompleteResult [result: ResultRow0 <- ResultRow0]
*/

// === Generated C# ===

// === SyntaxTree:  ===
namespace Sample_EP_Binary_Full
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
        private static readonly IReadOnlyCollection<ISchemaColumn> __schemaColumns_compiled_r_0 = Array.AsReadOnly(new ISchemaColumn[] { new Column("Id", typeof(int), 0), new Column("Payload", typeof(byte[]), 1) });
        private static readonly Column[] __columns_compiled_statement0_1 = new Column[]
        {
            new Column("r.Id", typeof(int), 0),
            new Column("f.Samples", typeof(Musoq.Generated.Interpreters.Sensor[]), 1)
        };
        private static readonly Column[] __columns_compiled_result_2 = new Column[]
        {
            new Column("Id", typeof(int), 0),
            new Column("Channel", typeof(short), 1),
            new Column("Magnitude", typeof(int), 2),
            new Column("Flags", typeof(byte), 3),
            new Column("Size", typeof(byte), 4),
            new Column("Info", typeof(byte[]), 5)
        };
        public ISchemaProvider Provider { get; set; }
        public IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> SourceRuntimeSettingsBySourceContextId { get; set; }
        public IReadOnlyDictionary<string, IReadOnlyList<SourceRuntimeSettingDescription>> SourceRuntimeSettingDescriptionsBySourceContextId { get; set; }
        public IReadOnlyDictionary<string, SourceExecutionPlan> SourceExecutionPlans { get; set; }
        public ILogger Logger { get; set; }
        public TypedParameterSnapshot TypedParameters { get; set; } = TypedParameterSnapshot.Empty;
        public IReadOnlyList<ScriptParameterDefinition> ParameterDefinitions { get; } = Array.Empty<ScriptParameterDefinition>();
        public IReadOnlyList<ScriptParameterContract> ParameterContracts { get; } = Array.Empty<ScriptParameterContract>();
        public ResultColumns ResultColumns { get; } = new ResultColumns(__columns_compiled_result_2);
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

                        Statement0Row0 rf = __storedTable0Rows[__storedTable0Index];
                        int rfrId = rf.r_Id;
                        var xRows = new global::Musoq.Runtime.Helpers.RecordApplyRows<Musoq.Generated.Interpreters.Sensor>(rf.f_Samples);
                        foreach (var xChunk in xRows)
                        {
                            for (int xIndex = 0, xIndexCount = xChunk.Count; xIndex < xIndexCount; ++xIndex)
                            {
                                if ((xIndex & 1023) == 0)
                                {
                                    token.ThrowIfCancellationRequested();
                                }

                                var x = xChunk[xIndex];
                                yield return new ResultRow0(rfrId, x.Channel, x.Magnitude, x.Flags, x.Size, x.Info);
                            }
                        }
                    }
                }
                finally
                {
                    OnPhaseChanged("compiled:cte1", QueryPhase.End);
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
                var __op28Handle = profileRecorder?.GetOperatorHandle("op28", "PhaseBoundary") ?? OperatorProfileHandle.None;
                var __op29Handle = profileRecorder?.GetOperatorHandle("op29", "PhaseBoundary") ?? OperatorProfileHandle.None;
                var __op40Handle = profileRecorder?.GetOperatorHandle("op40", "PhaseBoundary") ?? OperatorProfileHandle.None;
                var __op41Handle = profileRecorder?.GetOperatorHandle("op41", "PhaseBoundary") ?? OperatorProfileHandle.None;
                var __op43Handle = profileRecorder?.GetOperatorHandle("op43", "ForEach") ?? OperatorProfileHandle.None;
                var __op45Handle = profileRecorder?.GetOperatorHandle("op45", "EnumerableSource") ?? OperatorProfileHandle.None;
                var __op46Handle = profileRecorder?.GetOperatorHandle("op46", "ChunkedForEach") ?? OperatorProfileHandle.None;
                var __op47Handle = profileRecorder?.GetOperatorHandle("op47", "EmitRow") ?? OperatorProfileHandle.None;
                var __op48Handle = profileRecorder?.GetOperatorHandle("op48", "PhaseBoundary") ?? OperatorProfileHandle.None;
                long __op47OutputRows = 0L;
                try
                {
                    var __op28Scope = profileRecorder?.BeginOperatorValue(__op28Handle) ?? OperatorProfileValueScope.None;
                    OnPhaseChanged("compiled", QueryPhase.Begin);
                    __op28Scope.Dispose();
                    var __op29Scope = profileRecorder?.BeginOperatorValue(__op29Handle) ?? OperatorProfileValueScope.None;
                    OnPhaseChanged("compiled", QueryPhase.From);
                    __op29Scope.Dispose();
                    _cteRowResults.Slot0 = BuildCte0(provider, sourceRuntimeSettingsBySourceContextId, sourceExecutionPlans, logger, token, __musoqProgressContext, OnDataSourceProgress, OnQueryProgress, OnPhaseChanged, profileRecorder, _cteRowResults);
                    var __op40Scope = profileRecorder?.BeginOperatorValue(__op40Handle) ?? OperatorProfileValueScope.None;
                    OnPhaseChanged("compiled", QueryPhase.Select);
                    __op40Scope.Dispose();
                    var __op41Scope = profileRecorder?.BeginOperatorValue(__op41Handle) ?? OperatorProfileValueScope.None;
                    OnPhaseChanged("compiled:cte1", QueryPhase.Begin);
                    __op41Scope.Dispose();
                    try
                    {
                        long __op43InputRows = 0L;
                        long __op43OutputRows = 0L;
                        var __op43Scope = profileRecorder?.BeginOperatorValue(__op43Handle) ?? OperatorProfileValueScope.None;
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
                                __op43InputRows++;
                                __op43OutputRows++;
                                int rfrId = rf.r_Id;
                                var __op45Scope = profileRecorder?.BeginOperatorValue(__op45Handle) ?? OperatorProfileValueScope.None;
                                var xRows = new global::Musoq.Runtime.Helpers.RecordApplyRows<Musoq.Generated.Interpreters.Sensor>(rf.f_Samples);
                                __op45Scope.Dispose();
                                long __op46InputRows = 0L;
                                long __op46OutputRows = 0L;
                                var __op46Scope = profileRecorder?.BeginOperatorValue(__op46Handle) ?? OperatorProfileValueScope.None;
                                try
                                {
                                    foreach (var xChunk in xRows)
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
                                            __op47OutputRows += 1;
                                            yield return new ResultRow0(rfrId, x.Channel, x.Magnitude, x.Flags, x.Size, x.Info);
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
                            __op43Scope.AddInputRows(__op43InputRows);
                            __op43Scope.AddOutputRows(__op43OutputRows);
                            __op43Scope.Dispose();
                        }
                    }
                    finally
                    {
                        var __op48Scope = profileRecorder?.BeginOperatorValue(__op48Handle) ?? OperatorProfileValueScope.None;
                        OnPhaseChanged("compiled:cte1", QueryPhase.End);
                        __op48Scope.Dispose();
                    }
                }
                finally
                {
                    if (__op47OutputRows > 0L)
                        profileRecorder?.AddOperatorOutputRows(__op47Handle, __op47OutputRows);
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
                            int rId = r.Id;
                            var _interpreter_Frame = (statement0_fRowsReaderBuffer ?? new Musoq.Generated.Interpreters.__MusoqBatchReader0.Frame());
                            var statement0_fRows = _interpreter_Frame.Interpret(r.Payload);
                            statement0_fRowsReaderBuffer = statement0_fRows;
                            if (statement0_fRows != null)
                            {
                                token.ThrowIfCancellationRequested();
                                var f = statement0_fRows;
                                statement0.Add(new Statement0Row0(rId, f.Samples));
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
                            int rId = r.Id;
                            var _interpreter_Frame = (statement0_fRowsReaderBuffer ?? new Musoq.Generated.Interpreters.__MusoqBatchReader0.Frame());
                            var statement0_fRows = _interpreter_Frame.Interpret(r.Payload);
                            statement0_fRowsReaderBuffer = statement0_fRows;
                            if (statement0_fRows != null)
                            {
                                token.ThrowIfCancellationRequested();
                                var f = statement0_fRows;
                                statement0.Add(new Statement0Row0(rId, f.Samples));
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
                    int rId = r.Id;
                    var _interpreter_Frame = (statement0_fRowsReaderBuffer ?? new Musoq.Generated.Interpreters.__MusoqBatchReader0.Frame());
                    var statement0_fRows = _interpreter_Frame.Interpret(r.Payload);
                    statement0_fRowsReaderBuffer = statement0_fRows;
                    if (statement0_fRows != null)
                    {
                        token.ThrowIfCancellationRequested();
                        var f = statement0_fRows;
                        statement0.Add(new Statement0Row0(rId, f.Samples));
                    }
                }
            }

            return statement0;
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        private static List<Statement0Row0> BuildCte0(Musoq.Schema.ISchemaProvider provider, IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> sourceRuntimeSettingsBySourceContextId, IReadOnlyDictionary<string, SourceExecutionPlan> sourceExecutionPlans, Microsoft.Extensions.Logging.ILogger logger, CancellationToken token, QueryRunContext? __musoqProgressContext, Musoq.Schema.DataSourceEventHandler OnDataSourceProgress, Musoq.Runtime.QueryProgressEventHandler OnQueryProgress, Action<string, QueryPhase> OnPhaseChanged, Musoq.Runtime.Diagnostics.QueryProfileRecorder profileRecorder, CteRowResults _cteRowResults)
        {
            var __profileScopeDepth = profileRecorder?.GetCurrentOperatorScopeDepth() ?? 0;
            try
            {
                var __op30Handle = profileRecorder?.GetOperatorHandle("op30", "SourceScan") ?? OperatorProfileHandle.None;
                var __op32Handle = profileRecorder?.GetOperatorHandle("op32", "CreateTable") ?? OperatorProfileHandle.None;
                var __op33Handle = profileRecorder?.GetOperatorHandle("op33", "ChunkedForEach") ?? OperatorProfileHandle.None;
                var __op35Handle = profileRecorder?.GetOperatorHandle("op35", "InterpretSource") ?? OperatorProfileHandle.None;
                var __op37Handle = profileRecorder?.GetOperatorHandle("op37", "ScalarForEach") ?? OperatorProfileHandle.None;
                var __op38Handle = profileRecorder?.GetOperatorHandle("op38", "AppendRow") ?? OperatorProfileHandle.None;
                long __op38OutputRows = 0L;
                var __op30Scope = profileRecorder?.BeginOperatorValue(__op30Handle) ?? OperatorProfileValueScope.None;
                var __statement0_rSchema = provider.GetSchema("#perf");
                var statement0_rRowsProfile = profileRecorder?.CreateSourceRecorder("r");
                var statement0_rRowsSource = SourceInvocation<Musoq.Benchmarks.Scenarios.PerformanceRow>.Open(__statement0_rSchema, "rows", new SourceExecutionContext("r:1", sourceExecutionPlans["r:1"], token, __schemaColumns_compiled_r_0, sourceRuntimeSettingsBySourceContextId["r:1"], logger, OnDataSourceProgress, statement0_rRowsProfile == null ? SourceDiagnostics.None : statement0_rRowsProfile.CreateDiagnostics()) { WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["r:1"].Identity) }, global::Musoq.Schema.SourceArguments.Empty);
                var statement0_rRows = statement0_rRowsProfile == null ? __musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Benchmarks.Scenarios.PerformanceRow>(statement0_rRowsSource.Chunks, __musoqProgressContext, "r:1") : statement0_rRowsSource.Chunks : ProfiledChunkedEnumerable<Musoq.Benchmarks.Scenarios.PerformanceRow>.Create(__musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Benchmarks.Scenarios.PerformanceRow>(statement0_rRowsSource.Chunks, __musoqProgressContext, "r:1") : statement0_rRowsSource.Chunks, statement0_rRowsProfile);
                __op30Scope.Dispose();
                Musoq.Generated.Interpreters.__MusoqBatchReader0.Frame statement0_fRowsReaderBuffer = null;
                var __op32Scope = profileRecorder?.BeginOperatorValue(__op32Handle) ?? OperatorProfileValueScope.None;
                var statement0 = new List<Statement0Row0>();
                __op32Scope.Dispose();
                long __op33InputRows = 0L;
                long __op33OutputRows = 0L;
                var __op33Scope = profileRecorder?.BeginOperatorValue(__op33Handle) ?? OperatorProfileValueScope.None;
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
                                    __op33InputRows++;
                                    __op33OutputRows++;
                                    int rId = r.Id;
                                    var __op35Scope = profileRecorder?.BeginOperatorValue(__op35Handle) ?? OperatorProfileValueScope.None;
                                    var _interpreter_Frame = (statement0_fRowsReaderBuffer ?? new Musoq.Generated.Interpreters.__MusoqBatchReader0.Frame());
                                    var statement0_fRows = _interpreter_Frame.Interpret(r.Payload);
                                    __op35Scope.Dispose();
                                    statement0_fRowsReaderBuffer = statement0_fRows;
                                    long __op37InputRows = 0L;
                                    long __op37OutputRows = 0L;
                                    var __op37Scope = profileRecorder?.BeginOperatorValue(__op37Handle) ?? OperatorProfileValueScope.None;
                                    try
                                    {
                                        if (statement0_fRows != null)
                                        {
                                            token.ThrowIfCancellationRequested();
                                            var f = statement0_fRows;
                                            __op37InputRows++;
                                            __op37OutputRows++;
                                            statement0.Add(new Statement0Row0(rId, f.Samples));
                                            __op38OutputRows += 1;
                                        }
                                    }
                                    finally
                                    {
                                        __op37Scope.AddInputRows(__op37InputRows);
                                        __op37Scope.AddOutputRows(__op37OutputRows);
                                        __op37Scope.Dispose();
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
                                    __op33InputRows++;
                                    __op33OutputRows++;
                                    int rId = r.Id;
                                    var __op35Scope = profileRecorder?.BeginOperatorValue(__op35Handle) ?? OperatorProfileValueScope.None;
                                    var _interpreter_Frame = (statement0_fRowsReaderBuffer ?? new Musoq.Generated.Interpreters.__MusoqBatchReader0.Frame());
                                    var statement0_fRows = _interpreter_Frame.Interpret(r.Payload);
                                    __op35Scope.Dispose();
                                    statement0_fRowsReaderBuffer = statement0_fRows;
                                    long __op37InputRows = 0L;
                                    long __op37OutputRows = 0L;
                                    var __op37Scope = profileRecorder?.BeginOperatorValue(__op37Handle) ?? OperatorProfileValueScope.None;
                                    try
                                    {
                                        if (statement0_fRows != null)
                                        {
                                            token.ThrowIfCancellationRequested();
                                            var f = statement0_fRows;
                                            __op37InputRows++;
                                            __op37OutputRows++;
                                            statement0.Add(new Statement0Row0(rId, f.Samples));
                                            __op38OutputRows += 1;
                                        }
                                    }
                                    finally
                                    {
                                        __op37Scope.AddInputRows(__op37InputRows);
                                        __op37Scope.AddOutputRows(__op37OutputRows);
                                        __op37Scope.Dispose();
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
                            __op33InputRows++;
                            __op33OutputRows++;
                            int rId = r.Id;
                            var __op35Scope = profileRecorder?.BeginOperatorValue(__op35Handle) ?? OperatorProfileValueScope.None;
                            var _interpreter_Frame = (statement0_fRowsReaderBuffer ?? new Musoq.Generated.Interpreters.__MusoqBatchReader0.Frame());
                            var statement0_fRows = _interpreter_Frame.Interpret(r.Payload);
                            __op35Scope.Dispose();
                            statement0_fRowsReaderBuffer = statement0_fRows;
                            long __op37InputRows = 0L;
                            long __op37OutputRows = 0L;
                            var __op37Scope = profileRecorder?.BeginOperatorValue(__op37Handle) ?? OperatorProfileValueScope.None;
                            try
                            {
                                if (statement0_fRows != null)
                                {
                                    token.ThrowIfCancellationRequested();
                                    var f = statement0_fRows;
                                    __op37InputRows++;
                                    __op37OutputRows++;
                                    statement0.Add(new Statement0Row0(rId, f.Samples));
                                    __op38OutputRows += 1;
                                }
                            }
                            finally
                            {
                                __op37Scope.AddInputRows(__op37InputRows);
                                __op37Scope.AddOutputRows(__op37OutputRows);
                                __op37Scope.Dispose();
                            }
                        }
                    }
                }
                finally
                {
                    __op33Scope.AddInputRows(__op33InputRows);
                    __op33Scope.AddOutputRows(__op33OutputRows);
                    __op33Scope.Dispose();
                }

                if (__op38OutputRows > 0L)
                    profileRecorder?.AddOperatorOutputRows(__op38Handle, __op38OutputRows);
                return statement0;
            }
            catch (Exception __profileException)when (profileRecorder != null && profileRecorder.RecordActiveOperatorException(__profileException, __profileScopeDepth))
            {
                profileRecorder.DisposeActiveOperatorScopes(__profileScopeDepth);
                throw;
            }
        }

        private sealed class Statement0Row0
        {
            public int r_Id { get; }
            public Musoq.Generated.Interpreters.Sensor[] f_Samples { get; }

            public Statement0Row0(int __value0, Musoq.Generated.Interpreters.Sensor[] __value1)
            {
                r_Id = __value0;
                f_Samples = __value1;
            }
        }

        private sealed class ResultRow0 : Row
        {
            public int Id { get; }
            public short Channel { get; }
            public int Magnitude { get; }
            public byte Flags { get; }
            public byte Size { get; }
            public byte[] Info { get; }

            public ResultRow0(int __value0, short __value1, int __value2, byte __value3, byte __value4, byte[] __value5)
            {
                Id = __value0;
                Channel = __value1;
                Magnitude = __value2;
                Flags = __value3;
                Size = __value4;
                Info = __value5;
            }

            public override int Count => 6;

            public override void VisitColumns<TVisitor>(ref TVisitor visitor)
            {
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(0, this.Id, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(1, this.Channel, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(2, this.Magnitude, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(3, this.Flags, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(4, this.Size, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(5, this.Info, ref visitor);
            }

            public override T GetValue<T>(int columnIndex) => columnIndex switch
            {
                0 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.Id),
                1 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, short>(this.Channel),
                2 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.Magnitude),
                3 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, byte>(this.Flags),
                4 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, byte>(this.Size),
                5 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, byte[]>(this.Info),
                _ => throw new ArgumentOutOfRangeException(nameof(columnIndex))};
        }

        private sealed class CteRowResults
        {
            public List<Statement0Row0> Slot0;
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
                        var __remaining = data.Slice(offset);
                        var __records = new global::Musoq.Generated.Interpreters.Sensor[__recordCount];
                        for (var __index = 0; __index < __recordCount; __index++)
                        {
                            var __item = new global::Musoq.Generated.Interpreters.Sensor();
                            var __tail = __remaining[7];
                            __item.Flags = __remaining.Slice(0, 1)[0];
                            __item.Channel = global::System.Buffers.Binary.BinaryPrimitives.ReadInt16BigEndian(__remaining.Slice(1, 2));
                            __item.Magnitude = global::System.Buffers.Binary.BinaryPrimitives.ReadInt32LittleEndian(__remaining.Slice(3, 4));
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
