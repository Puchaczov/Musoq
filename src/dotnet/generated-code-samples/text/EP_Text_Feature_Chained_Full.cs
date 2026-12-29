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
  PhysicalProject [rp.p.Code as p.Code, d.Detail as d.Detail]
    PhysicalNestedLoopApply [Outer]
      PhysicalCteRef [rp as rp]
      PhysicalInterpretSource [#DataLine(rp.p.Data) as d] [fresh text result]
  PhysicalProject [AggRef(rpd.Count(*)) as rpd.Count(*)]
    PhysicalSingleKeyAggregate [key: 1 (Int16)] [aggs: Count(*)]
      PhysicalFilter [((rpd.p.Code = 'HEAT') AND rpd.d.Detail IS NOT NULL)]
        PhysicalCteRef [rpd as rpd]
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
    Generated [Statement1Row0]
      p.Code: string <- field p_Code
      d.Detail: string <- field d_Detail
    TableRow [rpd]
      p.Code: string <- field p_Code
      d.Detail: string <- field d_Detail
    AggregateGroup [Statement2AggregateGroup; keys: 0; typed aggs: 1]
    Generated [Statement2Row0]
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
    CreateTable [statement1: Statement1Row0]
    ForEach [rp in _cteRowResults.Slot0]
      Let [rppCode: string = rp.p.Code]
      InterpretSource [DataLine.TryParse(rp.p.Data) -> statement1_dRows]
      Let [dHasMatch: bool = FALSE]
      ScalarForEach [d in statement1_dRows]
        Assign [dHasMatch = TRUE]
        AppendRow [statement1 <- Statement1Row0(p.Code: rppCode, d.Detail: d.Detail)]
      If [NOT dHasMatch]
        AppendRow [statement1 <- Statement1Row0(p.Code: rppCode, d.Detail: NULL)]
    StoreTable [statement1 -> _cteRowResults.Slot1: List<Statement1Row0>]
    CreateTable [statement2: Statement2Row0]
    CreateAggregateContext [statement2RootGroup, statement2Group, statement2GroupsToFinalize; typed: Statement2AggregateGroup]
    ForEach [rpd in _cteRowResults.Slot1]
      If [((rpd.p.Code = 'HEAT') AND rpd.d.Detail IS NOT NULL)]
        EnsureAggregateGroup [statement2Group; typed: Statement2AggregateGroup]
        TypedAggregateSet [Set(statement2Group.__agg0)]
    EnsureCapacity [statement2 <- statement2GroupsToFinalize.Count]
    ForEach [statement2FinalGroup in statement2GroupsToFinalize]
      AppendRow [statement2 <- Statement2Row0(rpd.Count(*): rpd.Count(*))]
    StoreTable [statement2 -> _cteRowResults.Slot2: List<Statement2Row0>]
    BeginResult [result: ResultRow0 from ResultRow0]
    PhaseBoundary [Select]
    ForEach [rpdScore in _cteRowResults.Slot2]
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
            new Column("p.Code", typeof(string), 0),
            new Column("d.Detail", typeof(string), 1)
        };
        private static readonly Column[] __columns_compiled_statement2_3 = new Column[]
        {
            new Column("rpd.Count(*)", typeof(long), 0)
        };
        private static readonly Column[] __columns_compiled_result_4 = new Column[]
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
                _cteRowResults.Slot2 = BuildCte2(provider, sourceRuntimeSettingsBySourceContextId, sourceExecutionPlans, logger, token, __musoqProgressContext, OnDataSourceProgress, OnQueryProgress, OnPhaseChanged, _cteRowResults);
                OnPhaseChanged("compiled", QueryPhase.Select);
                var __storedTable2Rows = _cteRowResults.Slot2;
                for (int __storedTable2Index = 0; __storedTable2Index < __storedTable2Rows.Count; ++__storedTable2Index)
                {
                    if ((__storedTable2Index & 1023) == 0)
                    {
                        token.ThrowIfCancellationRequested();
                    }

                    Statement2Row0 rpdScore = __storedTable2Rows[__storedTable2Index];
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
                var __op30Handle = profileRecorder?.GetOperatorHandle("op30", "PhaseBoundary") ?? OperatorProfileHandle.None;
                var __op31Handle = profileRecorder?.GetOperatorHandle("op31", "PhaseBoundary") ?? OperatorProfileHandle.None;
                var __op35Handle = profileRecorder?.GetOperatorHandle("op35", "PhaseBoundary") ?? OperatorProfileHandle.None;
                var __op64Handle = profileRecorder?.GetOperatorHandle("op64", "PhaseBoundary") ?? OperatorProfileHandle.None;
                var __op65Handle = profileRecorder?.GetOperatorHandle("op65", "ForEach") ?? OperatorProfileHandle.None;
                var __op66Handle = profileRecorder?.GetOperatorHandle("op66", "EmitRow") ?? OperatorProfileHandle.None;
                long __op66OutputRows = 0L;
                try
                {
                    var __op30Scope = profileRecorder?.BeginOperatorValue(__op30Handle) ?? OperatorProfileValueScope.None;
                    OnPhaseChanged("compiled", QueryPhase.Begin);
                    __op30Scope.Dispose();
                    var __op31Scope = profileRecorder?.BeginOperatorValue(__op31Handle) ?? OperatorProfileValueScope.None;
                    OnPhaseChanged("compiled", QueryPhase.From);
                    __op31Scope.Dispose();
                    var __op35Scope = profileRecorder?.BeginOperatorValue(__op35Handle) ?? OperatorProfileValueScope.None;
                    OnPhaseChanged("compiled", QueryPhase.Where);
                    __op35Scope.Dispose();
                    _cteRowResults.Slot0 = BuildCte0(provider, sourceRuntimeSettingsBySourceContextId, sourceExecutionPlans, logger, token, __musoqProgressContext, OnDataSourceProgress, OnQueryProgress, OnPhaseChanged, profileRecorder, _cteRowResults);
                    _cteRowResults.Slot1 = BuildCte1(provider, sourceRuntimeSettingsBySourceContextId, sourceExecutionPlans, logger, token, __musoqProgressContext, OnDataSourceProgress, OnQueryProgress, OnPhaseChanged, profileRecorder, _cteRowResults);
                    _cteRowResults.Slot2 = BuildCte2(provider, sourceRuntimeSettingsBySourceContextId, sourceExecutionPlans, logger, token, __musoqProgressContext, OnDataSourceProgress, OnQueryProgress, OnPhaseChanged, profileRecorder, _cteRowResults);
                    var __op64Scope = profileRecorder?.BeginOperatorValue(__op64Handle) ?? OperatorProfileValueScope.None;
                    OnPhaseChanged("compiled", QueryPhase.Select);
                    __op64Scope.Dispose();
                    long __op65InputRows = 0L;
                    long __op65OutputRows = 0L;
                    var __op65Scope = profileRecorder?.BeginOperatorValue(__op65Handle) ?? OperatorProfileValueScope.None;
                    try
                    {
                        var __storedTable2Rows = _cteRowResults.Slot2;
                        for (int __storedTable2Index = 0; __storedTable2Index < __storedTable2Rows.Count; ++__storedTable2Index)
                        {
                            if ((__storedTable2Index & 1023) == 0)
                            {
                                token.ThrowIfCancellationRequested();
                            }

                            Statement2Row0 rpdScore = __storedTable2Rows[__storedTable2Index];
                            __op65InputRows++;
                            __op65OutputRows++;
                            __op66OutputRows += 1;
                            yield return new ResultRow0(rpdScore.rpd_Count___);
                        }
                    }
                    finally
                    {
                        __op65Scope.AddInputRows(__op65InputRows);
                        __op65Scope.AddOutputRows(__op65OutputRows);
                        __op65Scope.Dispose();
                    }
                }
                finally
                {
                    if (__op66OutputRows > 0L)
                        profileRecorder?.AddOperatorOutputRows(__op66Handle, __op66OutputRows);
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
            var statement1 = new List<Statement1Row0>();
            var __storedTable0Rows = _cteRowResults.Slot0;
            for (int __storedTable0Index = 0; __storedTable0Index < __storedTable0Rows.Count; ++__storedTable0Index)
            {
                if ((__storedTable0Index & 1023) == 0)
                {
                    token.ThrowIfCancellationRequested();
                }

                Statement0Row0 rp = __storedTable0Rows[__storedTable0Index];
                string rppCode = rp.p_Code;
                var _interpreter_DataLine = new Musoq.Generated.Interpreters.DataLine().__MusoqOwnTextRow();
                Musoq.Generated.Interpreters.DataLine? statement1_dRows = null;
                try
                {
                    statement1_dRows = global::Musoq.Runtime.TolerantInterpretation.TryParse(_interpreter_DataLine, rp.p_Data, __musoqProgressContext, "DataLine");
                }
                catch (global::Musoq.Schema.Interpreters.ParseException)
                {
                    statement1_dRows = null;
                }

                bool dHasMatch = false;
                if (statement1_dRows != null)
                {
                    token.ThrowIfCancellationRequested();
                    var d = statement1_dRows;
                    dHasMatch = true;
                    statement1.Add(new Statement1Row0(rppCode, d.Detail));
                }

                if ((!dHasMatch))
                {
                    statement1.Add(new Statement1Row0(rppCode, null));
                }
            }

            return statement1;
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        private static List<Statement2Row0> BuildCte2(Musoq.Schema.ISchemaProvider provider, IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> sourceRuntimeSettingsBySourceContextId, IReadOnlyDictionary<string, SourceExecutionPlan> sourceExecutionPlans, Microsoft.Extensions.Logging.ILogger logger, CancellationToken token, QueryRunContext? __musoqProgressContext, Musoq.Schema.DataSourceEventHandler OnDataSourceProgress, Musoq.Runtime.QueryProgressEventHandler OnQueryProgress, Action<string, QueryPhase> OnPhaseChanged, CteRowResults _cteRowResults)
        {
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

                Statement1Row0 rpd = __storedTable1Rows[__storedTable1Index];
                if (((((bool?)((Operators.SqlCompare<string, string>(rpd.p_Code, "HEAT", (string __sqlLeft, string __sqlRight) => (__sqlLeft == __sqlRight))))) switch
                {
                    false => (bool?)false,
                    true => (bool?)(rpd.d_Detail != null),
                    _ => (bool?)(rpd.d_Detail != null) & (bool?)null
                })) == true)
                {
                    if (statement2Group == null)
                    {
                        statement2Group = new Statement2AggregateGroup();
                        statement2GroupsToFinalize.Add(statement2Group);
                    }

                    statement2Group.__agg0.Count = checked(statement2Group.__agg0.Count + 1L);
                }
            }

            statement2.EnsureCapacity(statement2GroupsToFinalize.Count);
            foreach (var statement2FinalGroup in statement2GroupsToFinalize)
            {
                token.ThrowIfCancellationRequested();
                statement2.Add(new Statement2Row0(statement2FinalGroup.__agg0.Count));
            }

            return statement2;
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        private static List<Statement0Row0> BuildCte0(Musoq.Schema.ISchemaProvider provider, IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> sourceRuntimeSettingsBySourceContextId, IReadOnlyDictionary<string, SourceExecutionPlan> sourceExecutionPlans, Microsoft.Extensions.Logging.ILogger logger, CancellationToken token, QueryRunContext? __musoqProgressContext, Musoq.Schema.DataSourceEventHandler OnDataSourceProgress, Musoq.Runtime.QueryProgressEventHandler OnQueryProgress, Action<string, QueryPhase> OnPhaseChanged, Musoq.Runtime.Diagnostics.QueryProfileRecorder profileRecorder, CteRowResults _cteRowResults)
        {
            var __profileScopeDepth = profileRecorder?.GetCurrentOperatorScopeDepth() ?? 0;
            try
            {
                var __op32Handle = profileRecorder?.GetOperatorHandle("op32", "SourceScan") ?? OperatorProfileHandle.None;
                var __op34Handle = profileRecorder?.GetOperatorHandle("op34", "CreateTable") ?? OperatorProfileHandle.None;
                var __op36Handle = profileRecorder?.GetOperatorHandle("op36", "ChunkedForEach") ?? OperatorProfileHandle.None;
                var __op37Handle = profileRecorder?.GetOperatorHandle("op37", "InterpretSource") ?? OperatorProfileHandle.None;
                var __op39Handle = profileRecorder?.GetOperatorHandle("op39", "ScalarForEach") ?? OperatorProfileHandle.None;
                var __op40Handle = profileRecorder?.GetOperatorHandle("op40", "AppendRow") ?? OperatorProfileHandle.None;
                long __op40OutputRows = 0L;
                var __op32Scope = profileRecorder?.BeginOperatorValue(__op32Handle) ?? OperatorProfileValueScope.None;
                var __statement0_rSchema = provider.GetSchema("#perf");
                var statement0_rRowsProfile = profileRecorder?.CreateSourceRecorder("r");
                var statement0_rRowsSource = SourceInvocation<Musoq.Benchmarks.Scenarios.PerformanceRow>.Open(__statement0_rSchema, "rows", new SourceExecutionContext("r:1", sourceExecutionPlans["r:1"], token, __schemaColumns_compiled_r_0, sourceRuntimeSettingsBySourceContextId["r:1"], logger, OnDataSourceProgress, statement0_rRowsProfile == null ? SourceDiagnostics.None : statement0_rRowsProfile.CreateDiagnostics()) { WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["r:1"].Identity) }, global::Musoq.Schema.SourceArguments.Empty);
                var statement0_rRows = statement0_rRowsProfile == null ? __musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Benchmarks.Scenarios.PerformanceRow>(statement0_rRowsSource.Chunks, __musoqProgressContext, "r:1") : statement0_rRowsSource.Chunks : ProfiledChunkedEnumerable<Musoq.Benchmarks.Scenarios.PerformanceRow>.Create(__musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Benchmarks.Scenarios.PerformanceRow>(statement0_rRowsSource.Chunks, __musoqProgressContext, "r:1") : statement0_rRowsSource.Chunks, statement0_rRowsProfile);
                __op32Scope.Dispose();
                Musoq.Generated.Interpreters.Envelope statement0_pRowsReaderBuffer = null;
                var __op34Scope = profileRecorder?.BeginOperatorValue(__op34Handle) ?? OperatorProfileValueScope.None;
                var statement0 = new List<Statement0Row0>();
                __op34Scope.Dispose();
                long __op36InputRows = 0L;
                long __op36OutputRows = 0L;
                var __op36Scope = profileRecorder?.BeginOperatorValue(__op36Handle) ?? OperatorProfileValueScope.None;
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
                                    __op36InputRows++;
                                    __op36OutputRows++;
                                    var __op37Scope = profileRecorder?.BeginOperatorValue(__op37Handle) ?? OperatorProfileValueScope.None;
                                    var _interpreter_Envelope = (statement0_pRowsReaderBuffer ?? new Musoq.Generated.Interpreters.Envelope()).__MusoqOwnTextRow();
                                    var statement0_pRows = global::Musoq.Schema.Interpreters.InterpretationStatus.ParseText(_interpreter_Envelope, r.Text);
                                    __op37Scope.Dispose();
                                    statement0_pRowsReaderBuffer = statement0_pRows;
                                    long __op39InputRows = 0L;
                                    long __op39OutputRows = 0L;
                                    var __op39Scope = profileRecorder?.BeginOperatorValue(__op39Handle) ?? OperatorProfileValueScope.None;
                                    try
                                    {
                                        if (statement0_pRows != null)
                                        {
                                            token.ThrowIfCancellationRequested();
                                            var p = statement0_pRows;
                                            __op39InputRows++;
                                            __op39OutputRows++;
                                            statement0.Add(new Statement0Row0(p.Code, p.Data));
                                            __op40OutputRows += 1;
                                        }
                                    }
                                    finally
                                    {
                                        __op39Scope.AddInputRows(__op39InputRows);
                                        __op39Scope.AddOutputRows(__op39OutputRows);
                                        __op39Scope.Dispose();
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
                                    __op36InputRows++;
                                    __op36OutputRows++;
                                    var __op37Scope = profileRecorder?.BeginOperatorValue(__op37Handle) ?? OperatorProfileValueScope.None;
                                    var _interpreter_Envelope = (statement0_pRowsReaderBuffer ?? new Musoq.Generated.Interpreters.Envelope()).__MusoqOwnTextRow();
                                    var statement0_pRows = global::Musoq.Schema.Interpreters.InterpretationStatus.ParseText(_interpreter_Envelope, r.Text);
                                    __op37Scope.Dispose();
                                    statement0_pRowsReaderBuffer = statement0_pRows;
                                    long __op39InputRows = 0L;
                                    long __op39OutputRows = 0L;
                                    var __op39Scope = profileRecorder?.BeginOperatorValue(__op39Handle) ?? OperatorProfileValueScope.None;
                                    try
                                    {
                                        if (statement0_pRows != null)
                                        {
                                            token.ThrowIfCancellationRequested();
                                            var p = statement0_pRows;
                                            __op39InputRows++;
                                            __op39OutputRows++;
                                            statement0.Add(new Statement0Row0(p.Code, p.Data));
                                            __op40OutputRows += 1;
                                        }
                                    }
                                    finally
                                    {
                                        __op39Scope.AddInputRows(__op39InputRows);
                                        __op39Scope.AddOutputRows(__op39OutputRows);
                                        __op39Scope.Dispose();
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
                            __op36InputRows++;
                            __op36OutputRows++;
                            var __op37Scope = profileRecorder?.BeginOperatorValue(__op37Handle) ?? OperatorProfileValueScope.None;
                            var _interpreter_Envelope = (statement0_pRowsReaderBuffer ?? new Musoq.Generated.Interpreters.Envelope()).__MusoqOwnTextRow();
                            var statement0_pRows = global::Musoq.Schema.Interpreters.InterpretationStatus.ParseText(_interpreter_Envelope, r.Text);
                            __op37Scope.Dispose();
                            statement0_pRowsReaderBuffer = statement0_pRows;
                            long __op39InputRows = 0L;
                            long __op39OutputRows = 0L;
                            var __op39Scope = profileRecorder?.BeginOperatorValue(__op39Handle) ?? OperatorProfileValueScope.None;
                            try
                            {
                                if (statement0_pRows != null)
                                {
                                    token.ThrowIfCancellationRequested();
                                    var p = statement0_pRows;
                                    __op39InputRows++;
                                    __op39OutputRows++;
                                    statement0.Add(new Statement0Row0(p.Code, p.Data));
                                    __op40OutputRows += 1;
                                }
                            }
                            finally
                            {
                                __op39Scope.AddInputRows(__op39InputRows);
                                __op39Scope.AddOutputRows(__op39OutputRows);
                                __op39Scope.Dispose();
                            }
                        }
                    }
                }
                finally
                {
                    __op36Scope.AddInputRows(__op36InputRows);
                    __op36Scope.AddOutputRows(__op36OutputRows);
                    __op36Scope.Dispose();
                }

                if (__op40OutputRows > 0L)
                    profileRecorder?.AddOperatorOutputRows(__op40Handle, __op40OutputRows);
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
                var __op42Handle = profileRecorder?.GetOperatorHandle("op42", "CreateTable") ?? OperatorProfileHandle.None;
                var __op43Handle = profileRecorder?.GetOperatorHandle("op43", "ForEach") ?? OperatorProfileHandle.None;
                var __op45Handle = profileRecorder?.GetOperatorHandle("op45", "InterpretSource") ?? OperatorProfileHandle.None;
                var __op47Handle = profileRecorder?.GetOperatorHandle("op47", "ScalarForEach") ?? OperatorProfileHandle.None;
                var __op49Handle = profileRecorder?.GetOperatorHandle("op49", "AppendRow") ?? OperatorProfileHandle.None;
                var __op51Handle = profileRecorder?.GetOperatorHandle("op51", "AppendRow") ?? OperatorProfileHandle.None;
                long __op49OutputRows = 0L;
                long __op51OutputRows = 0L;
                var __op42Scope = profileRecorder?.BeginOperatorValue(__op42Handle) ?? OperatorProfileValueScope.None;
                var statement1 = new List<Statement1Row0>();
                __op42Scope.Dispose();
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

                        Statement0Row0 rp = __storedTable0Rows[__storedTable0Index];
                        __op43InputRows++;
                        __op43OutputRows++;
                        string rppCode = rp.p_Code;
                        var __op45Scope = profileRecorder?.BeginOperatorValue(__op45Handle) ?? OperatorProfileValueScope.None;
                        var _interpreter_DataLine = new Musoq.Generated.Interpreters.DataLine().__MusoqOwnTextRow();
                        Musoq.Generated.Interpreters.DataLine? statement1_dRows = null;
                        try
                        {
                            statement1_dRows = global::Musoq.Runtime.TolerantInterpretation.TryParse(_interpreter_DataLine, rp.p_Data, __musoqProgressContext, "DataLine");
                        }
                        catch (global::Musoq.Schema.Interpreters.ParseException)
                        {
                            statement1_dRows = null;
                        }

                        __op45Scope.Dispose();
                        bool dHasMatch = false;
                        long __op47InputRows = 0L;
                        long __op47OutputRows = 0L;
                        var __op47Scope = profileRecorder?.BeginOperatorValue(__op47Handle) ?? OperatorProfileValueScope.None;
                        try
                        {
                            if (statement1_dRows != null)
                            {
                                token.ThrowIfCancellationRequested();
                                var d = statement1_dRows;
                                __op47InputRows++;
                                __op47OutputRows++;
                                dHasMatch = true;
                                statement1.Add(new Statement1Row0(rppCode, d.Detail));
                                __op49OutputRows += 1;
                            }
                        }
                        finally
                        {
                            __op47Scope.AddInputRows(__op47InputRows);
                            __op47Scope.AddOutputRows(__op47OutputRows);
                            __op47Scope.Dispose();
                        }

                        if ((!dHasMatch))
                        {
                            statement1.Add(new Statement1Row0(rppCode, null));
                            __op51OutputRows += 1;
                        }
                    }
                }
                finally
                {
                    __op43Scope.AddInputRows(__op43InputRows);
                    __op43Scope.AddOutputRows(__op43OutputRows);
                    __op43Scope.Dispose();
                }

                if (__op49OutputRows > 0L)
                    profileRecorder?.AddOperatorOutputRows(__op49Handle, __op49OutputRows);
                if (__op51OutputRows > 0L)
                    profileRecorder?.AddOperatorOutputRows(__op51Handle, __op51OutputRows);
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
                var __op53Handle = profileRecorder?.GetOperatorHandle("op53", "CreateTable") ?? OperatorProfileHandle.None;
                var __op54Handle = profileRecorder?.GetOperatorHandle("op54", "CreateAggregateContext") ?? OperatorProfileHandle.None;
                var __op55Handle = profileRecorder?.GetOperatorHandle("op55", "ForEach") ?? OperatorProfileHandle.None;
                var __op57Handle = profileRecorder?.GetOperatorHandle("op57", "EnsureAggregateGroup") ?? OperatorProfileHandle.None;
                var __op58Handle = profileRecorder?.GetOperatorHandle("op58", "TypedAggregateSet") ?? OperatorProfileHandle.None;
                var __op59Handle = profileRecorder?.GetOperatorHandle("op59", "EnsureCapacity") ?? OperatorProfileHandle.None;
                var __op60Handle = profileRecorder?.GetOperatorHandle("op60", "ForEach") ?? OperatorProfileHandle.None;
                var __op61Handle = profileRecorder?.GetOperatorHandle("op61", "AppendRow") ?? OperatorProfileHandle.None;
                long __op58OutputRows = 0L;
                long __op61OutputRows = 0L;
                var __op53Scope = profileRecorder?.BeginOperatorValue(__op53Handle) ?? OperatorProfileValueScope.None;
                var statement2 = new List<Statement2Row0>();
                __op53Scope.Dispose();
                var __op54Scope = profileRecorder?.BeginOperatorValue(__op54Handle) ?? OperatorProfileValueScope.None;
                var statement2GroupsToFinalize = new List<Statement2AggregateGroup>();
                Statement2AggregateGroup statement2Group = new Statement2AggregateGroup();
                statement2GroupsToFinalize.Add(statement2Group);
                __op54Scope.Dispose();
                long __op55InputRows = 0L;
                long __op55OutputRows = 0L;
                var __op55Scope = profileRecorder?.BeginOperatorValue(__op55Handle) ?? OperatorProfileValueScope.None;
                try
                {
                    var __storedTable1Rows = _cteRowResults.Slot1;
                    for (int __storedTable1Index = 0; __storedTable1Index < __storedTable1Rows.Count; ++__storedTable1Index)
                    {
                        if ((__storedTable1Index & 1023) == 0)
                        {
                            token.ThrowIfCancellationRequested();
                        }

                        Statement1Row0 rpd = __storedTable1Rows[__storedTable1Index];
                        __op55InputRows++;
                        __op55OutputRows++;
                        if (((((bool?)((Operators.SqlCompare<string, string>(rpd.p_Code, "HEAT", (string __sqlLeft, string __sqlRight) => (__sqlLeft == __sqlRight))))) switch
                        {
                            false => (bool?)false,
                            true => (bool?)(rpd.d_Detail != null),
                            _ => (bool?)(rpd.d_Detail != null) & (bool?)null
                        })) == true)
                        {
                            var __op57Scope = profileRecorder?.BeginOperatorValue(__op57Handle) ?? OperatorProfileValueScope.None;
                            if (statement2Group == null)
                            {
                                statement2Group = new Statement2AggregateGroup();
                                statement2GroupsToFinalize.Add(statement2Group);
                            }

                            __op57Scope.Dispose();
                            statement2Group.__agg0.Count = checked(statement2Group.__agg0.Count + 1L);
                            __op58OutputRows += 1;
                        }
                    }
                }
                finally
                {
                    __op55Scope.AddInputRows(__op55InputRows);
                    __op55Scope.AddOutputRows(__op55OutputRows);
                    __op55Scope.Dispose();
                }

                var __op59Scope = profileRecorder?.BeginOperatorValue(__op59Handle) ?? OperatorProfileValueScope.None;
                try
                {
                    statement2.EnsureCapacity(statement2GroupsToFinalize.Count);
                }
                finally
                {
                    __op59Scope.Dispose();
                }

                long __op60InputRows = 0L;
                long __op60OutputRows = 0L;
                var __op60Scope = profileRecorder?.BeginOperatorValue(__op60Handle) ?? OperatorProfileValueScope.None;
                try
                {
                    foreach (var statement2FinalGroup in statement2GroupsToFinalize)
                    {
                        token.ThrowIfCancellationRequested();
                        __op60InputRows++;
                        __op60OutputRows++;
                        statement2.Add(new Statement2Row0(statement2FinalGroup.__agg0.Count));
                        __op61OutputRows += 1;
                    }
                }
                finally
                {
                    __op60Scope.AddInputRows(__op60InputRows);
                    __op60Scope.AddOutputRows(__op60OutputRows);
                    __op60Scope.Dispose();
                }

                if (__op58OutputRows > 0L)
                    profileRecorder?.AddOperatorOutputRows(__op58Handle, __op58OutputRows);
                if (__op61OutputRows > 0L)
                    profileRecorder?.AddOperatorOutputRows(__op61Handle, __op61OutputRows);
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
            public string p_Code { get; }
            public string p_Data { get; }

            public Statement0Row0(string __value0, string __value1)
            {
                p_Code = __value0;
                p_Data = __value1;
            }
        }

        private sealed class Statement1Row0
        {
            public string p_Code { get; }
            public string d_Detail { get; }

            public Statement1Row0(string __value0, string __value1)
            {
                p_Code = __value0;
                d_Detail = __value1;
            }
        }

        private sealed class Statement2AggregateGroup
        {
            public Musoq.Plugins.CountAllAggregateKernel.State __agg0;
            public Statement2AggregateGroup()
            {
                Musoq.Plugins.CountAllAggregateKernel.Reset(ref this.__agg0);
            }

            public void MergeFrom(Statement2AggregateGroup source)
            {
                Musoq.Plugins.CountAllAggregateKernel.Merge(ref this.__agg0, in source.__agg0);
            }
        }

        private sealed class Statement2Row0
        {
            public long rpd_Count___ { get; }

            public Statement2Row0(long __value0)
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
