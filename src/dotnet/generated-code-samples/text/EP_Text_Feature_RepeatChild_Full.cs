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
  PhysicalProject [p.Body as p.Body]
    PhysicalNestedLoopApply [Cross]
      PhysicalSchemaScan [#perf.rows() as r]
      PhysicalInterpretSource [#Alert(r.Text) as p] [fresh text result] [text fields: Samples=Discard]
  PhysicalProject [AggRef(rp.Count(*)) as rp.Count(*)]
    PhysicalSingleKeyAggregate [key: 1 (Int16)] [aggs: Count(*)]
      PhysicalFilter [(rp.p.Body = 'hot')]
        PhysicalCteRef [rp as rp]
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
    Generated [Statement0Row0]
      p.Body: string <- field p_Body
    TableRow [rp]
      p.Body: string <- field p_Body
    AggregateGroup [Statement1AggregateGroup; keys: 0; typed aggs: 1]
    Generated [Statement1Row0]
      rp.Count(*): long <- field rp_Count___
    TableRow [rpScore]
      rp.Count(*): long <- field rp_Count___
    Generated [ResultRow0]
      Hits: long <- field Hits

  Body
    PhaseBoundary [Begin]
    PhaseBoundary [From]
    SourceScan [r: PerformanceRow] -> statement0_rRows
    CreateTable [statement0: Statement0Row0]
    PhaseBoundary [Where]
    ChunkedForEach [r in statement0_rRows]
      InterpretSource [Alert.TryParse(r.Text) -> statement0_pRows]
      ScalarForEach [p in statement0_pRows]
        AppendRow [statement0 <- Statement0Row0(p.Body: p.Body)]
    StoreTable [statement0 -> _cteRowResults.Slot0: List<Statement0Row0>]
    CreateTable [statement1: Statement1Row0]
    CreateAggregateContext [statement1RootGroup, statement1Group, statement1GroupsToFinalize; typed: Statement1AggregateGroup]
    ForEach [rp in _cteRowResults.Slot0]
      If [(rp.p.Body = 'hot')]
        EnsureAggregateGroup [statement1Group; typed: Statement1AggregateGroup]
        TypedAggregateSet [Set(statement1Group.__agg0)]
    EnsureCapacity [statement1 <- statement1GroupsToFinalize.Count]
    ForEach [statement1FinalGroup in statement1GroupsToFinalize]
      AppendRow [statement1 <- Statement1Row0(rp.Count(*): rp.Count(*))]
    StoreTable [statement1 -> _cteRowResults.Slot1: List<Statement1Row0>]
    BeginResult [result: ResultRow0 from ResultRow0]
    PhaseBoundary [Select]
    ForEach [rpScore in _cteRowResults.Slot1]
      EmitRow [result <- ResultRow0(Hits: rpScore.rp.Count(*))]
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
        private static readonly Column[] __columns_compiled_statement0_1 = new Column[]
        {
            new Column("p.Body", typeof(string), 0)
        };
        private static readonly Column[] __columns_compiled_statement1_2 = new Column[]
        {
            new Column("rp.Count(*)", typeof(long), 0)
        };
        private static readonly Column[] __columns_compiled_result_3 = new Column[]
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
            var __musoqProgressContext = global::Musoq.Runtime.TolerantInterpretation.Bind(queryContext);
            Action<string, QueryPhase> OnPhaseChanged = queryContext.NotifyPhaseChanged;
            DataSourceEventHandler OnDataSourceProgress = queryContext.NotifyDataSourceProgress;
            QueryProgressEventHandler OnQueryProgress = queryContext.QueryProgress;
            try
            {
                var _cteRowResults = new CteRowResults();
                ScriptParameterBinder.ValidateNoParameters(queryContext.TypedParameters);
                OnPhaseChanged("compiled", QueryPhase.Begin);
                OnPhaseChanged("compiled", QueryPhase.From);
                OnPhaseChanged("compiled", QueryPhase.Where);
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

                    Statement1Row0 rpScore = __storedTable1Rows[__storedTable1Index];
                    yield return new ResultRow0(rpScore.rp_Count___);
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
                var _cteRowResults = new CteRowResults();
                ScriptParameterBinder.ValidateNoParameters(queryContext.TypedParameters);
                var __op20Handle = profileRecorder?.GetOperatorHandle("op20", "PhaseBoundary") ?? OperatorProfileHandle.None;
                var __op21Handle = profileRecorder?.GetOperatorHandle("op21", "PhaseBoundary") ?? OperatorProfileHandle.None;
                var __op24Handle = profileRecorder?.GetOperatorHandle("op24", "PhaseBoundary") ?? OperatorProfileHandle.None;
                var __op41Handle = profileRecorder?.GetOperatorHandle("op41", "PhaseBoundary") ?? OperatorProfileHandle.None;
                var __op42Handle = profileRecorder?.GetOperatorHandle("op42", "ForEach") ?? OperatorProfileHandle.None;
                var __op43Handle = profileRecorder?.GetOperatorHandle("op43", "EmitRow") ?? OperatorProfileHandle.None;
                long __op43OutputRows = 0L;
                try
                {
                    var __op20Scope = profileRecorder?.BeginOperatorValue(__op20Handle) ?? OperatorProfileValueScope.None;
                    OnPhaseChanged("compiled", QueryPhase.Begin);
                    __op20Scope.Dispose();
                    var __op21Scope = profileRecorder?.BeginOperatorValue(__op21Handle) ?? OperatorProfileValueScope.None;
                    OnPhaseChanged("compiled", QueryPhase.From);
                    __op21Scope.Dispose();
                    var __op24Scope = profileRecorder?.BeginOperatorValue(__op24Handle) ?? OperatorProfileValueScope.None;
                    OnPhaseChanged("compiled", QueryPhase.Where);
                    __op24Scope.Dispose();
                    _cteRowResults.Slot0 = BuildCte0(provider, sourceRuntimeSettingsBySourceContextId, sourceExecutionPlans, logger, token, __musoqProgressContext, OnDataSourceProgress, OnQueryProgress, OnPhaseChanged, profileRecorder, _cteRowResults);
                    _cteRowResults.Slot1 = BuildCte1(provider, sourceRuntimeSettingsBySourceContextId, sourceExecutionPlans, logger, token, __musoqProgressContext, OnDataSourceProgress, OnQueryProgress, OnPhaseChanged, profileRecorder, _cteRowResults);
                    var __op41Scope = profileRecorder?.BeginOperatorValue(__op41Handle) ?? OperatorProfileValueScope.None;
                    OnPhaseChanged("compiled", QueryPhase.Select);
                    __op41Scope.Dispose();
                    long __op42InputRows = 0L;
                    long __op42OutputRows = 0L;
                    var __op42Scope = profileRecorder?.BeginOperatorValue(__op42Handle) ?? OperatorProfileValueScope.None;
                    try
                    {
                        var __storedTable1Rows = _cteRowResults.Slot1;
                        for (int __storedTable1Index = 0; __storedTable1Index < __storedTable1Rows.Count; ++__storedTable1Index)
                        {
                            if ((__storedTable1Index & 1023) == 0)
                            {
                                token.ThrowIfCancellationRequested();
                            }

                            Statement1Row0 rpScore = __storedTable1Rows[__storedTable1Index];
                            __op42InputRows++;
                            __op42OutputRows++;
                            __op43OutputRows += 1;
                            yield return new ResultRow0(rpScore.rp_Count___);
                        }
                    }
                    finally
                    {
                        __op42Scope.AddInputRows(__op42InputRows);
                        __op42Scope.AddOutputRows(__op42OutputRows);
                        __op42Scope.Dispose();
                    }
                }
                finally
                {
                    if (__op43OutputRows > 0L)
                        profileRecorder?.AddOperatorOutputRows(__op43Handle, __op43OutputRows);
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
                            var _interpreter_Alert = new Musoq.Generated.Interpreters.__MusoqFieldReader0.Alert().__MusoqOwnTextRow();
                            Musoq.Generated.Interpreters.__MusoqFieldReader0.Alert? statement0_pRows = null;
                            try
                            {
                                statement0_pRows = global::Musoq.Runtime.TolerantInterpretation.TryParse(_interpreter_Alert, r.Text, __musoqProgressContext, "Alert");
                            }
                            catch (global::Musoq.Schema.Interpreters.ParseException)
                            {
                                statement0_pRows = null;
                            }

                            if (statement0_pRows != null)
                            {
                                token.ThrowIfCancellationRequested();
                                var p = statement0_pRows;
                                statement0.Add(new Statement0Row0(p.Body));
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
                            var _interpreter_Alert = new Musoq.Generated.Interpreters.__MusoqFieldReader0.Alert().__MusoqOwnTextRow();
                            Musoq.Generated.Interpreters.__MusoqFieldReader0.Alert? statement0_pRows = null;
                            try
                            {
                                statement0_pRows = global::Musoq.Runtime.TolerantInterpretation.TryParse(_interpreter_Alert, r.Text, __musoqProgressContext, "Alert");
                            }
                            catch (global::Musoq.Schema.Interpreters.ParseException)
                            {
                                statement0_pRows = null;
                            }

                            if (statement0_pRows != null)
                            {
                                token.ThrowIfCancellationRequested();
                                var p = statement0_pRows;
                                statement0.Add(new Statement0Row0(p.Body));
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
                    var _interpreter_Alert = new Musoq.Generated.Interpreters.__MusoqFieldReader0.Alert().__MusoqOwnTextRow();
                    Musoq.Generated.Interpreters.__MusoqFieldReader0.Alert? statement0_pRows = null;
                    try
                    {
                        statement0_pRows = global::Musoq.Runtime.TolerantInterpretation.TryParse(_interpreter_Alert, r.Text, __musoqProgressContext, "Alert");
                    }
                    catch (global::Musoq.Schema.Interpreters.ParseException)
                    {
                        statement0_pRows = null;
                    }

                    if (statement0_pRows != null)
                    {
                        token.ThrowIfCancellationRequested();
                        var p = statement0_pRows;
                        statement0.Add(new Statement0Row0(p.Body));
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

                Statement0Row0 rp = __storedTable0Rows[__storedTable0Index];
                if (((Operators.SqlCompare<string, string>(rp.p_Body, "hot", (string __sqlLeft, string __sqlRight) => (__sqlLeft == __sqlRight)))) == true)
                {
                    if (statement1Group == null)
                    {
                        statement1Group = new Statement1AggregateGroup();
                        statement1GroupsToFinalize.Add(statement1Group);
                    }

                    statement1Group.__agg0.Count = checked(statement1Group.__agg0.Count + 1L);
                }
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
                var __op22Handle = profileRecorder?.GetOperatorHandle("op22", "SourceScan") ?? OperatorProfileHandle.None;
                var __op23Handle = profileRecorder?.GetOperatorHandle("op23", "CreateTable") ?? OperatorProfileHandle.None;
                var __op25Handle = profileRecorder?.GetOperatorHandle("op25", "ChunkedForEach") ?? OperatorProfileHandle.None;
                var __op26Handle = profileRecorder?.GetOperatorHandle("op26", "InterpretSource") ?? OperatorProfileHandle.None;
                var __op27Handle = profileRecorder?.GetOperatorHandle("op27", "ScalarForEach") ?? OperatorProfileHandle.None;
                var __op28Handle = profileRecorder?.GetOperatorHandle("op28", "AppendRow") ?? OperatorProfileHandle.None;
                long __op28OutputRows = 0L;
                var __op22Scope = profileRecorder?.BeginOperatorValue(__op22Handle) ?? OperatorProfileValueScope.None;
                var __statement0_rSchema = provider.GetSchema("#perf");
                var statement0_rRowsProfile = profileRecorder?.CreateSourceRecorder("r");
                var statement0_rRowsSource = SourceInvocation<Musoq.Benchmarks.Scenarios.PerformanceRow>.Open(__statement0_rSchema, "rows", new SourceExecutionContext("r:1", sourceExecutionPlans["r:1"], token, __schemaColumns_compiled_r_0, sourceRuntimeSettingsBySourceContextId["r:1"], logger, OnDataSourceProgress, statement0_rRowsProfile == null ? SourceDiagnostics.None : statement0_rRowsProfile.CreateDiagnostics()) { WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["r:1"].Identity) }, global::Musoq.Schema.SourceArguments.Empty);
                var statement0_rRows = statement0_rRowsProfile == null ? __musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Benchmarks.Scenarios.PerformanceRow>(statement0_rRowsSource.Chunks, __musoqProgressContext, "r:1") : statement0_rRowsSource.Chunks : ProfiledChunkedEnumerable<Musoq.Benchmarks.Scenarios.PerformanceRow>.Create(__musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Benchmarks.Scenarios.PerformanceRow>(statement0_rRowsSource.Chunks, __musoqProgressContext, "r:1") : statement0_rRowsSource.Chunks, statement0_rRowsProfile);
                __op22Scope.Dispose();
                var __op23Scope = profileRecorder?.BeginOperatorValue(__op23Handle) ?? OperatorProfileValueScope.None;
                var statement0 = new List<Statement0Row0>();
                __op23Scope.Dispose();
                long __op25InputRows = 0L;
                long __op25OutputRows = 0L;
                var __op25Scope = profileRecorder?.BeginOperatorValue(__op25Handle) ?? OperatorProfileValueScope.None;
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
                                    __op25InputRows++;
                                    __op25OutputRows++;
                                    var __op26Scope = profileRecorder?.BeginOperatorValue(__op26Handle) ?? OperatorProfileValueScope.None;
                                    var _interpreter_Alert = new Musoq.Generated.Interpreters.__MusoqFieldReader0.Alert().__MusoqOwnTextRow();
                                    Musoq.Generated.Interpreters.__MusoqFieldReader0.Alert? statement0_pRows = null;
                                    try
                                    {
                                        statement0_pRows = global::Musoq.Runtime.TolerantInterpretation.TryParse(_interpreter_Alert, r.Text, __musoqProgressContext, "Alert");
                                    }
                                    catch (global::Musoq.Schema.Interpreters.ParseException)
                                    {
                                        statement0_pRows = null;
                                    }

                                    __op26Scope.Dispose();
                                    long __op27InputRows = 0L;
                                    long __op27OutputRows = 0L;
                                    var __op27Scope = profileRecorder?.BeginOperatorValue(__op27Handle) ?? OperatorProfileValueScope.None;
                                    try
                                    {
                                        if (statement0_pRows != null)
                                        {
                                            token.ThrowIfCancellationRequested();
                                            var p = statement0_pRows;
                                            __op27InputRows++;
                                            __op27OutputRows++;
                                            statement0.Add(new Statement0Row0(p.Body));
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
                                    __op25InputRows++;
                                    __op25OutputRows++;
                                    var __op26Scope = profileRecorder?.BeginOperatorValue(__op26Handle) ?? OperatorProfileValueScope.None;
                                    var _interpreter_Alert = new Musoq.Generated.Interpreters.__MusoqFieldReader0.Alert().__MusoqOwnTextRow();
                                    Musoq.Generated.Interpreters.__MusoqFieldReader0.Alert? statement0_pRows = null;
                                    try
                                    {
                                        statement0_pRows = global::Musoq.Runtime.TolerantInterpretation.TryParse(_interpreter_Alert, r.Text, __musoqProgressContext, "Alert");
                                    }
                                    catch (global::Musoq.Schema.Interpreters.ParseException)
                                    {
                                        statement0_pRows = null;
                                    }

                                    __op26Scope.Dispose();
                                    long __op27InputRows = 0L;
                                    long __op27OutputRows = 0L;
                                    var __op27Scope = profileRecorder?.BeginOperatorValue(__op27Handle) ?? OperatorProfileValueScope.None;
                                    try
                                    {
                                        if (statement0_pRows != null)
                                        {
                                            token.ThrowIfCancellationRequested();
                                            var p = statement0_pRows;
                                            __op27InputRows++;
                                            __op27OutputRows++;
                                            statement0.Add(new Statement0Row0(p.Body));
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
                            __op25InputRows++;
                            __op25OutputRows++;
                            var __op26Scope = profileRecorder?.BeginOperatorValue(__op26Handle) ?? OperatorProfileValueScope.None;
                            var _interpreter_Alert = new Musoq.Generated.Interpreters.__MusoqFieldReader0.Alert().__MusoqOwnTextRow();
                            Musoq.Generated.Interpreters.__MusoqFieldReader0.Alert? statement0_pRows = null;
                            try
                            {
                                statement0_pRows = global::Musoq.Runtime.TolerantInterpretation.TryParse(_interpreter_Alert, r.Text, __musoqProgressContext, "Alert");
                            }
                            catch (global::Musoq.Schema.Interpreters.ParseException)
                            {
                                statement0_pRows = null;
                            }

                            __op26Scope.Dispose();
                            long __op27InputRows = 0L;
                            long __op27OutputRows = 0L;
                            var __op27Scope = profileRecorder?.BeginOperatorValue(__op27Handle) ?? OperatorProfileValueScope.None;
                            try
                            {
                                if (statement0_pRows != null)
                                {
                                    token.ThrowIfCancellationRequested();
                                    var p = statement0_pRows;
                                    __op27InputRows++;
                                    __op27OutputRows++;
                                    statement0.Add(new Statement0Row0(p.Body));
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
                    __op25Scope.AddInputRows(__op25InputRows);
                    __op25Scope.AddOutputRows(__op25OutputRows);
                    __op25Scope.Dispose();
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
                var __op34Handle = profileRecorder?.GetOperatorHandle("op34", "EnsureAggregateGroup") ?? OperatorProfileHandle.None;
                var __op35Handle = profileRecorder?.GetOperatorHandle("op35", "TypedAggregateSet") ?? OperatorProfileHandle.None;
                var __op36Handle = profileRecorder?.GetOperatorHandle("op36", "EnsureCapacity") ?? OperatorProfileHandle.None;
                var __op37Handle = profileRecorder?.GetOperatorHandle("op37", "ForEach") ?? OperatorProfileHandle.None;
                var __op38Handle = profileRecorder?.GetOperatorHandle("op38", "AppendRow") ?? OperatorProfileHandle.None;
                long __op35OutputRows = 0L;
                long __op38OutputRows = 0L;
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

                        Statement0Row0 rp = __storedTable0Rows[__storedTable0Index];
                        __op32InputRows++;
                        __op32OutputRows++;
                        if (((Operators.SqlCompare<string, string>(rp.p_Body, "hot", (string __sqlLeft, string __sqlRight) => (__sqlLeft == __sqlRight)))) == true)
                        {
                            var __op34Scope = profileRecorder?.BeginOperatorValue(__op34Handle) ?? OperatorProfileValueScope.None;
                            if (statement1Group == null)
                            {
                                statement1Group = new Statement1AggregateGroup();
                                statement1GroupsToFinalize.Add(statement1Group);
                            }

                            __op34Scope.Dispose();
                            statement1Group.__agg0.Count = checked(statement1Group.__agg0.Count + 1L);
                            __op35OutputRows += 1;
                        }
                    }
                }
                finally
                {
                    __op32Scope.AddInputRows(__op32InputRows);
                    __op32Scope.AddOutputRows(__op32OutputRows);
                    __op32Scope.Dispose();
                }

                var __op36Scope = profileRecorder?.BeginOperatorValue(__op36Handle) ?? OperatorProfileValueScope.None;
                try
                {
                    statement1.EnsureCapacity(statement1GroupsToFinalize.Count);
                }
                finally
                {
                    __op36Scope.Dispose();
                }

                long __op37InputRows = 0L;
                long __op37OutputRows = 0L;
                var __op37Scope = profileRecorder?.BeginOperatorValue(__op37Handle) ?? OperatorProfileValueScope.None;
                try
                {
                    foreach (var statement1FinalGroup in statement1GroupsToFinalize)
                    {
                        token.ThrowIfCancellationRequested();
                        __op37InputRows++;
                        __op37OutputRows++;
                        statement1.Add(new Statement1Row0(statement1FinalGroup.__agg0.Count));
                        __op38OutputRows += 1;
                    }
                }
                finally
                {
                    __op37Scope.AddInputRows(__op37InputRows);
                    __op37Scope.AddOutputRows(__op37OutputRows);
                    __op37Scope.Dispose();
                }

                if (__op35OutputRows > 0L)
                    profileRecorder?.AddOperatorOutputRows(__op35Handle, __op35OutputRows);
                if (__op38OutputRows > 0L)
                    profileRecorder?.AddOperatorOutputRows(__op38Handle, __op38OutputRows);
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
            public string p_Body { get; }

            public Statement0Row0(string __value0)
            {
                p_Body = __value0;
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
            public long rp_Count___ { get; }

            public Statement1Row0(long __value0)
            {
                rp_Count___ = __value0;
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
