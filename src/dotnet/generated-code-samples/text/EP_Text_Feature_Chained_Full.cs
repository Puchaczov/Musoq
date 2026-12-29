// === Parsed Query ===
/*
text Envelope { Code: until '::', Data: rest }; text DataLine { Detail: rest }; select Count(*) as Hits from perf.rows() r cross apply Parse<Envelope>(r.Text) p outer apply TryParse<DataLine>(p.Data) d where p.Code = 'HEAT' and d.Detail is not null
*/

// === Logical Plan ===
/*
MultiStatement
  Project [r.Text as r.Text, p.Code as p.Code, p.Data as p.Data]
    Apply [Cross]
      SchemaScan [#perf.rows() as r]
      InterpretSource [#Envelope(r.Text) as p]
  Project [rp.r.Text as r.Text, rp.p.Code as p.Code, rp.p.Data as p.Data, d.Detail as d.Detail]
    Apply [Outer]
      CteRef [rp as rp]
      InterpretSource [#DataLine(rp.p.Data) as d]
  Project [1 as 1, AggRef(rpd.Count(*)) as rpd.Count(*)]
    Aggregate [keys: 1] [aggs: Count(*)]
      Filter [((rpd.p.Code = 'HEAT') AND rpd.d.Detail IS NOT NULL)]
        CteRef [rpd as rpd]
  Project [rpd.Count(*) as Hits]
    CteRef [rpdScore as rpdScore]
*/

// === Physical Plan ===
/*
PhysicalMultiStatement
  PhysicalProject [p.Code as p.Code, p.Data as p.Data]
    PhysicalNestedLoopApply [Cross]
      PhysicalSchemaScan [#perf.rows() as r]
      PhysicalInterpretSource [#Envelope(r.Text) as p] [reusable scalar reader]
  PhysicalProject [AggRef(rpd.Count(*)) as rpd.Count(*)]
    PhysicalSingleKeyAggregate [key: 1 (Int16)] [aggs: Count(*)]
      PhysicalFilter [((rp.p.Code = 'HEAT') AND d.Detail IS NOT NULL)]
        PhysicalNestedLoopApply [Cross]
          PhysicalCteRef [rp as rp]
          PhysicalInterpretSource [#DataLine(rp.p.Data) as d] [reusable scalar reader]
  PhysicalProject [rpd.Count(*) as Hits]
    PhysicalCteRef [rpdScore as rpdScore]
*/

// === Execution Plan ===
/*
ExecutionPlan [compiled]
  Shapes
    SourceEntity [r: PerformanceRow]
      Text: string <- property Text
    SourceEntity [p: object]
      Code: string <- property Code
      Data: string <- property Data
    Generated [Statement0Row0]
      p.Code: string <- field p_Code
      p.Data: string <- field p_Data
    TableRow [rp]
      p.Code: string <- field p_Code
      p.Data: string <- field p_Data
    SourceEntity [d: object]
      Detail: string <- property Detail
    AggregateGroup [Statement1AggregateGroup; keys: 0; typed aggs: 1]
    Generated [Statement1Row0]
      rpd.Count(*): long <- field rpd_Count___
    TableRow [rpdScore]
      rpd.Count(*): long <- field rpd_Count___
    Generated [ResultRow0]
      Hits: long <- field Hits

  Body
    PhaseBoundary [Begin]
    PhaseBoundary [From]
    SourceScan [r: PerformanceRow] -> statement0_rRows
    Let [statement0_pRowsReaderBuffer: object = NULL]
    CreateTable [statement0: Statement0Row0]
    PhaseBoundary [Where]
    ChunkedForEach [r in statement0_rRows]
      InterpretSource [Envelope.Parse(r.Text) -> statement0_pRows]
      Assign [statement0_pRowsReaderBuffer = statement0_pRows]
      ScalarForEach [p in statement0_pRows]
        AppendRow [statement0 <- Statement0Row0(p.Code: p.Code, p.Data: p.Data)]
    StoreTable [statement0 -> _cteRowResults.Slot0: List<Statement0Row0>]
    Let [statement1_dRowsReaderBuffer: object = NULL]
    CreateTable [statement1: Statement1Row0]
    CreateAggregateContext [statement1RootGroup, statement1Group, statement1GroupsToFinalize; typed: Statement1AggregateGroup]
    ForEach [rp in _cteRowResults.Slot0]
      InterpretSource [DataLine.TryParse(rp.p.Data) -> statement1_dRows]
      Assign [statement1_dRowsReaderBuffer = statement1_dRows]
      ScalarForEach [d in statement1_dRows]
        If [((rp.p.Code = 'HEAT') AND d.Detail IS NOT NULL)]
          EnsureAggregateGroup [statement1Group; typed: Statement1AggregateGroup]
          TypedAggregateSet [Set(statement1Group.__agg0)]
    EnsureCapacity [statement1 <- statement1GroupsToFinalize.Count]
    ForEach [statement1FinalGroup in statement1GroupsToFinalize]
      AppendRow [statement1 <- Statement1Row0(rpd.Count(*): rpd.Count(*))]
    StoreTable [statement1 -> _cteRowResults.Slot1: List<Statement1Row0>]
    BeginResult [result: ResultRow0 from ResultRow0]
    PhaseBoundary [Select]
    ForEach [rpdScore in _cteRowResults.Slot1]
      EmitRow [result <- ResultRow0(Hits: rpdScore.rpd.Count(*))]
    CompleteResult [result: ResultRow0 <- ResultRow0]
*/

// === Generated C# ===

// === SyntaxTree:  ===
namespace Sample_EP_Text_Feature_Chained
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
            new Column("p.Code", typeof(string), 0),
            new Column("p.Data", typeof(string), 1)
        };
        private static readonly Column[] __columns_compiled_statement1_2 = new Column[]
        {
            new Column("rpd.Count(*)", typeof(long), 0)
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

                    Statement1Row0 rpdScore = __storedTable1Rows[__storedTable1Index];
                    yield return new ResultRow0(rpdScore.rpd_Count___);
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
                var __op24Handle = profileRecorder?.GetOperatorHandle("op24", "PhaseBoundary") ?? OperatorProfileHandle.None;
                var __op25Handle = profileRecorder?.GetOperatorHandle("op25", "PhaseBoundary") ?? OperatorProfileHandle.None;
                var __op29Handle = profileRecorder?.GetOperatorHandle("op29", "PhaseBoundary") ?? OperatorProfileHandle.None;
                var __op51Handle = profileRecorder?.GetOperatorHandle("op51", "PhaseBoundary") ?? OperatorProfileHandle.None;
                var __op52Handle = profileRecorder?.GetOperatorHandle("op52", "ForEach") ?? OperatorProfileHandle.None;
                var __op53Handle = profileRecorder?.GetOperatorHandle("op53", "EmitRow") ?? OperatorProfileHandle.None;
                long __op53OutputRows = 0L;
                try
                {
                    var __op24Scope = profileRecorder?.BeginOperatorValue(__op24Handle) ?? OperatorProfileValueScope.None;
                    OnPhaseChanged("compiled", QueryPhase.Begin);
                    __op24Scope.Dispose();
                    var __op25Scope = profileRecorder?.BeginOperatorValue(__op25Handle) ?? OperatorProfileValueScope.None;
                    OnPhaseChanged("compiled", QueryPhase.From);
                    __op25Scope.Dispose();
                    var __op29Scope = profileRecorder?.BeginOperatorValue(__op29Handle) ?? OperatorProfileValueScope.None;
                    OnPhaseChanged("compiled", QueryPhase.Where);
                    __op29Scope.Dispose();
                    _cteRowResults.Slot0 = BuildCte0(provider, sourceRuntimeSettingsBySourceContextId, sourceExecutionPlans, logger, token, __musoqProgressContext, OnDataSourceProgress, OnQueryProgress, OnPhaseChanged, profileRecorder, _cteRowResults);
                    _cteRowResults.Slot1 = BuildCte1(provider, sourceRuntimeSettingsBySourceContextId, sourceExecutionPlans, logger, token, __musoqProgressContext, OnDataSourceProgress, OnQueryProgress, OnPhaseChanged, profileRecorder, _cteRowResults);
                    var __op51Scope = profileRecorder?.BeginOperatorValue(__op51Handle) ?? OperatorProfileValueScope.None;
                    OnPhaseChanged("compiled", QueryPhase.Select);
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

                            Statement1Row0 rpdScore = __storedTable1Rows[__storedTable1Index];
                            __op52InputRows++;
                            __op52OutputRows++;
                            __op53OutputRows += 1;
                            yield return new ResultRow0(rpdScore.rpd_Count___);
                        }
                    }
                    finally
                    {
                        __op52Scope.AddInputRows(__op52InputRows);
                        __op52Scope.AddOutputRows(__op52OutputRows);
                        __op52Scope.Dispose();
                    }
                }
                finally
                {
                    if (__op53OutputRows > 0L)
                        profileRecorder?.AddOperatorOutputRows(__op53Handle, __op53OutputRows);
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
            Musoq.Generated.Interpreters.Envelope statement0_pRowsReaderBuffer = null;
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
                            var _interpreter_Envelope = (statement0_pRowsReaderBuffer ?? new Musoq.Generated.Interpreters.Envelope()).__MusoqOwnTextRow();
                            var statement0_pRows = global::Musoq.Schema.Interpreters.InterpretationStatus.ParseText(_interpreter_Envelope, r.Text);
                            statement0_pRowsReaderBuffer = statement0_pRows;
                            if (statement0_pRows != null)
                            {
                                token.ThrowIfCancellationRequested();
                                var p = statement0_pRows;
                                statement0.Add(new Statement0Row0(p.Code, p.Data));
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
                            var _interpreter_Envelope = (statement0_pRowsReaderBuffer ?? new Musoq.Generated.Interpreters.Envelope()).__MusoqOwnTextRow();
                            var statement0_pRows = global::Musoq.Schema.Interpreters.InterpretationStatus.ParseText(_interpreter_Envelope, r.Text);
                            statement0_pRowsReaderBuffer = statement0_pRows;
                            if (statement0_pRows != null)
                            {
                                token.ThrowIfCancellationRequested();
                                var p = statement0_pRows;
                                statement0.Add(new Statement0Row0(p.Code, p.Data));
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
                    var _interpreter_Envelope = (statement0_pRowsReaderBuffer ?? new Musoq.Generated.Interpreters.Envelope()).__MusoqOwnTextRow();
                    var statement0_pRows = global::Musoq.Schema.Interpreters.InterpretationStatus.ParseText(_interpreter_Envelope, r.Text);
                    statement0_pRowsReaderBuffer = statement0_pRows;
                    if (statement0_pRows != null)
                    {
                        token.ThrowIfCancellationRequested();
                        var p = statement0_pRows;
                        statement0.Add(new Statement0Row0(p.Code, p.Data));
                    }
                }
            }

            return statement0;
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        private static List<Statement1Row0> BuildCte1(Musoq.Schema.ISchemaProvider provider, IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> sourceRuntimeSettingsBySourceContextId, IReadOnlyDictionary<string, SourceExecutionPlan> sourceExecutionPlans, Microsoft.Extensions.Logging.ILogger logger, CancellationToken token, QueryRunContext? __musoqProgressContext, Musoq.Schema.DataSourceEventHandler OnDataSourceProgress, Musoq.Runtime.QueryProgressEventHandler OnQueryProgress, Action<string, QueryPhase> OnPhaseChanged, CteRowResults _cteRowResults)
        {
            Musoq.Generated.Interpreters.DataLine statement1_dRowsReaderBuffer = null;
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
                var _interpreter_DataLine = (statement1_dRowsReaderBuffer ?? new Musoq.Generated.Interpreters.DataLine()).__MusoqOwnTextRow();
                Musoq.Generated.Interpreters.DataLine? statement1_dRows = null;
                try
                {
                    statement1_dRows = _interpreter_DataLine.__MusoqTryReadRow(rp.p_Data, __musoqProgressContext);
                }
                catch (global::Musoq.Schema.Interpreters.ParseException)
                {
                    statement1_dRows = null;
                }

                statement1_dRowsReaderBuffer = statement1_dRows;
                if (statement1_dRows != null)
                {
                    token.ThrowIfCancellationRequested();
                    var d = statement1_dRows;
                    if (((((bool?)((Operators.SqlCompare<string, string>(rp.p_Code, "HEAT", (string __sqlLeft, string __sqlRight) => (__sqlLeft == __sqlRight))))) switch
                    {
                        false => (bool?)false,
                        true => (bool?)(d.Detail != null),
                        _ => (bool?)(d.Detail != null) & (bool?)null
                    })) == true)
                    {
                        if (statement1Group == null)
                        {
                            statement1Group = new Statement1AggregateGroup();
                            statement1GroupsToFinalize.Add(statement1Group);
                        }

                        statement1Group.__agg0.Count = checked(statement1Group.__agg0.Count + 1L);
                    }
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
                var __op26Handle = profileRecorder?.GetOperatorHandle("op26", "SourceScan") ?? OperatorProfileHandle.None;
                var __op28Handle = profileRecorder?.GetOperatorHandle("op28", "CreateTable") ?? OperatorProfileHandle.None;
                var __op30Handle = profileRecorder?.GetOperatorHandle("op30", "ChunkedForEach") ?? OperatorProfileHandle.None;
                var __op31Handle = profileRecorder?.GetOperatorHandle("op31", "InterpretSource") ?? OperatorProfileHandle.None;
                var __op33Handle = profileRecorder?.GetOperatorHandle("op33", "ScalarForEach") ?? OperatorProfileHandle.None;
                var __op34Handle = profileRecorder?.GetOperatorHandle("op34", "AppendRow") ?? OperatorProfileHandle.None;
                long __op34OutputRows = 0L;
                var __op26Scope = profileRecorder?.BeginOperatorValue(__op26Handle) ?? OperatorProfileValueScope.None;
                var __statement0_rSchema = provider.GetSchema("#perf");
                var statement0_rRowsProfile = profileRecorder?.CreateSourceRecorder("r");
                var statement0_rRowsSource = SourceInvocation<Musoq.Benchmarks.Scenarios.PerformanceRow>.Open(__statement0_rSchema, "rows", new SourceExecutionContext("r:1", sourceExecutionPlans["r:1"], token, __schemaColumns_compiled_r_0, sourceRuntimeSettingsBySourceContextId["r:1"], logger, OnDataSourceProgress, statement0_rRowsProfile == null ? SourceDiagnostics.None : statement0_rRowsProfile.CreateDiagnostics()) { WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["r:1"].Identity) }, global::Musoq.Schema.SourceArguments.Empty);
                var statement0_rRows = statement0_rRowsProfile == null ? __musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Benchmarks.Scenarios.PerformanceRow>(statement0_rRowsSource.Chunks, __musoqProgressContext, "r:1") : statement0_rRowsSource.Chunks : ProfiledChunkedEnumerable<Musoq.Benchmarks.Scenarios.PerformanceRow>.Create(__musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Benchmarks.Scenarios.PerformanceRow>(statement0_rRowsSource.Chunks, __musoqProgressContext, "r:1") : statement0_rRowsSource.Chunks, statement0_rRowsProfile);
                __op26Scope.Dispose();
                Musoq.Generated.Interpreters.Envelope statement0_pRowsReaderBuffer = null;
                var __op28Scope = profileRecorder?.BeginOperatorValue(__op28Handle) ?? OperatorProfileValueScope.None;
                var statement0 = new List<Statement0Row0>();
                __op28Scope.Dispose();
                long __op30InputRows = 0L;
                long __op30OutputRows = 0L;
                var __op30Scope = profileRecorder?.BeginOperatorValue(__op30Handle) ?? OperatorProfileValueScope.None;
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
                                    __op30InputRows++;
                                    __op30OutputRows++;
                                    var __op31Scope = profileRecorder?.BeginOperatorValue(__op31Handle) ?? OperatorProfileValueScope.None;
                                    var _interpreter_Envelope = (statement0_pRowsReaderBuffer ?? new Musoq.Generated.Interpreters.Envelope()).__MusoqOwnTextRow();
                                    var statement0_pRows = global::Musoq.Schema.Interpreters.InterpretationStatus.ParseText(_interpreter_Envelope, r.Text);
                                    __op31Scope.Dispose();
                                    statement0_pRowsReaderBuffer = statement0_pRows;
                                    long __op33InputRows = 0L;
                                    long __op33OutputRows = 0L;
                                    var __op33Scope = profileRecorder?.BeginOperatorValue(__op33Handle) ?? OperatorProfileValueScope.None;
                                    try
                                    {
                                        if (statement0_pRows != null)
                                        {
                                            token.ThrowIfCancellationRequested();
                                            var p = statement0_pRows;
                                            __op33InputRows++;
                                            __op33OutputRows++;
                                            statement0.Add(new Statement0Row0(p.Code, p.Data));
                                            __op34OutputRows += 1;
                                        }
                                    }
                                    finally
                                    {
                                        __op33Scope.AddInputRows(__op33InputRows);
                                        __op33Scope.AddOutputRows(__op33OutputRows);
                                        __op33Scope.Dispose();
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
                                    __op30InputRows++;
                                    __op30OutputRows++;
                                    var __op31Scope = profileRecorder?.BeginOperatorValue(__op31Handle) ?? OperatorProfileValueScope.None;
                                    var _interpreter_Envelope = (statement0_pRowsReaderBuffer ?? new Musoq.Generated.Interpreters.Envelope()).__MusoqOwnTextRow();
                                    var statement0_pRows = global::Musoq.Schema.Interpreters.InterpretationStatus.ParseText(_interpreter_Envelope, r.Text);
                                    __op31Scope.Dispose();
                                    statement0_pRowsReaderBuffer = statement0_pRows;
                                    long __op33InputRows = 0L;
                                    long __op33OutputRows = 0L;
                                    var __op33Scope = profileRecorder?.BeginOperatorValue(__op33Handle) ?? OperatorProfileValueScope.None;
                                    try
                                    {
                                        if (statement0_pRows != null)
                                        {
                                            token.ThrowIfCancellationRequested();
                                            var p = statement0_pRows;
                                            __op33InputRows++;
                                            __op33OutputRows++;
                                            statement0.Add(new Statement0Row0(p.Code, p.Data));
                                            __op34OutputRows += 1;
                                        }
                                    }
                                    finally
                                    {
                                        __op33Scope.AddInputRows(__op33InputRows);
                                        __op33Scope.AddOutputRows(__op33OutputRows);
                                        __op33Scope.Dispose();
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
                            __op30InputRows++;
                            __op30OutputRows++;
                            var __op31Scope = profileRecorder?.BeginOperatorValue(__op31Handle) ?? OperatorProfileValueScope.None;
                            var _interpreter_Envelope = (statement0_pRowsReaderBuffer ?? new Musoq.Generated.Interpreters.Envelope()).__MusoqOwnTextRow();
                            var statement0_pRows = global::Musoq.Schema.Interpreters.InterpretationStatus.ParseText(_interpreter_Envelope, r.Text);
                            __op31Scope.Dispose();
                            statement0_pRowsReaderBuffer = statement0_pRows;
                            long __op33InputRows = 0L;
                            long __op33OutputRows = 0L;
                            var __op33Scope = profileRecorder?.BeginOperatorValue(__op33Handle) ?? OperatorProfileValueScope.None;
                            try
                            {
                                if (statement0_pRows != null)
                                {
                                    token.ThrowIfCancellationRequested();
                                    var p = statement0_pRows;
                                    __op33InputRows++;
                                    __op33OutputRows++;
                                    statement0.Add(new Statement0Row0(p.Code, p.Data));
                                    __op34OutputRows += 1;
                                }
                            }
                            finally
                            {
                                __op33Scope.AddInputRows(__op33InputRows);
                                __op33Scope.AddOutputRows(__op33OutputRows);
                                __op33Scope.Dispose();
                            }
                        }
                    }
                }
                finally
                {
                    __op30Scope.AddInputRows(__op30InputRows);
                    __op30Scope.AddOutputRows(__op30OutputRows);
                    __op30Scope.Dispose();
                }

                if (__op34OutputRows > 0L)
                    profileRecorder?.AddOperatorOutputRows(__op34Handle, __op34OutputRows);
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
                var __op37Handle = profileRecorder?.GetOperatorHandle("op37", "CreateTable") ?? OperatorProfileHandle.None;
                var __op38Handle = profileRecorder?.GetOperatorHandle("op38", "CreateAggregateContext") ?? OperatorProfileHandle.None;
                var __op39Handle = profileRecorder?.GetOperatorHandle("op39", "ForEach") ?? OperatorProfileHandle.None;
                var __op40Handle = profileRecorder?.GetOperatorHandle("op40", "InterpretSource") ?? OperatorProfileHandle.None;
                var __op42Handle = profileRecorder?.GetOperatorHandle("op42", "ScalarForEach") ?? OperatorProfileHandle.None;
                var __op44Handle = profileRecorder?.GetOperatorHandle("op44", "EnsureAggregateGroup") ?? OperatorProfileHandle.None;
                var __op45Handle = profileRecorder?.GetOperatorHandle("op45", "TypedAggregateSet") ?? OperatorProfileHandle.None;
                var __op46Handle = profileRecorder?.GetOperatorHandle("op46", "EnsureCapacity") ?? OperatorProfileHandle.None;
                var __op47Handle = profileRecorder?.GetOperatorHandle("op47", "ForEach") ?? OperatorProfileHandle.None;
                var __op48Handle = profileRecorder?.GetOperatorHandle("op48", "AppendRow") ?? OperatorProfileHandle.None;
                long __op45OutputRows = 0L;
                long __op48OutputRows = 0L;
                Musoq.Generated.Interpreters.DataLine statement1_dRowsReaderBuffer = null;
                var __op37Scope = profileRecorder?.BeginOperatorValue(__op37Handle) ?? OperatorProfileValueScope.None;
                var statement1 = new List<Statement1Row0>();
                __op37Scope.Dispose();
                var __op38Scope = profileRecorder?.BeginOperatorValue(__op38Handle) ?? OperatorProfileValueScope.None;
                var statement1GroupsToFinalize = new List<Statement1AggregateGroup>();
                Statement1AggregateGroup statement1Group = new Statement1AggregateGroup();
                statement1GroupsToFinalize.Add(statement1Group);
                __op38Scope.Dispose();
                long __op39InputRows = 0L;
                long __op39OutputRows = 0L;
                var __op39Scope = profileRecorder?.BeginOperatorValue(__op39Handle) ?? OperatorProfileValueScope.None;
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
                        __op39InputRows++;
                        __op39OutputRows++;
                        var __op40Scope = profileRecorder?.BeginOperatorValue(__op40Handle) ?? OperatorProfileValueScope.None;
                        var _interpreter_DataLine = (statement1_dRowsReaderBuffer ?? new Musoq.Generated.Interpreters.DataLine()).__MusoqOwnTextRow();
                        Musoq.Generated.Interpreters.DataLine? statement1_dRows = null;
                        try
                        {
                            statement1_dRows = _interpreter_DataLine.__MusoqTryReadRow(rp.p_Data, __musoqProgressContext);
                        }
                        catch (global::Musoq.Schema.Interpreters.ParseException)
                        {
                            statement1_dRows = null;
                        }

                        __op40Scope.Dispose();
                        statement1_dRowsReaderBuffer = statement1_dRows;
                        long __op42InputRows = 0L;
                        long __op42OutputRows = 0L;
                        var __op42Scope = profileRecorder?.BeginOperatorValue(__op42Handle) ?? OperatorProfileValueScope.None;
                        try
                        {
                            if (statement1_dRows != null)
                            {
                                token.ThrowIfCancellationRequested();
                                var d = statement1_dRows;
                                __op42InputRows++;
                                __op42OutputRows++;
                                if (((((bool?)((Operators.SqlCompare<string, string>(rp.p_Code, "HEAT", (string __sqlLeft, string __sqlRight) => (__sqlLeft == __sqlRight))))) switch
                                {
                                    false => (bool?)false,
                                    true => (bool?)(d.Detail != null),
                                    _ => (bool?)(d.Detail != null) & (bool?)null
                                })) == true)
                                {
                                    var __op44Scope = profileRecorder?.BeginOperatorValue(__op44Handle) ?? OperatorProfileValueScope.None;
                                    if (statement1Group == null)
                                    {
                                        statement1Group = new Statement1AggregateGroup();
                                        statement1GroupsToFinalize.Add(statement1Group);
                                    }

                                    __op44Scope.Dispose();
                                    statement1Group.__agg0.Count = checked(statement1Group.__agg0.Count + 1L);
                                    __op45OutputRows += 1;
                                }
                            }
                        }
                        finally
                        {
                            __op42Scope.AddInputRows(__op42InputRows);
                            __op42Scope.AddOutputRows(__op42OutputRows);
                            __op42Scope.Dispose();
                        }
                    }
                }
                finally
                {
                    __op39Scope.AddInputRows(__op39InputRows);
                    __op39Scope.AddOutputRows(__op39OutputRows);
                    __op39Scope.Dispose();
                }

                var __op46Scope = profileRecorder?.BeginOperatorValue(__op46Handle) ?? OperatorProfileValueScope.None;
                try
                {
                    statement1.EnsureCapacity(statement1GroupsToFinalize.Count);
                }
                finally
                {
                    __op46Scope.Dispose();
                }

                long __op47InputRows = 0L;
                long __op47OutputRows = 0L;
                var __op47Scope = profileRecorder?.BeginOperatorValue(__op47Handle) ?? OperatorProfileValueScope.None;
                try
                {
                    foreach (var statement1FinalGroup in statement1GroupsToFinalize)
                    {
                        token.ThrowIfCancellationRequested();
                        __op47InputRows++;
                        __op47OutputRows++;
                        statement1.Add(new Statement1Row0(statement1FinalGroup.__agg0.Count));
                        __op48OutputRows += 1;
                    }
                }
                finally
                {
                    __op47Scope.AddInputRows(__op47InputRows);
                    __op47Scope.AddOutputRows(__op47OutputRows);
                    __op47Scope.Dispose();
                }

                if (__op45OutputRows > 0L)
                    profileRecorder?.AddOperatorOutputRows(__op45Handle, __op45OutputRows);
                if (__op48OutputRows > 0L)
                    profileRecorder?.AddOperatorOutputRows(__op48Handle, __op48OutputRows);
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
            public string p_Code { get; }
            public string p_Data { get; }

            public Statement0Row0(string __value0, string __value1)
            {
                p_Code = __value0;
                p_Data = __value1;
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
            public long rpd_Count___ { get; }

            public Statement1Row0(long __value0)
            {
                rpd_Count___ = __value0;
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
    /// Generated interpreter for text schema 'Envelope'.
    /// </summary>
    [global::System.Text.Json.Serialization.JsonConverter(typeof(global::Musoq.Plugins.JsonPayloadConverterFactory))]
    public sealed class Envelope : TextInterpreterBase<Envelope>, ITextInterpreterStatus<Envelope>, IParserCompletionLayoutSource, global::Musoq.Plugins.IJsonPayload
    {
        public string? Code { get; set; }
        public string? Data { get; set; }

        private static readonly global::Musoq.Schema.Interpreters.ParserCompletionLayout __musoqCompletionLayout = new(new string[] { "Code", "Data" });
        global::Musoq.Schema.Interpreters.ParserCompletionLayout global::Musoq.Schema.Interpreters.IParserCompletionLayoutSource.CompletionLayout => __musoqCompletionLayout;

        private System.Collections.Generic.IReadOnlySet<string>? __completedFieldNames;
        public bool IsFieldComplete(string name) => __completedFieldNames?.Contains(name) ?? true;
        protected override void AttachPartialFieldNames(Envelope value, System.Collections.Generic.IReadOnlySet<string> completedFields)
        {
            value.__completedFieldNames = completedFields;
        }

        public void WriteJson(global::System.Text.Json.Utf8JsonWriter writer, global::System.Text.Json.JsonSerializerOptions? options = null)
        {
            writer.WriteStartObject();
            if (IsFieldComplete("Code"))
            {
                writer.WritePropertyName("Code");
                var fieldValue = this.Code;
                global::Musoq.Plugins.JsonPayloadWriter.Write(writer, in fieldValue, options);
            }

            if (IsFieldComplete("Data"))
            {
                writer.WritePropertyName("Data");
                var fieldValue = this.Data;
                global::Musoq.Plugins.JsonPayloadWriter.Write(writer, in fieldValue, options);
            }

            writer.WriteEndObject();
        }

        public override string SchemaName => "Envelope";

        private bool __musoqOwnText;
        internal Envelope __MusoqOwnTextRow()
        {
            __musoqOwnText = true;
            return (Envelope)this;
        }

        public override Envelope ParseAt(ReadOnlySpan<char> data, int offset)
        {
            var input = new global::Musoq.Schema.Interpreters.TextParseInput(data);
            return ((global::Musoq.Schema.Interpreters.ITextInterpreterStatus<Envelope>)this).ReadAt(ref input, offset).GetValueOrThrow();
        }

        global::Musoq.Schema.Interpreters.ParseAttempt<Envelope> global::Musoq.Schema.Interpreters.ITextInterpreterStatus<Envelope>.ReadAt(ref global::Musoq.Schema.Interpreters.TextParseInput __musoqTextInput, int offset)
        {
            var data = __musoqTextInput.Text;
            Envelope? __parsedValue = null;
            try
            {
                ParsePosition = offset;
                SetCurrentField(null);
                __parsedValue = __musoqOwnText ? (Envelope)this : new Envelope();
                RecordParsedValue(__parsedValue);
                SetCurrentField("Code");
                var __musoqReadResult0 = base.ReadUntilStatus(data, "::", fieldName: "Code");
                if (!__musoqReadResult0.Succeeded)
                {
                    return global::Musoq.Schema.Interpreters.ParseAttempt<Envelope>.Failed(__parsedValue, __musoqReadResult0.Failure!);
                }

                var _field4_Code = __musoqReadResult0.Value!;
                __parsedValue.Code = _field4_Code;
                base.RecordParsedFieldSlot(0);
                SetCurrentField("Data");
                var __musoqReadResult1 = base.ReadRestStatus(data, fieldName: "Data");
                if (!__musoqReadResult1.Succeeded)
                {
                    return global::Musoq.Schema.Interpreters.ParseAttempt<Envelope>.Failed(__parsedValue, __musoqReadResult1.Failure!);
                }

                var _field4_Data = __musoqReadResult1.Value!;
                __parsedValue.Data = _field4_Data;
                base.RecordParsedFieldSlot(1);
                if (__musoqOwnText)
                {
                    __musoqOwnText = false;
                    ParsePosition = 0;
                    SetCurrentField(null);
                }

                return global::Musoq.Schema.Interpreters.ParseAttempt<Envelope>.Success(__parsedValue);
            }
            catch (global::Musoq.Schema.Interpreters.ParseException __parseFailure)
            {
                return global::Musoq.Schema.Interpreters.ParseAttempt<Envelope>.Failed(__parsedValue, global::Musoq.Schema.Interpreters.ParseFailure.FromException(__parseFailure));
            }
        }
    }

    /// <summary>
    /// Generated interpreter for text schema 'DataLine'.
    /// </summary>
    [global::System.Text.Json.Serialization.JsonConverter(typeof(global::Musoq.Plugins.JsonPayloadConverterFactory))]
    public sealed class DataLine : TextInterpreterBase<DataLine>, ITextInterpreterStatus<DataLine>, IParserCompletionLayoutSource, global::Musoq.Plugins.IJsonPayload
    {
        public string? Detail { get; set; }

        private static readonly global::Musoq.Schema.Interpreters.ParserCompletionLayout __musoqCompletionLayout = new(new string[] { "Detail" });
        global::Musoq.Schema.Interpreters.ParserCompletionLayout global::Musoq.Schema.Interpreters.IParserCompletionLayoutSource.CompletionLayout => __musoqCompletionLayout;

        private System.Collections.Generic.IReadOnlySet<string>? __completedFieldNames;
        public bool IsFieldComplete(string name) => __completedFieldNames?.Contains(name) ?? true;
        protected override void AttachPartialFieldNames(DataLine value, System.Collections.Generic.IReadOnlySet<string> completedFields)
        {
            value.__completedFieldNames = completedFields;
        }

        public void WriteJson(global::System.Text.Json.Utf8JsonWriter writer, global::System.Text.Json.JsonSerializerOptions? options = null)
        {
            writer.WriteStartObject();
            if (IsFieldComplete("Detail"))
            {
                writer.WritePropertyName("Detail");
                var fieldValue = this.Detail;
                global::Musoq.Plugins.JsonPayloadWriter.Write(writer, in fieldValue, options);
            }

            writer.WriteEndObject();
        }

        public override string SchemaName => "DataLine";

        private bool __musoqOwnText;
        internal DataLine __MusoqOwnTextRow()
        {
            __musoqOwnText = true;
            return (DataLine)this;
        }

        internal DataLine? __MusoqTryReadRow(string? text, global::Musoq.Runtime.QueryRunContext? context)
        {
            if (context is not null)
                return global::Musoq.Runtime.TolerantInterpretation.TryParse(this, text, context, "DataLine");
            var data = text.AsSpan();
            var __parsedValue = (DataLine)this;
            ParsePosition = 0;
            __musoqOwnText = false;
            __parsedValue.Detail = data[ParsePosition..].ToString();
            ParsePosition = data.Length;
            ParsePosition = 0;
            return __parsedValue;
        }

        public override DataLine ParseAt(ReadOnlySpan<char> data, int offset)
        {
            var input = new global::Musoq.Schema.Interpreters.TextParseInput(data);
            return ((global::Musoq.Schema.Interpreters.ITextInterpreterStatus<DataLine>)this).ReadAt(ref input, offset).GetValueOrThrow();
        }

        global::Musoq.Schema.Interpreters.ParseAttempt<DataLine> global::Musoq.Schema.Interpreters.ITextInterpreterStatus<DataLine>.ReadAt(ref global::Musoq.Schema.Interpreters.TextParseInput __musoqTextInput, int offset)
        {
            var data = __musoqTextInput.Text;
            DataLine? __parsedValue = null;
            try
            {
                ParsePosition = offset;
                SetCurrentField(null);
                __parsedValue = __musoqOwnText ? (DataLine)this : new DataLine();
                RecordParsedValue(__parsedValue);
                SetCurrentField("Detail");
                string _field6_Detail;
                if ((uint)ParsePosition <= (uint)data.Length)
                {
                    _field6_Detail = data[ParsePosition..].ToString();
                    ParsePosition = data.Length;
                }
                else
                {
                    var __musoqReadResult1 = base.ReadRestStatus(data, fieldName: "Detail");
                    if (!__musoqReadResult1.Succeeded)
                    {
                        return global::Musoq.Schema.Interpreters.ParseAttempt<DataLine>.Failed(__parsedValue, __musoqReadResult1.Failure!);
                    }

                    var __musoqDelimitedFallback0 = __musoqReadResult1.Value!;
                    _field6_Detail = __musoqDelimitedFallback0;
                }

                __parsedValue.Detail = _field6_Detail;
                base.RecordParsedFieldSlot(0);
                if (__musoqOwnText)
                {
                    __musoqOwnText = false;
                    ParsePosition = 0;
                    SetCurrentField(null);
                }

                return global::Musoq.Schema.Interpreters.ParseAttempt<DataLine>.Success(__parsedValue);
            }
            catch (global::Musoq.Schema.Interpreters.ParseException __parseFailure)
            {
                return global::Musoq.Schema.Interpreters.ParseAttempt<DataLine>.Failed(__parsedValue, global::Musoq.Schema.Interpreters.ParseFailure.FromException(__parseFailure));
            }
        }
    }
}
