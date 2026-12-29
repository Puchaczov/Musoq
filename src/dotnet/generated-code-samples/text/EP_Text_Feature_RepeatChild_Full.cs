// === Parsed Query ===
/*
text Unit { Value: chars[2] }; text Alert { Samples: repeat Unit until ';', Body: rest }; select Count(*) as Hits from perf.rows() r cross apply TryParse<Alert>(r.Text) p where p.Body = 'hot'
*/

// === Logical Plan ===
/*
MultiStatement
  Project [r.Text as r.Text, p.Body as p.Body]
    Apply [Cross]
      SchemaScan [#perf.rows() as r]
      InterpretSource [#Alert(r.Text) as p]
  Project [1 as 1, AggRef(rp.Count(*)) as rp.Count(*)]
    Aggregate [keys: 1] [aggs: Count(*)]
      Filter [(rp.p.Body = 'hot')]
        CteRef [rp as rp]
  Project [rp.Count(*) as Hits]
    CteRef [rpScore as rpScore]
*/

// === Physical Plan ===
/*
PhysicalMultiStatement
  PhysicalProject [AggRef(rp.Count(*)) as rp.Count(*)]
    PhysicalSingleKeyAggregate [key: 1 (Int16)] [aggs: Count(*)]
      PhysicalFilter [(p.Body = 'hot')]
        PhysicalNestedLoopApply [Cross]
          PhysicalSchemaScan [#perf.rows() as r]
          PhysicalInterpretSource [#Alert(r.Text) as p] [reusable scalar reader] [text fields: Samples=Discard]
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
      Samples: object[] <- property Samples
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
        If [(p.Body = 'hot')]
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
namespace Sample_EP_Text_Feature_RepeatChild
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
                                    pRows = global::Musoq.Runtime.TolerantInterpretation.TryParse(_interpreter_Alert, r.Text, __musoqProgressContext, "Alert");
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
                                    if (((Operators.SqlCompare<string, string>(p.Body, "hot", (string __sqlLeft, string __sqlRight) => (__sqlLeft == __sqlRight)))) == true)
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
                                    pRows = global::Musoq.Runtime.TolerantInterpretation.TryParse(_interpreter_Alert, r.Text, __musoqProgressContext, "Alert");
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
                                    if (((Operators.SqlCompare<string, string>(p.Body, "hot", (string __sqlLeft, string __sqlRight) => (__sqlLeft == __sqlRight)))) == true)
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
                            pRows = global::Musoq.Runtime.TolerantInterpretation.TryParse(_interpreter_Alert, r.Text, __musoqProgressContext, "Alert");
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
                            if (((Operators.SqlCompare<string, string>(p.Body, "hot", (string __sqlLeft, string __sqlRight) => (__sqlLeft == __sqlRight)))) == true)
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
                var __op12Handle = profileRecorder?.GetOperatorHandle("op12", "PhaseBoundary") ?? OperatorProfileHandle.None;
                var __op13Handle = profileRecorder?.GetOperatorHandle("op13", "PhaseBoundary") ?? OperatorProfileHandle.None;
                var __op14Handle = profileRecorder?.GetOperatorHandle("op14", "SourceScan") ?? OperatorProfileHandle.None;
                var __op17Handle = profileRecorder?.GetOperatorHandle("op17", "CreateAggregateContext") ?? OperatorProfileHandle.None;
                var __op18Handle = profileRecorder?.GetOperatorHandle("op18", "PhaseBoundary") ?? OperatorProfileHandle.None;
                var __op19Handle = profileRecorder?.GetOperatorHandle("op19", "ChunkedForEach") ?? OperatorProfileHandle.None;
                var __op20Handle = profileRecorder?.GetOperatorHandle("op20", "InterpretSource") ?? OperatorProfileHandle.None;
                var __op22Handle = profileRecorder?.GetOperatorHandle("op22", "ScalarForEach") ?? OperatorProfileHandle.None;
                var __op24Handle = profileRecorder?.GetOperatorHandle("op24", "EnsureAggregateGroup") ?? OperatorProfileHandle.None;
                var __op25Handle = profileRecorder?.GetOperatorHandle("op25", "TypedAggregateSet") ?? OperatorProfileHandle.None;
                var __op27Handle = profileRecorder?.GetOperatorHandle("op27", "PhaseBoundary") ?? OperatorProfileHandle.None;
                var __op28Handle = profileRecorder?.GetOperatorHandle("op28", "ForEach") ?? OperatorProfileHandle.None;
                var __op29Handle = profileRecorder?.GetOperatorHandle("op29", "EmitRow") ?? OperatorProfileHandle.None;
                long __op25OutputRows = 0L;
                long __op29OutputRows = 0L;
                try
                {
                    var __op12Scope = profileRecorder?.BeginOperatorValue(__op12Handle) ?? OperatorProfileValueScope.None;
                    OnPhaseChanged("compiled", QueryPhase.Begin);
                    __op12Scope.Dispose();
                    var __op13Scope = profileRecorder?.BeginOperatorValue(__op13Handle) ?? OperatorProfileValueScope.None;
                    OnPhaseChanged("compiled", QueryPhase.From);
                    __op13Scope.Dispose();
                    var __op14Scope = profileRecorder?.BeginOperatorValue(__op14Handle) ?? OperatorProfileValueScope.None;
                    var __rSchema = provider.GetSchema("#perf");
                    var rRowsProfile = profileRecorder?.CreateSourceRecorder("r");
                    var rRowsSource = SourceInvocation<Musoq.Benchmarks.Scenarios.PerformanceRow>.Open(__rSchema, "rows", new SourceExecutionContext("r:1", sourceExecutionPlans["r:1"], token, __schemaColumns_compiled_r_0, sourceRuntimeSettingsBySourceContextId["r:1"], logger, OnDataSourceProgress, rRowsProfile == null ? SourceDiagnostics.None : rRowsProfile.CreateDiagnostics()) { WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["r:1"].Identity) }, global::Musoq.Schema.SourceArguments.Empty);
                    var rRows = rRowsProfile == null ? __musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Benchmarks.Scenarios.PerformanceRow>(rRowsSource.Chunks, __musoqProgressContext, "r:1") : rRowsSource.Chunks : ProfiledChunkedEnumerable<Musoq.Benchmarks.Scenarios.PerformanceRow>.Create(__musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Benchmarks.Scenarios.PerformanceRow>(rRowsSource.Chunks, __musoqProgressContext, "r:1") : rRowsSource.Chunks, rRowsProfile);
                    __op14Scope.Dispose();
                    Musoq.Generated.Interpreters.__MusoqFieldReader0.Alert pRowsReaderBuffer = null;
                    var __op17Scope = profileRecorder?.BeginOperatorValue(__op17Handle) ?? OperatorProfileValueScope.None;
                    var groupsToFinalize = new List<ResultAggregateGroup>();
                    ResultAggregateGroup group = new ResultAggregateGroup();
                    groupsToFinalize.Add(group);
                    __op17Scope.Dispose();
                    var __op18Scope = profileRecorder?.BeginOperatorValue(__op18Handle) ?? OperatorProfileValueScope.None;
                    OnPhaseChanged("compiled", QueryPhase.Where);
                    __op18Scope.Dispose();
                    long __op19InputRows = 0L;
                    long __op19OutputRows = 0L;
                    var __op19Scope = profileRecorder?.BeginOperatorValue(__op19Handle) ?? OperatorProfileValueScope.None;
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
                                        __op19InputRows++;
                                        __op19OutputRows++;
                                        var __op20Scope = profileRecorder?.BeginOperatorValue(__op20Handle) ?? OperatorProfileValueScope.None;
                                        var _interpreter_Alert = (pRowsReaderBuffer ?? new Musoq.Generated.Interpreters.__MusoqFieldReader0.Alert()).__MusoqOwnTextRow();
                                        Musoq.Generated.Interpreters.__MusoqFieldReader0.Alert? pRows = null;
                                        try
                                        {
                                            pRows = global::Musoq.Runtime.TolerantInterpretation.TryParse(_interpreter_Alert, r.Text, __musoqProgressContext, "Alert");
                                        }
                                        catch (global::Musoq.Schema.Interpreters.ParseException)
                                        {
                                            pRows = null;
                                        }

                                        __op20Scope.Dispose();
                                        pRowsReaderBuffer = pRows;
                                        long __op22InputRows = 0L;
                                        long __op22OutputRows = 0L;
                                        var __op22Scope = profileRecorder?.BeginOperatorValue(__op22Handle) ?? OperatorProfileValueScope.None;
                                        try
                                        {
                                            if (pRows != null)
                                            {
                                                token.ThrowIfCancellationRequested();
                                                var p = pRows;
                                                __op22InputRows++;
                                                __op22OutputRows++;
                                                if (((Operators.SqlCompare<string, string>(p.Body, "hot", (string __sqlLeft, string __sqlRight) => (__sqlLeft == __sqlRight)))) == true)
                                                {
                                                    var __op24Scope = profileRecorder?.BeginOperatorValue(__op24Handle) ?? OperatorProfileValueScope.None;
                                                    if (group == null)
                                                    {
                                                        group = new ResultAggregateGroup();
                                                        groupsToFinalize.Add(group);
                                                    }

                                                    __op24Scope.Dispose();
                                                    group.__agg0.Count = checked(group.__agg0.Count + 1L);
                                                    __op25OutputRows += 1;
                                                }
                                            }
                                        }
                                        finally
                                        {
                                            __op22Scope.AddInputRows(__op22InputRows);
                                            __op22Scope.AddOutputRows(__op22OutputRows);
                                            __op22Scope.Dispose();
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
                                        __op19InputRows++;
                                        __op19OutputRows++;
                                        var __op20Scope = profileRecorder?.BeginOperatorValue(__op20Handle) ?? OperatorProfileValueScope.None;
                                        var _interpreter_Alert = (pRowsReaderBuffer ?? new Musoq.Generated.Interpreters.__MusoqFieldReader0.Alert()).__MusoqOwnTextRow();
                                        Musoq.Generated.Interpreters.__MusoqFieldReader0.Alert? pRows = null;
                                        try
                                        {
                                            pRows = global::Musoq.Runtime.TolerantInterpretation.TryParse(_interpreter_Alert, r.Text, __musoqProgressContext, "Alert");
                                        }
                                        catch (global::Musoq.Schema.Interpreters.ParseException)
                                        {
                                            pRows = null;
                                        }

                                        __op20Scope.Dispose();
                                        pRowsReaderBuffer = pRows;
                                        long __op22InputRows = 0L;
                                        long __op22OutputRows = 0L;
                                        var __op22Scope = profileRecorder?.BeginOperatorValue(__op22Handle) ?? OperatorProfileValueScope.None;
                                        try
                                        {
                                            if (pRows != null)
                                            {
                                                token.ThrowIfCancellationRequested();
                                                var p = pRows;
                                                __op22InputRows++;
                                                __op22OutputRows++;
                                                if (((Operators.SqlCompare<string, string>(p.Body, "hot", (string __sqlLeft, string __sqlRight) => (__sqlLeft == __sqlRight)))) == true)
                                                {
                                                    var __op24Scope = profileRecorder?.BeginOperatorValue(__op24Handle) ?? OperatorProfileValueScope.None;
                                                    if (group == null)
                                                    {
                                                        group = new ResultAggregateGroup();
                                                        groupsToFinalize.Add(group);
                                                    }

                                                    __op24Scope.Dispose();
                                                    group.__agg0.Count = checked(group.__agg0.Count + 1L);
                                                    __op25OutputRows += 1;
                                                }
                                            }
                                        }
                                        finally
                                        {
                                            __op22Scope.AddInputRows(__op22InputRows);
                                            __op22Scope.AddOutputRows(__op22OutputRows);
                                            __op22Scope.Dispose();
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
                                __op19InputRows++;
                                __op19OutputRows++;
                                var __op20Scope = profileRecorder?.BeginOperatorValue(__op20Handle) ?? OperatorProfileValueScope.None;
                                var _interpreter_Alert = (pRowsReaderBuffer ?? new Musoq.Generated.Interpreters.__MusoqFieldReader0.Alert()).__MusoqOwnTextRow();
                                Musoq.Generated.Interpreters.__MusoqFieldReader0.Alert? pRows = null;
                                try
                                {
                                    pRows = global::Musoq.Runtime.TolerantInterpretation.TryParse(_interpreter_Alert, r.Text, __musoqProgressContext, "Alert");
                                }
                                catch (global::Musoq.Schema.Interpreters.ParseException)
                                {
                                    pRows = null;
                                }

                                __op20Scope.Dispose();
                                pRowsReaderBuffer = pRows;
                                long __op22InputRows = 0L;
                                long __op22OutputRows = 0L;
                                var __op22Scope = profileRecorder?.BeginOperatorValue(__op22Handle) ?? OperatorProfileValueScope.None;
                                try
                                {
                                    if (pRows != null)
                                    {
                                        token.ThrowIfCancellationRequested();
                                        var p = pRows;
                                        __op22InputRows++;
                                        __op22OutputRows++;
                                        if (((Operators.SqlCompare<string, string>(p.Body, "hot", (string __sqlLeft, string __sqlRight) => (__sqlLeft == __sqlRight)))) == true)
                                        {
                                            var __op24Scope = profileRecorder?.BeginOperatorValue(__op24Handle) ?? OperatorProfileValueScope.None;
                                            if (group == null)
                                            {
                                                group = new ResultAggregateGroup();
                                                groupsToFinalize.Add(group);
                                            }

                                            __op24Scope.Dispose();
                                            group.__agg0.Count = checked(group.__agg0.Count + 1L);
                                            __op25OutputRows += 1;
                                        }
                                    }
                                }
                                finally
                                {
                                    __op22Scope.AddInputRows(__op22InputRows);
                                    __op22Scope.AddOutputRows(__op22OutputRows);
                                    __op22Scope.Dispose();
                                }
                            }
                        }
                    }
                    finally
                    {
                        __op19Scope.AddInputRows(__op19InputRows);
                        __op19Scope.AddOutputRows(__op19OutputRows);
                        __op19Scope.Dispose();
                    }

                    var __op27Scope = profileRecorder?.BeginOperatorValue(__op27Handle) ?? OperatorProfileValueScope.None;
                    OnPhaseChanged("compiled", QueryPhase.Select);
                    __op27Scope.Dispose();
                    long __op28InputRows = 0L;
                    long __op28OutputRows = 0L;
                    var __op28Scope = profileRecorder?.BeginOperatorValue(__op28Handle) ?? OperatorProfileValueScope.None;
                    try
                    {
                        foreach (var finalGroup in groupsToFinalize)
                        {
                            token.ThrowIfCancellationRequested();
                            __op28InputRows++;
                            __op28OutputRows++;
                            __op29OutputRows += 1;
                            yield return new ResultRow0(finalGroup.__agg0.Count);
                        }
                    }
                    finally
                    {
                        __op28Scope.AddInputRows(__op28InputRows);
                        __op28Scope.AddOutputRows(__op28OutputRows);
                        __op28Scope.Dispose();
                    }
                }
                finally
                {
                    if (__op25OutputRows > 0L)
                        profileRecorder?.AddOperatorOutputRows(__op25Handle, __op25OutputRows);
                    if (__op29OutputRows > 0L)
                        profileRecorder?.AddOperatorOutputRows(__op29Handle, __op29OutputRows);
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
    /// Generated interpreter for text schema 'Unit'.
    /// </summary>
    [global::System.Text.Json.Serialization.JsonConverter(typeof(global::Musoq.Plugins.JsonPayloadConverterFactory))]
    public sealed class Unit : TextInterpreterBase<Unit>, ITextInterpreterStatus<Unit>, IParserCompletionLayoutSource, global::Musoq.Plugins.IJsonPayload
    {
        public string? Value { get; set; }

        private static readonly global::Musoq.Schema.Interpreters.ParserCompletionLayout __musoqCompletionLayout = new(new string[] { "Value" });
        global::Musoq.Schema.Interpreters.ParserCompletionLayout global::Musoq.Schema.Interpreters.IParserCompletionLayoutSource.CompletionLayout => __musoqCompletionLayout;

        private System.Collections.Generic.IReadOnlySet<string>? __completedFieldNames;
        public bool IsFieldComplete(string name) => __completedFieldNames?.Contains(name) ?? true;
        protected override void AttachPartialFieldNames(Unit value, System.Collections.Generic.IReadOnlySet<string> completedFields)
        {
            value.__completedFieldNames = completedFields;
        }

        public void WriteJson(global::System.Text.Json.Utf8JsonWriter writer, global::System.Text.Json.JsonSerializerOptions? options = null)
        {
            writer.WriteStartObject();
            if (IsFieldComplete("Value"))
            {
                writer.WritePropertyName("Value");
                var fieldValue = this.Value;
                global::Musoq.Plugins.JsonPayloadWriter.Write(writer, in fieldValue, options);
            }

            writer.WriteEndObject();
        }

        public override string SchemaName => "Unit";

        public override Unit ParseAt(ReadOnlySpan<char> data, int offset)
        {
            var input = new global::Musoq.Schema.Interpreters.TextParseInput(data);
            return ((global::Musoq.Schema.Interpreters.ITextInterpreterStatus<Unit>)this).ReadAt(ref input, offset).GetValueOrThrow();
        }

        global::Musoq.Schema.Interpreters.ParseAttempt<Unit> global::Musoq.Schema.Interpreters.ITextInterpreterStatus<Unit>.ReadAt(ref global::Musoq.Schema.Interpreters.TextParseInput __musoqTextInput, int offset)
        {
            var data = __musoqTextInput.Text;
            Unit? __parsedValue = null;
            try
            {
                ParsePosition = offset;
                SetCurrentField(null);
                __parsedValue = new Unit();
                RecordParsedValue(__parsedValue);
                SetCurrentField("Value");
                var __musoqReadResult0 = base.ReadCharsStatus(data, 2, fieldName: "Value");
                if (!__musoqReadResult0.Succeeded)
                {
                    return global::Musoq.Schema.Interpreters.ParseAttempt<Unit>.Failed(__parsedValue, __musoqReadResult0.Failure!);
                }

                var _field5_Value = __musoqReadResult0.Value!;
                __parsedValue.Value = _field5_Value;
                base.RecordParsedFieldSlot(0);
                return global::Musoq.Schema.Interpreters.ParseAttempt<Unit>.Success(__parsedValue);
            }
            catch (global::Musoq.Schema.Interpreters.ParseException __parseFailure)
            {
                return global::Musoq.Schema.Interpreters.ParseAttempt<Unit>.Failed(__parsedValue, global::Musoq.Schema.Interpreters.ParseFailure.FromException(__parseFailure));
            }
        }
    }

    /// <summary>
    /// Generated interpreter for text schema 'Alert'.
    /// </summary>
    [global::System.Text.Json.Serialization.JsonConverter(typeof(global::Musoq.Plugins.JsonPayloadConverterFactory))]
    public sealed class Alert : TextInterpreterBase<Alert>, ITextInterpreterStatus<Alert>, IParserCompletionLayoutSource, global::Musoq.Plugins.IJsonPayload
    {
        public Unit[]? Samples { get; set; }
        public string? Body { get; set; }

        private static readonly global::Musoq.Schema.Interpreters.ParserCompletionLayout __musoqCompletionLayout = new(new string[] { "Samples", "Body" });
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
            if (IsFieldComplete("Samples"))
            {
                writer.WritePropertyName("Samples");
                var fieldValue = this.Samples;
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
                SetCurrentField("Samples");
                var _list__field7_Samples = new System.Collections.Generic.List<Unit>();
                var _interp__field7_Samples = new Unit();
                var _iteration__field7_Samples = 0;
                while (!IsAtEnd(data) && !LookaheadMatches(data, ";"))
                {
                    if (base.CheckRepeatIterationStatus("Samples", _iteration__field7_Samples++, 10000)is { } __musoqReadFailure1)
                    {
                        return global::Musoq.Schema.Interpreters.ParseAttempt<Alert>.Failed(__parsedValue, __musoqReadFailure1);
                    }

                    var _startPos__field7_Samples = ParsePosition;
                    var __musoqReadResult0 = base.ParseNestedStatus(_interp__field7_Samples, ref __musoqTextInput, "Samples");
                    if (!__musoqReadResult0.Succeeded)
                    {
                        return global::Musoq.Schema.Interpreters.ParseAttempt<Alert>.Failed(__parsedValue, __musoqReadResult0.Failure!);
                    }

                    var _item__field7_Samples = __musoqReadResult0.Value!;
                    if (base.CheckRepeatProgressStatus("Samples", _startPos__field7_Samples)is { } __musoqReadFailure2)
                    {
                        return global::Musoq.Schema.Interpreters.ParseAttempt<Alert>.Failed(__parsedValue, __musoqReadFailure2);
                    }

                    _list__field7_Samples.Add(_item__field7_Samples);
                }

                if (LookaheadMatches(data, ";"))
                {
                    ParsePosition += 1;
                }

                var _field7_Samples = _list__field7_Samples.ToArray();
                __parsedValue.Samples = _field7_Samples;
                base.RecordParsedFieldSlot(0);
                SetCurrentField("Body");
                var __musoqReadResult3 = base.ReadRestStatus(data, fieldName: "Body");
                if (!__musoqReadResult3.Succeeded)
                {
                    return global::Musoq.Schema.Interpreters.ParseAttempt<Alert>.Failed(__parsedValue, __musoqReadResult3.Failure!);
                }

                var _field4_Body = __musoqReadResult3.Value!;
                __parsedValue.Body = _field4_Body;
                base.RecordParsedFieldSlot(1);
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
            public Unit[]? Samples { get; set; }
            public string? Body { get; set; }

            private static readonly global::Musoq.Schema.Interpreters.ParserCompletionLayout __musoqCompletionLayout = new(new string[] { "Samples", "Body" });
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
                if (IsFieldComplete("Samples"))
                {
                    writer.WritePropertyName("Samples");
                    var fieldValue = this.Samples;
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
                    SetCurrentField("Samples");
                    var _iteration__field7_Samples = 0;
                    while (!IsAtEnd(data) && !LookaheadMatches(data, ";"))
                    {
                        if (base.CheckRepeatIterationStatus("Samples", _iteration__field7_Samples++, 10000)is { } __musoqReadFailure1)
                        {
                            return global::Musoq.Schema.Interpreters.ParseAttempt<Alert>.Failed(__parsedValue, __musoqReadFailure1);
                        }

                        var _startPos__field7_Samples = ParsePosition;
                        if ((uint)ParsePosition <= (uint)data.Length && 2 <= data.Length - ParsePosition)
                            ParsePosition += 2;
                        else
                        {
                            var __musoqReadResult0 = base.ParseNestedStatus(new Unit(), ref __musoqTextInput, "Samples");
                            if (!__musoqReadResult0.Succeeded)
                            {
                                return global::Musoq.Schema.Interpreters.ParseAttempt<Alert>.Failed(__parsedValue, __musoqReadResult0.Failure!);
                            }

                            var _item__field7_Samples = __musoqReadResult0.Value!;
                        }

                        if (base.CheckRepeatProgressStatus("Samples", _startPos__field7_Samples)is { } __musoqReadFailure2)
                        {
                            return global::Musoq.Schema.Interpreters.ParseAttempt<Alert>.Failed(__parsedValue, __musoqReadFailure2);
                        }
                    }

                    if (LookaheadMatches(data, ";"))
                    {
                        ParsePosition += 1;
                    }

                    SetCurrentField("Body");
                    var __musoqReadResult3 = base.ReadRestStatus(data, fieldName: "Body");
                    if (!__musoqReadResult3.Succeeded)
                    {
                        return global::Musoq.Schema.Interpreters.ParseAttempt<Alert>.Failed(__parsedValue, __musoqReadResult3.Failure!);
                    }

                    var _field4_Body = __musoqReadResult3.Value!;
                    __parsedValue.Body = _field4_Body;
                    base.RecordParsedFieldSlot(1);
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
