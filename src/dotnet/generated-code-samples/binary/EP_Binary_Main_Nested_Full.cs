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
  PhysicalProject [AggRef(rfx.Sum(rfx.ToInt64(x.Magnitude.Delta))) as rfx.Sum(rfx.ToInt64(x.Magnitude.Delta)), AggRef(rfx.Count(*)) as rfx.Count(*)]
    PhysicalSingleKeyAggregate [key: 1 (Int16)] [aggs: Sum(ToInt64(Delta)), Count(*)]
      PhysicalNestedLoopApply [Cross]
        PhysicalSchemaScan [#perf.rows() as r]
        PhysicalInterpretSource [#Frame(r.Payload) as x] [reusable scalar reader] [binary batch reduction: Magnitude] [byte fields: Samples=Value]
  PhysicalProject [rfx.Count(*) as SamplesRead, rfx.Sum(rfx.ToInt64(x.Magnitude.Delta)) as Total]
    PhysicalCteRef [rfxScore as rfxScore]
*/

// === Execution Plan ===
/*
ExecutionPlan [compiled]
  Shapes
    SourceEntity [r: PerformanceRow]
      Payload: byte[] <- property Payload
    SourceEntity [x: object]
      Flags: byte <- property Flags
      Channel: short <- property Channel
      Magnitude: object <- property Magnitude
      Size: byte <- property Size
      Info: byte[] <- property Info
    AggregateGroup [ResultAggregateGroup; keys: 0; typed aggs: 2]
    Generated [ResultRow0]
      SamplesRead: long <- field SamplesRead
      Total: long? <- field Total

  Body
    PhaseBoundary [Begin]
    PhaseBoundary [From]
    SourceScan [r: PerformanceRow] -> rRows
    Let [xRowsReaderBuffer: object = NULL]
    CreateAggregateLibrary [libraryBase0: LibraryBase]
    BeginResult [result: ResultRow0 from ResultRow0]
    CreateAggregateContext [rootGroup, group, groupsToFinalize; typed: ResultAggregateGroup]
    ChunkedForEach [r in rRows]
      InterpretSource [Frame.Interpret(r.Payload) -> xRows]
      Assign [xRowsReaderBuffer = xRows]
      ScalarForEach [x in xRows.__MusoqBatchRows]
        EnsureAggregateGroup [group; typed: ResultAggregateGroup]
        Let [magnitude_Delta: int = x.Magnitude.Delta]
        Let [toInt64: long? = ToInt64(magnitude_Delta)]
        TypedAggregateSet [Set(group.__agg0, toInt64)]
        TypedAggregateSet [Set(group.__agg1)]
    EnsureShapeCapacity [result <- groupsToFinalize.Count]
    PhaseBoundary [Select]
    ForEach [finalGroup in groupsToFinalize]
      EmitRow [result <- ResultRow0(SamplesRead: rfx.Count(*), Total: rfx.Sum(rfx.ToInt64(x.Magnitude.Delta)))]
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
        private static readonly Column[] __columns_compiled_result_1 = new Column[]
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
        public ResultColumns ResultColumns { get; } = new ResultColumns(__columns_compiled_result_1);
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
                ScriptParameterBinder.ValidateNoParameters(queryContext.TypedParameters);
                OnPhaseChanged("compiled", QueryPhase.Begin);
                OnPhaseChanged("compiled", QueryPhase.From);
                var __rSchema = provider.GetSchema("#perf");
                var rRowsSource = SourceInvocation<Musoq.Benchmarks.Scenarios.PerformanceRow>.Open(__rSchema, "rows", new SourceExecutionContext("r:1", sourceExecutionPlans["r:1"], token, __schemaColumns_compiled_r_0, sourceRuntimeSettingsBySourceContextId["r:1"], logger, OnDataSourceProgress) { WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["r:1"].Identity) }, global::Musoq.Schema.SourceArguments.Empty);
                var rRows = __musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Benchmarks.Scenarios.PerformanceRow>(rRowsSource.Chunks, __musoqProgressContext, "r:1") : rRowsSource.Chunks;
                Musoq.Generated.Interpreters.__MusoqBatchReader0.Frame xRowsReaderBuffer = null;
                var libraryBase0 = new Musoq.Plugins.LibraryBase();
                var groupsToFinalize = new List<ResultAggregateGroup>();
                ResultAggregateGroup group = new ResultAggregateGroup();
                groupsToFinalize.Add(group);
                foreach (var rChunk in rRows)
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
                                var _interpreter_Frame = (xRowsReaderBuffer ?? new Musoq.Generated.Interpreters.__MusoqBatchReader0.Frame());
                                var xRows = _interpreter_Frame.Interpret(r.Payload);
                                xRowsReaderBuffer = xRows;
                                if (xRows != null)
                                {
                                    foreach (var x in xRows.__MusoqBatchRows)
                                    {
                                        token.ThrowIfCancellationRequested();
                                        if (group == null)
                                        {
                                            group = new ResultAggregateGroup();
                                            groupsToFinalize.Add(group);
                                        }

                                        int magnitude_Delta = ((Musoq.Generated.Interpreters.Reading)x.Magnitude).Delta;
                                        long? toInt64 = (long?)libraryBase0.ToInt64(magnitude_Delta);
                                        {
                                            var __agg0Input = (long?)toInt64;
                                            if (__agg0Input.HasValue)
                                            {
                                                var __agg0Current = __agg0Input.GetValueOrDefault();
                                                group.__agg0.Value = group.__agg0.HasValue ? checked(group.__agg0.Value + __agg0Current) : __agg0Current;
                                                group.__agg0.HasValue = true;
                                            }
                                        }

                                        group.__agg1.Count = checked(group.__agg1.Count + 1L);
                                    }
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
                                var _interpreter_Frame = (xRowsReaderBuffer ?? new Musoq.Generated.Interpreters.__MusoqBatchReader0.Frame());
                                var xRows = _interpreter_Frame.Interpret(r.Payload);
                                xRowsReaderBuffer = xRows;
                                if (xRows != null)
                                {
                                    foreach (var x in xRows.__MusoqBatchRows)
                                    {
                                        token.ThrowIfCancellationRequested();
                                        if (group == null)
                                        {
                                            group = new ResultAggregateGroup();
                                            groupsToFinalize.Add(group);
                                        }

                                        int magnitude_Delta = ((Musoq.Generated.Interpreters.Reading)x.Magnitude).Delta;
                                        long? toInt64 = (long?)libraryBase0.ToInt64(magnitude_Delta);
                                        {
                                            var __agg0Input = (long?)toInt64;
                                            if (__agg0Input.HasValue)
                                            {
                                                var __agg0Current = __agg0Input.GetValueOrDefault();
                                                group.__agg0.Value = group.__agg0.HasValue ? checked(group.__agg0.Value + __agg0Current) : __agg0Current;
                                                group.__agg0.HasValue = true;
                                            }
                                        }

                                        group.__agg1.Count = checked(group.__agg1.Count + 1L);
                                    }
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
                        var _interpreter_Frame = (xRowsReaderBuffer ?? new Musoq.Generated.Interpreters.__MusoqBatchReader0.Frame());
                        var xRows = _interpreter_Frame.Interpret(r.Payload);
                        xRowsReaderBuffer = xRows;
                        if (xRows != null)
                        {
                            foreach (var x in xRows.__MusoqBatchRows)
                            {
                                token.ThrowIfCancellationRequested();
                                if (group == null)
                                {
                                    group = new ResultAggregateGroup();
                                    groupsToFinalize.Add(group);
                                }

                                int magnitude_Delta = ((Musoq.Generated.Interpreters.Reading)x.Magnitude).Delta;
                                long? toInt64 = (long?)libraryBase0.ToInt64(magnitude_Delta);
                                {
                                    var __agg0Input = (long?)toInt64;
                                    if (__agg0Input.HasValue)
                                    {
                                        var __agg0Current = __agg0Input.GetValueOrDefault();
                                        group.__agg0.Value = group.__agg0.HasValue ? checked(group.__agg0.Value + __agg0Current) : __agg0Current;
                                        group.__agg0.HasValue = true;
                                    }
                                }

                                group.__agg1.Count = checked(group.__agg1.Count + 1L);
                            }
                        }
                    }
                }

                OnPhaseChanged("compiled", QueryPhase.Select);
                foreach (var finalGroup in groupsToFinalize)
                {
                    token.ThrowIfCancellationRequested();
                    yield return new ResultRow0(finalGroup.__agg1.Count, (finalGroup.__agg0.HasValue ? (long?)finalGroup.__agg0.Value : null));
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
                ScriptParameterBinder.ValidateNoParameters(queryContext.TypedParameters);
                var __op16Handle = profileRecorder?.GetOperatorHandle("op16", "PhaseBoundary") ?? OperatorProfileHandle.None;
                var __op17Handle = profileRecorder?.GetOperatorHandle("op17", "PhaseBoundary") ?? OperatorProfileHandle.None;
                var __op18Handle = profileRecorder?.GetOperatorHandle("op18", "SourceScan") ?? OperatorProfileHandle.None;
                var __op20Handle = profileRecorder?.GetOperatorHandle("op20", "CreateAggregateLibrary") ?? OperatorProfileHandle.None;
                var __op22Handle = profileRecorder?.GetOperatorHandle("op22", "CreateAggregateContext") ?? OperatorProfileHandle.None;
                var __op23Handle = profileRecorder?.GetOperatorHandle("op23", "ChunkedForEach") ?? OperatorProfileHandle.None;
                var __op24Handle = profileRecorder?.GetOperatorHandle("op24", "InterpretSource") ?? OperatorProfileHandle.None;
                var __op26Handle = profileRecorder?.GetOperatorHandle("op26", "ScalarForEach") ?? OperatorProfileHandle.None;
                var __op27Handle = profileRecorder?.GetOperatorHandle("op27", "EnsureAggregateGroup") ?? OperatorProfileHandle.None;
                var __op30Handle = profileRecorder?.GetOperatorHandle("op30", "TypedAggregateSet") ?? OperatorProfileHandle.None;
                var __op31Handle = profileRecorder?.GetOperatorHandle("op31", "TypedAggregateSet") ?? OperatorProfileHandle.None;
                var __op33Handle = profileRecorder?.GetOperatorHandle("op33", "PhaseBoundary") ?? OperatorProfileHandle.None;
                var __op34Handle = profileRecorder?.GetOperatorHandle("op34", "ForEach") ?? OperatorProfileHandle.None;
                var __op35Handle = profileRecorder?.GetOperatorHandle("op35", "EmitRow") ?? OperatorProfileHandle.None;
                long __op30OutputRows = 0L;
                long __op31OutputRows = 0L;
                long __op35OutputRows = 0L;
                try
                {
                    var __op16Scope = profileRecorder?.BeginOperatorValue(__op16Handle) ?? OperatorProfileValueScope.None;
                    OnPhaseChanged("compiled", QueryPhase.Begin);
                    __op16Scope.Dispose();
                    var __op17Scope = profileRecorder?.BeginOperatorValue(__op17Handle) ?? OperatorProfileValueScope.None;
                    OnPhaseChanged("compiled", QueryPhase.From);
                    __op17Scope.Dispose();
                    var __op18Scope = profileRecorder?.BeginOperatorValue(__op18Handle) ?? OperatorProfileValueScope.None;
                    var __rSchema = provider.GetSchema("#perf");
                    var rRowsProfile = profileRecorder?.CreateSourceRecorder("r");
                    var rRowsSource = SourceInvocation<Musoq.Benchmarks.Scenarios.PerformanceRow>.Open(__rSchema, "rows", new SourceExecutionContext("r:1", sourceExecutionPlans["r:1"], token, __schemaColumns_compiled_r_0, sourceRuntimeSettingsBySourceContextId["r:1"], logger, OnDataSourceProgress, rRowsProfile == null ? SourceDiagnostics.None : rRowsProfile.CreateDiagnostics()) { WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["r:1"].Identity) }, global::Musoq.Schema.SourceArguments.Empty);
                    var rRows = rRowsProfile == null ? __musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Benchmarks.Scenarios.PerformanceRow>(rRowsSource.Chunks, __musoqProgressContext, "r:1") : rRowsSource.Chunks : ProfiledChunkedEnumerable<Musoq.Benchmarks.Scenarios.PerformanceRow>.Create(__musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Benchmarks.Scenarios.PerformanceRow>(rRowsSource.Chunks, __musoqProgressContext, "r:1") : rRowsSource.Chunks, rRowsProfile);
                    __op18Scope.Dispose();
                    Musoq.Generated.Interpreters.__MusoqBatchReader0.Frame xRowsReaderBuffer = null;
                    var __op20Scope = profileRecorder?.BeginOperatorValue(__op20Handle) ?? OperatorProfileValueScope.None;
                    var libraryBase0 = new Musoq.Plugins.LibraryBase();
                    __op20Scope.Dispose();
                    var __op22Scope = profileRecorder?.BeginOperatorValue(__op22Handle) ?? OperatorProfileValueScope.None;
                    var groupsToFinalize = new List<ResultAggregateGroup>();
                    ResultAggregateGroup group = new ResultAggregateGroup();
                    groupsToFinalize.Add(group);
                    __op22Scope.Dispose();
                    long __op23InputRows = 0L;
                    long __op23OutputRows = 0L;
                    var __op23Scope = profileRecorder?.BeginOperatorValue(__op23Handle) ?? OperatorProfileValueScope.None;
                    try
                    {
                        foreach (var rChunk in rRows)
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
                                        __op23InputRows++;
                                        __op23OutputRows++;
                                        var __op24Scope = profileRecorder?.BeginOperatorValue(__op24Handle) ?? OperatorProfileValueScope.None;
                                        var _interpreter_Frame = (xRowsReaderBuffer ?? new Musoq.Generated.Interpreters.__MusoqBatchReader0.Frame());
                                        var xRows = _interpreter_Frame.Interpret(r.Payload);
                                        __op24Scope.Dispose();
                                        xRowsReaderBuffer = xRows;
                                        long __op26InputRows = 0L;
                                        long __op26OutputRows = 0L;
                                        var __op26Scope = profileRecorder?.BeginOperatorValue(__op26Handle) ?? OperatorProfileValueScope.None;
                                        try
                                        {
                                            if (xRows != null)
                                            {
                                                foreach (var x in xRows.__MusoqBatchRows)
                                                {
                                                    token.ThrowIfCancellationRequested();
                                                    __op26InputRows++;
                                                    __op26OutputRows++;
                                                    var __op27Scope = profileRecorder?.BeginOperatorValue(__op27Handle) ?? OperatorProfileValueScope.None;
                                                    if (group == null)
                                                    {
                                                        group = new ResultAggregateGroup();
                                                        groupsToFinalize.Add(group);
                                                    }

                                                    __op27Scope.Dispose();
                                                    int magnitude_Delta = ((Musoq.Generated.Interpreters.Reading)x.Magnitude).Delta;
                                                    long? toInt64 = (long?)libraryBase0.ToInt64(magnitude_Delta);
                                                    {
                                                        var __agg0Input = (long?)toInt64;
                                                        if (__agg0Input.HasValue)
                                                        {
                                                            var __agg0Current = __agg0Input.GetValueOrDefault();
                                                            group.__agg0.Value = group.__agg0.HasValue ? checked(group.__agg0.Value + __agg0Current) : __agg0Current;
                                                            group.__agg0.HasValue = true;
                                                        }
                                                    }

                                                    __op30OutputRows += 1;
                                                    group.__agg1.Count = checked(group.__agg1.Count + 1L);
                                                    __op31OutputRows += 1;
                                                }
                                            }
                                        }
                                        finally
                                        {
                                            __op26Scope.AddInputRows(__op26InputRows);
                                            __op26Scope.AddOutputRows(__op26OutputRows);
                                            __op26Scope.Dispose();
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
                                        __op23InputRows++;
                                        __op23OutputRows++;
                                        var __op24Scope = profileRecorder?.BeginOperatorValue(__op24Handle) ?? OperatorProfileValueScope.None;
                                        var _interpreter_Frame = (xRowsReaderBuffer ?? new Musoq.Generated.Interpreters.__MusoqBatchReader0.Frame());
                                        var xRows = _interpreter_Frame.Interpret(r.Payload);
                                        __op24Scope.Dispose();
                                        xRowsReaderBuffer = xRows;
                                        long __op26InputRows = 0L;
                                        long __op26OutputRows = 0L;
                                        var __op26Scope = profileRecorder?.BeginOperatorValue(__op26Handle) ?? OperatorProfileValueScope.None;
                                        try
                                        {
                                            if (xRows != null)
                                            {
                                                foreach (var x in xRows.__MusoqBatchRows)
                                                {
                                                    token.ThrowIfCancellationRequested();
                                                    __op26InputRows++;
                                                    __op26OutputRows++;
                                                    var __op27Scope = profileRecorder?.BeginOperatorValue(__op27Handle) ?? OperatorProfileValueScope.None;
                                                    if (group == null)
                                                    {
                                                        group = new ResultAggregateGroup();
                                                        groupsToFinalize.Add(group);
                                                    }

                                                    __op27Scope.Dispose();
                                                    int magnitude_Delta = ((Musoq.Generated.Interpreters.Reading)x.Magnitude).Delta;
                                                    long? toInt64 = (long?)libraryBase0.ToInt64(magnitude_Delta);
                                                    {
                                                        var __agg0Input = (long?)toInt64;
                                                        if (__agg0Input.HasValue)
                                                        {
                                                            var __agg0Current = __agg0Input.GetValueOrDefault();
                                                            group.__agg0.Value = group.__agg0.HasValue ? checked(group.__agg0.Value + __agg0Current) : __agg0Current;
                                                            group.__agg0.HasValue = true;
                                                        }
                                                    }

                                                    __op30OutputRows += 1;
                                                    group.__agg1.Count = checked(group.__agg1.Count + 1L);
                                                    __op31OutputRows += 1;
                                                }
                                            }
                                        }
                                        finally
                                        {
                                            __op26Scope.AddInputRows(__op26InputRows);
                                            __op26Scope.AddOutputRows(__op26OutputRows);
                                            __op26Scope.Dispose();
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
                                __op23InputRows++;
                                __op23OutputRows++;
                                var __op24Scope = profileRecorder?.BeginOperatorValue(__op24Handle) ?? OperatorProfileValueScope.None;
                                var _interpreter_Frame = (xRowsReaderBuffer ?? new Musoq.Generated.Interpreters.__MusoqBatchReader0.Frame());
                                var xRows = _interpreter_Frame.Interpret(r.Payload);
                                __op24Scope.Dispose();
                                xRowsReaderBuffer = xRows;
                                long __op26InputRows = 0L;
                                long __op26OutputRows = 0L;
                                var __op26Scope = profileRecorder?.BeginOperatorValue(__op26Handle) ?? OperatorProfileValueScope.None;
                                try
                                {
                                    if (xRows != null)
                                    {
                                        foreach (var x in xRows.__MusoqBatchRows)
                                        {
                                            token.ThrowIfCancellationRequested();
                                            __op26InputRows++;
                                            __op26OutputRows++;
                                            var __op27Scope = profileRecorder?.BeginOperatorValue(__op27Handle) ?? OperatorProfileValueScope.None;
                                            if (group == null)
                                            {
                                                group = new ResultAggregateGroup();
                                                groupsToFinalize.Add(group);
                                            }

                                            __op27Scope.Dispose();
                                            int magnitude_Delta = ((Musoq.Generated.Interpreters.Reading)x.Magnitude).Delta;
                                            long? toInt64 = (long?)libraryBase0.ToInt64(magnitude_Delta);
                                            {
                                                var __agg0Input = (long?)toInt64;
                                                if (__agg0Input.HasValue)
                                                {
                                                    var __agg0Current = __agg0Input.GetValueOrDefault();
                                                    group.__agg0.Value = group.__agg0.HasValue ? checked(group.__agg0.Value + __agg0Current) : __agg0Current;
                                                    group.__agg0.HasValue = true;
                                                }
                                            }

                                            __op30OutputRows += 1;
                                            group.__agg1.Count = checked(group.__agg1.Count + 1L);
                                            __op31OutputRows += 1;
                                        }
                                    }
                                }
                                finally
                                {
                                    __op26Scope.AddInputRows(__op26InputRows);
                                    __op26Scope.AddOutputRows(__op26OutputRows);
                                    __op26Scope.Dispose();
                                }
                            }
                        }
                    }
                    finally
                    {
                        __op23Scope.AddInputRows(__op23InputRows);
                        __op23Scope.AddOutputRows(__op23OutputRows);
                        __op23Scope.Dispose();
                    }

                    var __op33Scope = profileRecorder?.BeginOperatorValue(__op33Handle) ?? OperatorProfileValueScope.None;
                    OnPhaseChanged("compiled", QueryPhase.Select);
                    __op33Scope.Dispose();
                    long __op34InputRows = 0L;
                    long __op34OutputRows = 0L;
                    var __op34Scope = profileRecorder?.BeginOperatorValue(__op34Handle) ?? OperatorProfileValueScope.None;
                    try
                    {
                        foreach (var finalGroup in groupsToFinalize)
                        {
                            token.ThrowIfCancellationRequested();
                            __op34InputRows++;
                            __op34OutputRows++;
                            __op35OutputRows += 1;
                            yield return new ResultRow0(finalGroup.__agg1.Count, (finalGroup.__agg0.HasValue ? (long?)finalGroup.__agg0.Value : null));
                        }
                    }
                    finally
                    {
                        __op34Scope.AddInputRows(__op34InputRows);
                        __op34Scope.AddOutputRows(__op34OutputRows);
                        __op34Scope.Dispose();
                    }
                }
                finally
                {
                    if (__op30OutputRows > 0L)
                        profileRecorder?.AddOperatorOutputRows(__op30Handle, __op30OutputRows);
                    if (__op31OutputRows > 0L)
                        profileRecorder?.AddOperatorOutputRows(__op31Handle, __op31OutputRows);
                    if (__op35OutputRows > 0L)
                        profileRecorder?.AddOperatorOutputRows(__op35Handle, __op35OutputRows);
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

        private sealed class ResultAggregateGroup
        {
            public Musoq.Plugins.SumAggregateKernel<long>.State __agg0;
            public Musoq.Plugins.CountAllAggregateKernel.State __agg1;
            public ResultAggregateGroup()
            {
                Musoq.Plugins.SumAggregateKernel<long>.Reset(ref this.__agg0);
                Musoq.Plugins.CountAllAggregateKernel.Reset(ref this.__agg1);
            }

            public void MergeFrom(ResultAggregateGroup source)
            {
                Musoq.Plugins.SumAggregateKernel<long>.Merge(ref this.__agg0, in source.__agg0);
                Musoq.Plugins.CountAllAggregateKernel.Merge(ref this.__agg1, in source.__agg1);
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
            internal global::System.ArraySegment<global::Musoq.Generated.Interpreters.Sensor> __MusoqBatchRows { get; private set; }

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
                        var __records = ((Frame)this).Samples is { } __buffer && __buffer.Length >= __recordCount ? __buffer : new global::Musoq.Generated.Interpreters.Sensor[__recordCount];
                        for (var __index = 0; __index < __recordCount; __index++)
                        {
                            var __item = __records[__index] ?? new global::Musoq.Generated.Interpreters.Sensor();
                            var __tail = __remaining[7];
                            __item.Magnitude ??= new global::Musoq.Generated.Interpreters.Reading();
                            __item.Magnitude.Delta = global::System.Buffers.Binary.BinaryPrimitives.ReadInt32LittleEndian(__remaining.Slice(3, 4));
                            __records[__index] = __item;
                            __remaining = __remaining.Slice(8 + __tail);
                        }

                        __MusoqBatchRows = new global::System.ArraySegment<global::Musoq.Generated.Interpreters.Sensor>(__records, 0, __recordCount);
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
