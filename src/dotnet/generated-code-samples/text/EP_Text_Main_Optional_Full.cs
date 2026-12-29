// === Parsed Query ===
/*
text Alert { Channel: until '::', Tag: optional between '<' '>', Body: rest }; select Count(*) as Hits from perf.rows() r cross apply TryParse<Alert>(r.Text) p where p.Tag = 'ok'
*/

// === Logical Plan ===
/*
MultiStatement
  Project [r.Text as r.Text, p.Tag as p.Tag]
    Apply [Cross]
      SchemaScan [#perf.rows() as r]
      InterpretSource [#Alert(r.Text) as p]
  Project [1 as 1, AggRef(rp.Count(*)) as rp.Count(*)]
    Aggregate [keys: 1] [aggs: Count(*)]
      Filter [(rp.p.Tag = 'ok')]
        CteRef [rp as rp]
  Project [rp.Count(*) as Hits]
    CteRef [rpScore as rpScore]
*/

// === Physical Plan ===
/*
PhysicalMultiStatement
  PhysicalProject [AggRef(rp.Count(*)) as rp.Count(*)]
    PhysicalSingleKeyAggregate [key: 1 (Int16)] [aggs: Count(*)]
      PhysicalFilter [(p.Tag = 'ok')]
        PhysicalNestedLoopApply [Cross]
          PhysicalSchemaScan [#perf.rows() as r]
          PhysicalInterpretSource [#Alert(r.Text) as p] [reusable scalar reader] [text fields: Body=Discard, Channel=Discard]
  PhysicalProject [rp.Count(*) as Hits]
    PhysicalCteRef [rpScore as rpScore]
*/

// === Execution Plan ===
/*
ExecutionPlan [compiled]
  Shapes
    SourceEntity [r: PerformanceRow]
      Text: string <- property Text
    SourceEntity [p: object]
      Channel: string <- property Channel
      Tag: string <- property Tag
      Body: string <- property Body
    AggregateGroup [ResultAggregateGroup; keys: 0; typed aggs: 1]
    Generated [ResultRow0]
      Hits: long <- field Hits

  Body
    PhaseBoundary [Begin]
    PhaseBoundary [From]
    SourceScan [r: PerformanceRow] -> rRows
    Let [pRowsReaderBuffer: object = NULL]
    BeginResult [result: ResultRow0 from ResultRow0]
    CreateAggregateContext [rootGroup, group, groupsToFinalize; typed: ResultAggregateGroup]
    PhaseBoundary [Where]
    ChunkedForEach [r in rRows]
      InterpretSource [Alert.TryParse(r.Text) -> pRows]
      Assign [pRowsReaderBuffer = pRows]
      ScalarForEach [p in pRows]
        If [(p.Tag = 'ok')]
          EnsureAggregateGroup [group; typed: ResultAggregateGroup]
          TypedAggregateSet [Set(group.__agg0)]
    EnsureShapeCapacity [result <- groupsToFinalize.Count]
    PhaseBoundary [Select]
    ForEach [finalGroup in groupsToFinalize]
      EmitRow [result <- ResultRow0(Hits: rp.Count(*))]
    CompleteResult [result: ResultRow0 <- ResultRow0]
*/

// === Generated C# ===

// === SyntaxTree:  ===
namespace Sample_EP_Text_Main_Optional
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
        private static readonly IReadOnlyCollection<ISchemaColumn> __schemaColumns_compiled_r_0 = Array.AsReadOnly(new ISchemaColumn[] { new Column("Text", typeof(string), 0) });
        private static readonly Column[] __columns_compiled_result_1 = new Column[]
        {
            new Column("Hits", typeof(long), 0)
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
            var __musoqProgressContext = global::Musoq.Runtime.TolerantInterpretation.Bind(queryContext);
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
                Musoq.Generated.Interpreters.__MusoqFieldReader0.Alert pRowsReaderBuffer = null;
                var groupsToFinalize = new List<ResultAggregateGroup>();
                ResultAggregateGroup group = new ResultAggregateGroup();
                groupsToFinalize.Add(group);
                OnPhaseChanged("compiled", QueryPhase.Where);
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
                                var _interpreter_Alert = (pRowsReaderBuffer ?? new Musoq.Generated.Interpreters.__MusoqFieldReader0.Alert()).__MusoqOwnTextRow();
                                Musoq.Generated.Interpreters.__MusoqFieldReader0.Alert? pRows = null;
                                try
                                {
                                    pRows = _interpreter_Alert.__MusoqTryReadRow(r.Text, __musoqProgressContext);
                                }
                                catch (global::Musoq.Schema.Interpreters.ParseException)
                                {
                                    pRows = null;
                                }

                                pRowsReaderBuffer = pRows;
                                if (pRows != null)
                                {
                                    token.ThrowIfCancellationRequested();
                                    var p = pRows;
                                    if (((Operators.SqlCompare<string, string>(p.Tag, "ok", (string __sqlLeft, string __sqlRight) => (__sqlLeft == __sqlRight)))) == true)
                                    {
                                        if (group == null)
                                        {
                                            group = new ResultAggregateGroup();
                                            groupsToFinalize.Add(group);
                                        }

                                        group.__agg0.Count = checked(group.__agg0.Count + 1L);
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
                                var _interpreter_Alert = (pRowsReaderBuffer ?? new Musoq.Generated.Interpreters.__MusoqFieldReader0.Alert()).__MusoqOwnTextRow();
                                Musoq.Generated.Interpreters.__MusoqFieldReader0.Alert? pRows = null;
                                try
                                {
                                    pRows = _interpreter_Alert.__MusoqTryReadRow(r.Text, __musoqProgressContext);
                                }
                                catch (global::Musoq.Schema.Interpreters.ParseException)
                                {
                                    pRows = null;
                                }

                                pRowsReaderBuffer = pRows;
                                if (pRows != null)
                                {
                                    token.ThrowIfCancellationRequested();
                                    var p = pRows;
                                    if (((Operators.SqlCompare<string, string>(p.Tag, "ok", (string __sqlLeft, string __sqlRight) => (__sqlLeft == __sqlRight)))) == true)
                                    {
                                        if (group == null)
                                        {
                                            group = new ResultAggregateGroup();
                                            groupsToFinalize.Add(group);
                                        }

                                        group.__agg0.Count = checked(group.__agg0.Count + 1L);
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
                        var _interpreter_Alert = (pRowsReaderBuffer ?? new Musoq.Generated.Interpreters.__MusoqFieldReader0.Alert()).__MusoqOwnTextRow();
                        Musoq.Generated.Interpreters.__MusoqFieldReader0.Alert? pRows = null;
                        try
                        {
                            pRows = _interpreter_Alert.__MusoqTryReadRow(r.Text, __musoqProgressContext);
                        }
                        catch (global::Musoq.Schema.Interpreters.ParseException)
                        {
                            pRows = null;
                        }

                        pRowsReaderBuffer = pRows;
                        if (pRows != null)
                        {
                            token.ThrowIfCancellationRequested();
                            var p = pRows;
                            if (((Operators.SqlCompare<string, string>(p.Tag, "ok", (string __sqlLeft, string __sqlRight) => (__sqlLeft == __sqlRight)))) == true)
                            {
                                if (group == null)
                                {
                                    group = new ResultAggregateGroup();
                                    groupsToFinalize.Add(group);
                                }

                                group.__agg0.Count = checked(group.__agg0.Count + 1L);
                            }
                        }
                    }
                }

                OnPhaseChanged("compiled", QueryPhase.Select);
                foreach (var finalGroup in groupsToFinalize)
                {
                    token.ThrowIfCancellationRequested();
                    yield return new ResultRow0(finalGroup.__agg0.Count);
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
            var __musoqProgressContext = global::Musoq.Runtime.TolerantInterpretation.Bind(queryContext);
            Action<string, QueryPhase> OnPhaseChanged = queryContext.NotifyPhaseChanged;
            DataSourceEventHandler OnDataSourceProgress = queryContext.NotifyDataSourceProgress;
            QueryProgressEventHandler OnQueryProgress = queryContext.QueryProgress;
            try
            {
                ScriptParameterBinder.ValidateNoParameters(queryContext.TypedParameters);
                var __op13Handle = profileRecorder?.GetOperatorHandle("op13", "PhaseBoundary") ?? OperatorProfileHandle.None;
                var __op14Handle = profileRecorder?.GetOperatorHandle("op14", "PhaseBoundary") ?? OperatorProfileHandle.None;
                var __op15Handle = profileRecorder?.GetOperatorHandle("op15", "SourceScan") ?? OperatorProfileHandle.None;
                var __op18Handle = profileRecorder?.GetOperatorHandle("op18", "CreateAggregateContext") ?? OperatorProfileHandle.None;
                var __op19Handle = profileRecorder?.GetOperatorHandle("op19", "PhaseBoundary") ?? OperatorProfileHandle.None;
                var __op20Handle = profileRecorder?.GetOperatorHandle("op20", "ChunkedForEach") ?? OperatorProfileHandle.None;
                var __op21Handle = profileRecorder?.GetOperatorHandle("op21", "InterpretSource") ?? OperatorProfileHandle.None;
                var __op23Handle = profileRecorder?.GetOperatorHandle("op23", "ScalarForEach") ?? OperatorProfileHandle.None;
                var __op25Handle = profileRecorder?.GetOperatorHandle("op25", "EnsureAggregateGroup") ?? OperatorProfileHandle.None;
                var __op26Handle = profileRecorder?.GetOperatorHandle("op26", "TypedAggregateSet") ?? OperatorProfileHandle.None;
                var __op28Handle = profileRecorder?.GetOperatorHandle("op28", "PhaseBoundary") ?? OperatorProfileHandle.None;
                var __op29Handle = profileRecorder?.GetOperatorHandle("op29", "ForEach") ?? OperatorProfileHandle.None;
                var __op30Handle = profileRecorder?.GetOperatorHandle("op30", "EmitRow") ?? OperatorProfileHandle.None;
                long __op26OutputRows = 0L;
                long __op30OutputRows = 0L;
                try
                {
                    var __op13Scope = profileRecorder?.BeginOperatorValue(__op13Handle) ?? OperatorProfileValueScope.None;
                    OnPhaseChanged("compiled", QueryPhase.Begin);
                    __op13Scope.Dispose();
                    var __op14Scope = profileRecorder?.BeginOperatorValue(__op14Handle) ?? OperatorProfileValueScope.None;
                    OnPhaseChanged("compiled", QueryPhase.From);
                    __op14Scope.Dispose();
                    var __op15Scope = profileRecorder?.BeginOperatorValue(__op15Handle) ?? OperatorProfileValueScope.None;
                    var __rSchema = provider.GetSchema("#perf");
                    var rRowsProfile = profileRecorder?.CreateSourceRecorder("r");
                    var rRowsSource = SourceInvocation<Musoq.Benchmarks.Scenarios.PerformanceRow>.Open(__rSchema, "rows", new SourceExecutionContext("r:1", sourceExecutionPlans["r:1"], token, __schemaColumns_compiled_r_0, sourceRuntimeSettingsBySourceContextId["r:1"], logger, OnDataSourceProgress, rRowsProfile == null ? SourceDiagnostics.None : rRowsProfile.CreateDiagnostics()) { WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["r:1"].Identity) }, global::Musoq.Schema.SourceArguments.Empty);
                    var rRows = rRowsProfile == null ? __musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Benchmarks.Scenarios.PerformanceRow>(rRowsSource.Chunks, __musoqProgressContext, "r:1") : rRowsSource.Chunks : ProfiledChunkedEnumerable<Musoq.Benchmarks.Scenarios.PerformanceRow>.Create(__musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Benchmarks.Scenarios.PerformanceRow>(rRowsSource.Chunks, __musoqProgressContext, "r:1") : rRowsSource.Chunks, rRowsProfile);
                    __op15Scope.Dispose();
                    Musoq.Generated.Interpreters.__MusoqFieldReader0.Alert pRowsReaderBuffer = null;
                    var __op18Scope = profileRecorder?.BeginOperatorValue(__op18Handle) ?? OperatorProfileValueScope.None;
                    var groupsToFinalize = new List<ResultAggregateGroup>();
                    ResultAggregateGroup group = new ResultAggregateGroup();
                    groupsToFinalize.Add(group);
                    __op18Scope.Dispose();
                    var __op19Scope = profileRecorder?.BeginOperatorValue(__op19Handle) ?? OperatorProfileValueScope.None;
                    OnPhaseChanged("compiled", QueryPhase.Where);
                    __op19Scope.Dispose();
                    long __op20InputRows = 0L;
                    long __op20OutputRows = 0L;
                    var __op20Scope = profileRecorder?.BeginOperatorValue(__op20Handle) ?? OperatorProfileValueScope.None;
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
                                        __op20InputRows++;
                                        __op20OutputRows++;
                                        var __op21Scope = profileRecorder?.BeginOperatorValue(__op21Handle) ?? OperatorProfileValueScope.None;
                                        var _interpreter_Alert = (pRowsReaderBuffer ?? new Musoq.Generated.Interpreters.__MusoqFieldReader0.Alert()).__MusoqOwnTextRow();
                                        Musoq.Generated.Interpreters.__MusoqFieldReader0.Alert? pRows = null;
                                        try
                                        {
                                            pRows = _interpreter_Alert.__MusoqTryReadRow(r.Text, __musoqProgressContext);
                                        }
                                        catch (global::Musoq.Schema.Interpreters.ParseException)
                                        {
                                            pRows = null;
                                        }

                                        __op21Scope.Dispose();
                                        pRowsReaderBuffer = pRows;
                                        long __op23InputRows = 0L;
                                        long __op23OutputRows = 0L;
                                        var __op23Scope = profileRecorder?.BeginOperatorValue(__op23Handle) ?? OperatorProfileValueScope.None;
                                        try
                                        {
                                            if (pRows != null)
                                            {
                                                token.ThrowIfCancellationRequested();
                                                var p = pRows;
                                                __op23InputRows++;
                                                __op23OutputRows++;
                                                if (((Operators.SqlCompare<string, string>(p.Tag, "ok", (string __sqlLeft, string __sqlRight) => (__sqlLeft == __sqlRight)))) == true)
                                                {
                                                    var __op25Scope = profileRecorder?.BeginOperatorValue(__op25Handle) ?? OperatorProfileValueScope.None;
                                                    if (group == null)
                                                    {
                                                        group = new ResultAggregateGroup();
                                                        groupsToFinalize.Add(group);
                                                    }

                                                    __op25Scope.Dispose();
                                                    group.__agg0.Count = checked(group.__agg0.Count + 1L);
                                                    __op26OutputRows += 1;
                                                }
                                            }
                                        }
                                        finally
                                        {
                                            __op23Scope.AddInputRows(__op23InputRows);
                                            __op23Scope.AddOutputRows(__op23OutputRows);
                                            __op23Scope.Dispose();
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
                                        __op20InputRows++;
                                        __op20OutputRows++;
                                        var __op21Scope = profileRecorder?.BeginOperatorValue(__op21Handle) ?? OperatorProfileValueScope.None;
                                        var _interpreter_Alert = (pRowsReaderBuffer ?? new Musoq.Generated.Interpreters.__MusoqFieldReader0.Alert()).__MusoqOwnTextRow();
                                        Musoq.Generated.Interpreters.__MusoqFieldReader0.Alert? pRows = null;
                                        try
                                        {
                                            pRows = _interpreter_Alert.__MusoqTryReadRow(r.Text, __musoqProgressContext);
                                        }
                                        catch (global::Musoq.Schema.Interpreters.ParseException)
                                        {
                                            pRows = null;
                                        }

                                        __op21Scope.Dispose();
                                        pRowsReaderBuffer = pRows;
                                        long __op23InputRows = 0L;
                                        long __op23OutputRows = 0L;
                                        var __op23Scope = profileRecorder?.BeginOperatorValue(__op23Handle) ?? OperatorProfileValueScope.None;
                                        try
                                        {
                                            if (pRows != null)
                                            {
                                                token.ThrowIfCancellationRequested();
                                                var p = pRows;
                                                __op23InputRows++;
                                                __op23OutputRows++;
                                                if (((Operators.SqlCompare<string, string>(p.Tag, "ok", (string __sqlLeft, string __sqlRight) => (__sqlLeft == __sqlRight)))) == true)
                                                {
                                                    var __op25Scope = profileRecorder?.BeginOperatorValue(__op25Handle) ?? OperatorProfileValueScope.None;
                                                    if (group == null)
                                                    {
                                                        group = new ResultAggregateGroup();
                                                        groupsToFinalize.Add(group);
                                                    }

                                                    __op25Scope.Dispose();
                                                    group.__agg0.Count = checked(group.__agg0.Count + 1L);
                                                    __op26OutputRows += 1;
                                                }
                                            }
                                        }
                                        finally
                                        {
                                            __op23Scope.AddInputRows(__op23InputRows);
                                            __op23Scope.AddOutputRows(__op23OutputRows);
                                            __op23Scope.Dispose();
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
                                __op20InputRows++;
                                __op20OutputRows++;
                                var __op21Scope = profileRecorder?.BeginOperatorValue(__op21Handle) ?? OperatorProfileValueScope.None;
                                var _interpreter_Alert = (pRowsReaderBuffer ?? new Musoq.Generated.Interpreters.__MusoqFieldReader0.Alert()).__MusoqOwnTextRow();
                                Musoq.Generated.Interpreters.__MusoqFieldReader0.Alert? pRows = null;
                                try
                                {
                                    pRows = _interpreter_Alert.__MusoqTryReadRow(r.Text, __musoqProgressContext);
                                }
                                catch (global::Musoq.Schema.Interpreters.ParseException)
                                {
                                    pRows = null;
                                }

                                __op21Scope.Dispose();
                                pRowsReaderBuffer = pRows;
                                long __op23InputRows = 0L;
                                long __op23OutputRows = 0L;
                                var __op23Scope = profileRecorder?.BeginOperatorValue(__op23Handle) ?? OperatorProfileValueScope.None;
                                try
                                {
                                    if (pRows != null)
                                    {
                                        token.ThrowIfCancellationRequested();
                                        var p = pRows;
                                        __op23InputRows++;
                                        __op23OutputRows++;
                                        if (((Operators.SqlCompare<string, string>(p.Tag, "ok", (string __sqlLeft, string __sqlRight) => (__sqlLeft == __sqlRight)))) == true)
                                        {
                                            var __op25Scope = profileRecorder?.BeginOperatorValue(__op25Handle) ?? OperatorProfileValueScope.None;
                                            if (group == null)
                                            {
                                                group = new ResultAggregateGroup();
                                                groupsToFinalize.Add(group);
                                            }

                                            __op25Scope.Dispose();
                                            group.__agg0.Count = checked(group.__agg0.Count + 1L);
                                            __op26OutputRows += 1;
                                        }
                                    }
                                }
                                finally
                                {
                                    __op23Scope.AddInputRows(__op23InputRows);
                                    __op23Scope.AddOutputRows(__op23OutputRows);
                                    __op23Scope.Dispose();
                                }
                            }
                        }
                    }
                    finally
                    {
                        __op20Scope.AddInputRows(__op20InputRows);
                        __op20Scope.AddOutputRows(__op20OutputRows);
                        __op20Scope.Dispose();
                    }

                    var __op28Scope = profileRecorder?.BeginOperatorValue(__op28Handle) ?? OperatorProfileValueScope.None;
                    OnPhaseChanged("compiled", QueryPhase.Select);
                    __op28Scope.Dispose();
                    long __op29InputRows = 0L;
                    long __op29OutputRows = 0L;
                    var __op29Scope = profileRecorder?.BeginOperatorValue(__op29Handle) ?? OperatorProfileValueScope.None;
                    try
                    {
                        foreach (var finalGroup in groupsToFinalize)
                        {
                            token.ThrowIfCancellationRequested();
                            __op29InputRows++;
                            __op29OutputRows++;
                            __op30OutputRows += 1;
                            yield return new ResultRow0(finalGroup.__agg0.Count);
                        }
                    }
                    finally
                    {
                        __op29Scope.AddInputRows(__op29InputRows);
                        __op29Scope.AddOutputRows(__op29OutputRows);
                        __op29Scope.Dispose();
                    }
                }
                finally
                {
                    if (__op26OutputRows > 0L)
                        profileRecorder?.AddOperatorOutputRows(__op26Handle, __op26OutputRows);
                    if (__op30OutputRows > 0L)
                        profileRecorder?.AddOperatorOutputRows(__op30Handle, __op30OutputRows);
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
            public Musoq.Plugins.CountAllAggregateKernel.State __agg0;
            public ResultAggregateGroup()
            {
                Musoq.Plugins.CountAllAggregateKernel.Reset(ref this.__agg0);
            }

            public void MergeFrom(ResultAggregateGroup source)
            {
                Musoq.Plugins.CountAllAggregateKernel.Merge(ref this.__agg0, in source.__agg0);
            }
        }

        private sealed class ResultRow0 : Row
        {
            public long Hits { get; }

            public ResultRow0(long __value0)
            {
                Hits = __value0;
            }

            public override int Count => 1;

            public override void VisitColumns<TVisitor>(ref TVisitor visitor)
            {
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(0, this.Hits, ref visitor);
            }

            public override T GetValue<T>(int columnIndex) => columnIndex switch
            {
                0 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, long>(this.Hits),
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
    /// Generated interpreter for text schema 'Alert'.
    /// </summary>
    [global::System.Text.Json.Serialization.JsonConverter(typeof(global::Musoq.Plugins.JsonPayloadConverterFactory))]
    public sealed class Alert : TextInterpreterBase<Alert>, ITextInterpreterStatus<Alert>, IParserCompletionLayoutSource, global::Musoq.Plugins.IJsonPayload
    {
        public string? Channel { get; set; }
        public string? Tag { get; set; }
        public string? Body { get; set; }

        private static readonly global::Musoq.Schema.Interpreters.ParserCompletionLayout __musoqCompletionLayout = new(new string[] { "Channel", "Tag", "Body" });
        global::Musoq.Schema.Interpreters.ParserCompletionLayout global::Musoq.Schema.Interpreters.IParserCompletionLayoutSource.CompletionLayout => __musoqCompletionLayout;

        private System.Collections.Generic.IReadOnlySet<string>? __completedFieldNames;
        public bool IsFieldComplete(string name) => __completedFieldNames?.Contains(name) ?? true;
        protected override void AttachPartialFieldNames(Alert value, System.Collections.Generic.IReadOnlySet<string> completedFields)
        {
            value.__completedFieldNames = completedFields;
        }

        public void WriteJson(global::System.Text.Json.Utf8JsonWriter writer, global::System.Text.Json.JsonSerializerOptions? options = null)
        {
            writer.WriteStartObject();
            if (IsFieldComplete("Channel"))
            {
                writer.WritePropertyName("Channel");
                var fieldValue = this.Channel;
                global::Musoq.Plugins.JsonPayloadWriter.Write(writer, in fieldValue, options);
            }

            if (IsFieldComplete("Tag"))
            {
                writer.WritePropertyName("Tag");
                var fieldValue = this.Tag;
                global::Musoq.Plugins.JsonPayloadWriter.Write(writer, in fieldValue, options);
            }

            if (IsFieldComplete("Body"))
            {
                writer.WritePropertyName("Body");
                var fieldValue = this.Body;
                global::Musoq.Plugins.JsonPayloadWriter.Write(writer, in fieldValue, options);
            }

            writer.WriteEndObject();
        }

        public override string SchemaName => "Alert";

        public override Alert ParseAt(ReadOnlySpan<char> data, int offset)
        {
            var input = new global::Musoq.Schema.Interpreters.TextParseInput(data);
            return ((global::Musoq.Schema.Interpreters.ITextInterpreterStatus<Alert>)this).ReadAt(ref input, offset).GetValueOrThrow();
        }

        global::Musoq.Schema.Interpreters.ParseAttempt<Alert> global::Musoq.Schema.Interpreters.ITextInterpreterStatus<Alert>.ReadAt(ref global::Musoq.Schema.Interpreters.TextParseInput __musoqTextInput, int offset)
        {
            var data = __musoqTextInput.Text;
            Alert? __parsedValue = null;
            try
            {
                ParsePosition = offset;
                SetCurrentField(null);
                __parsedValue = new Alert();
                RecordParsedValue(__parsedValue);
                SetCurrentField("Channel");
                var __musoqReadResult0 = base.ReadUntilStatus(data, "::", fieldName: "Channel");
                if (!__musoqReadResult0.Succeeded)
                {
                    return global::Musoq.Schema.Interpreters.ParseAttempt<Alert>.Failed(__parsedValue, __musoqReadResult0.Failure!);
                }

                var _field7_Channel = __musoqReadResult0.Value!;
                __parsedValue.Channel = _field7_Channel;
                base.RecordParsedFieldSlot(0);
                SetCurrentField("Tag");
                string? _field3_Tag = null;
                {
                    var __musoqOptionalPosition3 = ParsePosition;
                    try
                    {
                        if (!base.LookaheadMatches(data, "<"))
                            goto __musoqOptionalDone2;
                        var __musoqReadResult5 = base.ReadBetweenStatus(data, "<", ">", fieldName: "Tag");
                        if (!__musoqReadResult5.Succeeded)
                        {
                            goto __musoqOptionalFailed1;
                        }

                        var __musoqOptionalValue4 = __musoqReadResult5.Value!;
                        _field3_Tag = __musoqOptionalValue4;
                    }
                    catch (global::Musoq.Schema.Interpreters.ParseException)
                    {
                        goto __musoqOptionalFailed1;
                    }

                    goto __musoqOptionalDone2;
                    __musoqOptionalFailed1:
                        ParsePosition = __musoqOptionalPosition3;
                    __musoqOptionalDone2:
                        ;
                }

                __parsedValue.Tag = _field3_Tag;
                base.RecordParsedFieldSlot(1);
                SetCurrentField("Body");
                var __musoqReadResult6 = base.ReadRestStatus(data, fieldName: "Body");
                if (!__musoqReadResult6.Succeeded)
                {
                    return global::Musoq.Schema.Interpreters.ParseAttempt<Alert>.Failed(__parsedValue, __musoqReadResult6.Failure!);
                }

                var _field4_Body = __musoqReadResult6.Value!;
                __parsedValue.Body = _field4_Body;
                base.RecordParsedFieldSlot(2);
                return global::Musoq.Schema.Interpreters.ParseAttempt<Alert>.Success(__parsedValue);
            }
            catch (global::Musoq.Schema.Interpreters.ParseException __parseFailure)
            {
                return global::Musoq.Schema.Interpreters.ParseAttempt<Alert>.Failed(__parsedValue, global::Musoq.Schema.Interpreters.ParseFailure.FromException(__parseFailure));
            }
        }
    }

    internal static class __MusoqFieldReader0
    {
        /// <summary>
        /// Generated interpreter for text schema 'Alert'.
        /// </summary>
        [global::System.Text.Json.Serialization.JsonConverter(typeof(global::Musoq.Plugins.JsonPayloadConverterFactory))]
        public sealed class Alert : TextInterpreterBase<Alert>, ITextInterpreterStatus<Alert>, IParserCompletionLayoutSource, global::Musoq.Plugins.IJsonPayload
        {
            public string? Channel { get; set; }
            public string? Tag { get; set; }
            public string? Body { get; set; }

            private static readonly global::Musoq.Schema.Interpreters.ParserCompletionLayout __musoqCompletionLayout = new(new string[] { "Channel", "Tag", "Body" });
            global::Musoq.Schema.Interpreters.ParserCompletionLayout global::Musoq.Schema.Interpreters.IParserCompletionLayoutSource.CompletionLayout => __musoqCompletionLayout;

            private System.Collections.Generic.IReadOnlySet<string>? __completedFieldNames;
            public bool IsFieldComplete(string name) => __completedFieldNames?.Contains(name) ?? true;
            protected override void AttachPartialFieldNames(Alert value, System.Collections.Generic.IReadOnlySet<string> completedFields)
            {
                value.__completedFieldNames = completedFields;
            }

            public void WriteJson(global::System.Text.Json.Utf8JsonWriter writer, global::System.Text.Json.JsonSerializerOptions? options = null)
            {
                writer.WriteStartObject();
                if (IsFieldComplete("Channel"))
                {
                    writer.WritePropertyName("Channel");
                    var fieldValue = this.Channel;
                    global::Musoq.Plugins.JsonPayloadWriter.Write(writer, in fieldValue, options);
                }

                if (IsFieldComplete("Tag"))
                {
                    writer.WritePropertyName("Tag");
                    var fieldValue = this.Tag;
                    global::Musoq.Plugins.JsonPayloadWriter.Write(writer, in fieldValue, options);
                }

                if (IsFieldComplete("Body"))
                {
                    writer.WritePropertyName("Body");
                    var fieldValue = this.Body;
                    global::Musoq.Plugins.JsonPayloadWriter.Write(writer, in fieldValue, options);
                }

                writer.WriteEndObject();
            }

            public override string SchemaName => "Alert";

            private bool __musoqOwnText;
            internal Alert __MusoqOwnTextRow()
            {
                __musoqOwnText = true;
                return (Alert)this;
            }

            internal Alert? __MusoqTryReadRow(string? text, global::Musoq.Runtime.QueryRunContext? context)
            {
                if (context is not null)
                    return global::Musoq.Runtime.TolerantInterpretation.TryParse(this, text, context, "Alert");
                var data = text.AsSpan();
                var __parsedValue = (Alert)this;
                ParsePosition = 0;
                __musoqOwnText = false;
                var __musoqRemaining0 = data[ParsePosition..];
                var __musoqDelimiter1 = __musoqRemaining0.IndexOf("::".AsSpan());
                if (__musoqDelimiter1 < 0)
                    return null;
                ParsePosition += __musoqDelimiter1 + 2;
                string? _field3_Tag = null;
                {
                    var __musoqOptionalPosition4 = ParsePosition;
                    try
                    {
                        if (!base.LookaheadMatches(data, "<"))
                            goto __musoqOptionalDone3;
                        var __musoqReadResult6 = base.ReadBetweenStatus(data, "<", ">", fieldName: "Tag");
                        if (!__musoqReadResult6.Succeeded)
                        {
                            goto __musoqOptionalFailed2;
                        }

                        var __musoqOptionalValue5 = __musoqReadResult6.Value!;
                        _field3_Tag = __musoqOptionalValue5;
                    }
                    catch (global::Musoq.Schema.Interpreters.ParseException)
                    {
                        goto __musoqOptionalFailed2;
                    }

                    goto __musoqOptionalDone3;
                    __musoqOptionalFailed2:
                        ParsePosition = __musoqOptionalPosition4;
                    __musoqOptionalDone3:
                        ;
                }

                __parsedValue.Tag = _field3_Tag;
                ParsePosition = data.Length;
                ParsePosition = 0;
                return __parsedValue;
            }

            public override Alert ParseAt(ReadOnlySpan<char> data, int offset)
            {
                var input = new global::Musoq.Schema.Interpreters.TextParseInput(data);
                return ((global::Musoq.Schema.Interpreters.ITextInterpreterStatus<Alert>)this).ReadAt(ref input, offset).GetValueOrThrow();
            }

            global::Musoq.Schema.Interpreters.ParseAttempt<Alert> global::Musoq.Schema.Interpreters.ITextInterpreterStatus<Alert>.ReadAt(ref global::Musoq.Schema.Interpreters.TextParseInput __musoqTextInput, int offset)
            {
                var data = __musoqTextInput.Text;
                Alert? __parsedValue = null;
                try
                {
                    ParsePosition = offset;
                    SetCurrentField(null);
                    __parsedValue = __musoqOwnText ? (Alert)this : new Alert();
                    RecordParsedValue(__parsedValue);
                    SetCurrentField("Channel");
                    var __musoqRemainingText2 = (uint)ParsePosition <= (uint)data.Length ? data[ParsePosition..] : default;
                    var __musoqDelimiterIndex3 = __musoqRemainingText2.IndexOf("::".AsSpan());
                    if (__musoqDelimiterIndex3 >= 0)
                    {
                        ParsePosition += __musoqDelimiterIndex3 + 2;
                    }
                    else
                    {
                        var __musoqReadResult1 = base.ReadUntilStatus(data, "::", fieldName: "Channel");
                        if (!__musoqReadResult1.Succeeded)
                        {
                            return global::Musoq.Schema.Interpreters.ParseAttempt<Alert>.Failed(__parsedValue, __musoqReadResult1.Failure!);
                        }

                        var __musoqDelimitedFallback0 = __musoqReadResult1.Value!;
                    }

                    SetCurrentField("Tag");
                    string? _field3_Tag = null;
                    {
                        var __musoqOptionalPosition6 = ParsePosition;
                        try
                        {
                            if (!base.LookaheadMatches(data, "<"))
                                goto __musoqOptionalDone5;
                            var __musoqReadResult8 = base.ReadBetweenStatus(data, "<", ">", fieldName: "Tag");
                            if (!__musoqReadResult8.Succeeded)
                            {
                                goto __musoqOptionalFailed4;
                            }

                            var __musoqOptionalValue7 = __musoqReadResult8.Value!;
                            _field3_Tag = __musoqOptionalValue7;
                        }
                        catch (global::Musoq.Schema.Interpreters.ParseException)
                        {
                            goto __musoqOptionalFailed4;
                        }

                        goto __musoqOptionalDone5;
                        __musoqOptionalFailed4:
                            ParsePosition = __musoqOptionalPosition6;
                        __musoqOptionalDone5:
                            ;
                    }

                    __parsedValue.Tag = _field3_Tag;
                    base.RecordParsedFieldSlot(1);
                    SetCurrentField("Body");
                    if ((uint)ParsePosition <= (uint)data.Length)
                    {
                        ParsePosition = data.Length;
                    }
                    else
                    {
                        var __musoqReadResult10 = base.ReadRestStatus(data, fieldName: "Body");
                        if (!__musoqReadResult10.Succeeded)
                        {
                            return global::Musoq.Schema.Interpreters.ParseAttempt<Alert>.Failed(__parsedValue, __musoqReadResult10.Failure!);
                        }

                        var __musoqDelimitedFallback9 = __musoqReadResult10.Value!;
                    }

                    if (__musoqOwnText)
                    {
                        __musoqOwnText = false;
                        ParsePosition = 0;
                        SetCurrentField(null);
                    }

                    return global::Musoq.Schema.Interpreters.ParseAttempt<Alert>.Success(__parsedValue);
                }
                catch (global::Musoq.Schema.Interpreters.ParseException __parseFailure)
                {
                    return global::Musoq.Schema.Interpreters.ParseAttempt<Alert>.Failed(__parsedValue, global::Musoq.Schema.Interpreters.ParseFailure.FromException(__parseFailure));
                }
            }
        }
    }
}
