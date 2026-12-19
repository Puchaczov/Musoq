// === Parsed Query ===
/*
select a.Id as Id, b.Amount as Amount, b.Label as Label
from #native.rows() a
cross apply #native.echo(a.Amount, a.Label) b
order by Id
*/

// === Logical Plan ===
/*
MultiStatement
  Project [a.Id as a.Id, a.Amount as a.Amount, a.Label as a.Label, b.Amount as b.Amount, b.Label as b.Label]
    Apply [Cross]
      SchemaScan [#native.rows() as a]
      SchemaScan [#native.echo(a.Amount, a.Label) as b]
  Sort [a.Id]
    Project [a.Id as Id, b.Amount as Amount, b.Label as Label]
      CteRef [ab as ab]
*/

// === Physical Plan ===
/*
PhysicalMultiStatement
  PhysicalProject [a.Id as a.Id, b.Amount as b.Amount, b.Label as b.Label]
    PhysicalNestedLoopApply [Cross]
      PhysicalSchemaScan [#native.rows() as a]
      PhysicalSchemaScan [#native.echo(a.Amount, a.Label) as b]
  PhysicalSort [a.Id]
    PhysicalProject [a.Id as Id, b.Amount as Amount, b.Label as Label]
      PhysicalCteRef [ab as ab]
*/

// === Execution Plan ===
/*
ExecutionPlan [compiled]
  Shapes
    SourceEntity [a: NativeEntity]
      Id: int <- property Id
      Amount: decimal? <- property Amount
      Label: string <- property Label
    SourceEntity [b: NativeEntity]
      Amount: decimal? <- property Amount
      Label: string <- property Label
    Generated [Statement0Row0]
      a.Id: int <- field a_Id
      b.Amount: decimal? <- field b_Amount
      b.Label: string <- field b_Label
    TableRow [ab]
      a.Id: int <- field a_Id
      b.Amount: decimal? <- field b_Amount
      b.Label: string <- field b_Label
    Generated [ResultRow0]
      Id: int <- field Id
      Amount: decimal? <- field Amount
      Label: string <- field Label

  Body
    PhaseBoundary [Begin]
    PhaseBoundary [From]
    SourceScan [a: NativeEntity] -> statement0_aRows
    CreateTable [statement0: Statement0Row0]
    PhaseBoundary [Select]
    ChunkedForEach [a in statement0_aRows]
      Let [aId: int = a.Id]
      SourceScan [b: NativeEntity] -> statement0_bRows
      ChunkedForEach [b in statement0_bRows]
        AppendRow [statement0 <- Statement0Row0(a.Id: aId, b.Amount: b.Amount, b.Label: b.Label)]
    StoreTable [statement0 -> _cteRowResults.Slot0: List<Statement0Row0>]
    CreateShapeRows [result: ResultShape0 from ResultRow0]
    ForEach [ab in _cteRowResults.Slot0]
      AppendShape [result <- ResultShape0(Id: ab.a.Id, Amount: ab.b.Amount, Label: ab.b.Label)]
    SortOwnedBuffer [result by Id ASC, stable sequence __musoqSequence]
    ReturnRows [resultSorted: ResultShape0 from owned buffer result]
*/

// === Generated C# ===

// === SyntaxTree:  ===
namespace GeneratedSample_P76_NativeApplyArgumentCarriers_Full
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
        private static readonly Column[] __columns_compiled_result_3 = new Column[]
        {
            new Column("Id", typeof(int), 0),
            new Column("Amount", typeof(decimal?), 1),
            new Column("Label", typeof(string), 2)
        };
        private static readonly Column[] __columns_compiled_statement0_1 = new Column[]
        {
            new Column("a.Id", typeof(int), 0),
            new Column("b.Amount", typeof(decimal?), 1),
            new Column("b.Label", typeof(string), 2)
        };
        private static readonly IReadOnlyCollection<ISchemaColumn> __schemaColumns_compiled_a_0 = Array.AsReadOnly(new ISchemaColumn[] { new Column("Id", typeof(int), 0), new Column("Amount", typeof(decimal?), 1), new Column("Label", typeof(string), 2) });
        private static readonly IReadOnlyCollection<ISchemaColumn> __schemaColumns_compiled_b_2 = Array.AsReadOnly(new ISchemaColumn[] { new Column("Amount", typeof(decimal?), 0), new Column("Label", typeof(string), 1) });
        public ILogger Logger { get; set; }
        public IReadOnlyList<ScriptParameterContract> ParameterContracts { get; } = Array.Empty<ScriptParameterContract>();
        public IReadOnlyList<ScriptParameterDefinition> ParameterDefinitions { get; } = Array.Empty<ScriptParameterDefinition>();
        public ResultColumns ProfileColumns => ResultColumns;
        public ISchemaProvider Provider { get; set; }
        public ResultColumns ResultColumns { get; } = new ResultColumns(__columns_compiled_result_3);
        public IReadOnlyDictionary<string, SourceExecutionPlan> SourceExecutionPlans { get; set; }
        public IReadOnlyDictionary<string, IReadOnlyList<SourceRuntimeSettingDescription>> SourceRuntimeSettingDescriptionsBySourceContextId { get; set; }
        public IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> SourceRuntimeSettingsBySourceContextId { get; set; }
        public TypedParameterSnapshot TypedParameters { get; set; } = TypedParameterSnapshot.Empty;

        public event DataSourceEventHandler DataSourceProgress;
        public event QueryPhaseEventHandler PhaseChanged;
        public event QueryProgressEventHandler QueryProgress;
        public IEnumerable<Row> RunWithProfile(QueryRunContext queryContext, QueryProfileRecorder profileRecorder)
        {
            ArgumentNullException.ThrowIfNull(profileRecorder);
            return ComputeRows_compiled_0_Profiled(queryContext.Provider!, queryContext.SourceRuntimeSettingsBySourceContextId, queryContext.SourceExecutionPlans, queryContext.Logger!, queryContext, profileRecorder);
        }

        public IEnumerable<IReadOnlyRow> Stream(QueryRunContext queryContext)
        {
            return ComputeRows_compiled_0(queryContext.Provider!, queryContext.SourceRuntimeSettingsBySourceContextId, queryContext.SourceExecutionPlans, queryContext.Logger!, queryContext);
        }

        private IEnumerable<ResultShape0> ComputeRows_compiled_0(ISchemaProvider provider, IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> sourceRuntimeSettingsBySourceContextId, IReadOnlyDictionary<string, SourceExecutionPlan> sourceExecutionPlans, ILogger logger, QueryRunContext queryContext)
        {
            foreach (var __musoqShapeRow in ComputeShapeRows_compiled_0(provider, sourceRuntimeSettingsBySourceContextId, sourceExecutionPlans, logger, queryContext))
            {
                yield return __musoqShapeRow;
            }
        }

        private IEnumerable<ResultShape0> ComputeRows_compiled_0_Profiled(ISchemaProvider provider, IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> sourceRuntimeSettingsBySourceContextId, IReadOnlyDictionary<string, SourceExecutionPlan> sourceExecutionPlans, ILogger logger, QueryRunContext queryContext, QueryProfileRecorder profileRecorder)
        {
            foreach (var __musoqShapeRow in ComputeShapeRows_compiled_0_Profiled(provider, sourceRuntimeSettingsBySourceContextId, sourceExecutionPlans, logger, queryContext, profileRecorder))
            {
                yield return __musoqShapeRow;
            }
        }

        private IEnumerable<ResultShape0> ComputeShapeRows_compiled_0(ISchemaProvider provider, IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> sourceRuntimeSettingsBySourceContextId, IReadOnlyDictionary<string, SourceExecutionPlan> sourceExecutionPlans, ILogger logger, QueryRunContext queryContext)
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
                OnPhaseChanged("compiled", QueryPhase.Begin);
                OnPhaseChanged("compiled", QueryPhase.From);
                OnPhaseChanged("compiled", QueryPhase.Select);
                _cteRowResults.Slot0 = BuildCte0(provider, sourceRuntimeSettingsBySourceContextId, sourceExecutionPlans, logger, token, __musoqProgressContext, OnDataSourceProgress, OnQueryProgress, OnPhaseChanged, _cteRowResults);
                var result = new List<ResultShape0>();
                var __storedTable0Rows = _cteRowResults.Slot0;
                for (int __storedTable0Index = 0; __storedTable0Index < __storedTable0Rows.Count; ++__storedTable0Index)
                {
                    if ((__storedTable0Index & 1023) == 0)
                    {
                        token.ThrowIfCancellationRequested();
                    }

                    Statement0Row0 ab = __storedTable0Rows[__storedTable0Index];
                    result.Add(new ResultShape0(ab.a_Id, ab.b_Amount, ab.b_Label) { __musoqSequence = result.Count });
                }

                result.Sort(Comparer<ResultShape0>.Create((left, right) =>
                {
                    var comparison = left.Id.CompareTo(right.Id);
                    if (comparison != 0)
                        return comparison;
                    return left.__musoqSequence.CompareTo(right.__musoqSequence);
                }));
                return result;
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

        private IEnumerable<ResultShape0> ComputeShapeRows_compiled_0_Profiled(ISchemaProvider provider, IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> sourceRuntimeSettingsBySourceContextId, IReadOnlyDictionary<string, SourceExecutionPlan> sourceExecutionPlans, ILogger logger, QueryRunContext queryContext, QueryProfileRecorder profileRecorder)
        {
            var __profileScopeDepth = profileRecorder?.GetCurrentOperatorScopeDepth() ?? 0;
            try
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
                    var __op23Handle = profileRecorder?.GetOperatorHandle("op23", "PhaseBoundary") ?? OperatorProfileHandle.None;
                    var __op24Handle = profileRecorder?.GetOperatorHandle("op24", "PhaseBoundary") ?? OperatorProfileHandle.None;
                    var __op27Handle = profileRecorder?.GetOperatorHandle("op27", "PhaseBoundary") ?? OperatorProfileHandle.None;
                    var __op34Handle = profileRecorder?.GetOperatorHandle("op34", "CreateShapeRows") ?? OperatorProfileHandle.None;
                    var __op35Handle = profileRecorder?.GetOperatorHandle("op35", "ForEach") ?? OperatorProfileHandle.None;
                    var __op36Handle = profileRecorder?.GetOperatorHandle("op36", "AppendShape") ?? OperatorProfileHandle.None;
                    var __op37Handle = profileRecorder?.GetOperatorHandle("op37", "SortOwnedBuffer") ?? OperatorProfileHandle.None;
                    long __op36OutputRows = 0L;
                    try
                    {
                        var __op23Scope = profileRecorder?.BeginOperatorValue(__op23Handle) ?? OperatorProfileValueScope.None;
                        OnPhaseChanged("compiled", QueryPhase.Begin);
                        __op23Scope.Dispose();
                        var __op24Scope = profileRecorder?.BeginOperatorValue(__op24Handle) ?? OperatorProfileValueScope.None;
                        OnPhaseChanged("compiled", QueryPhase.From);
                        __op24Scope.Dispose();
                        var __op27Scope = profileRecorder?.BeginOperatorValue(__op27Handle) ?? OperatorProfileValueScope.None;
                        OnPhaseChanged("compiled", QueryPhase.Select);
                        __op27Scope.Dispose();
                        _cteRowResults.Slot0 = BuildCte0(provider, sourceRuntimeSettingsBySourceContextId, sourceExecutionPlans, logger, token, __musoqProgressContext, OnDataSourceProgress, OnQueryProgress, OnPhaseChanged, profileRecorder, _cteRowResults);
                        var __op34Scope = profileRecorder?.BeginOperatorValue(__op34Handle) ?? OperatorProfileValueScope.None;
                        var result = new List<ResultShape0>();
                        __op34Scope.Dispose();
                        long __op35InputRows = 0L;
                        long __op35OutputRows = 0L;
                        var __op35Scope = profileRecorder?.BeginOperatorValue(__op35Handle) ?? OperatorProfileValueScope.None;
                        try
                        {
                            var __storedTable0Rows = _cteRowResults.Slot0;
                            for (int __storedTable0Index = 0; __storedTable0Index < __storedTable0Rows.Count; ++__storedTable0Index)
                            {
                                if ((__storedTable0Index & 1023) == 0)
                                {
                                    token.ThrowIfCancellationRequested();
                                }

                                Statement0Row0 ab = __storedTable0Rows[__storedTable0Index];
                                __op35InputRows++;
                                __op35OutputRows++;
                                result.Add(new ResultShape0(ab.a_Id, ab.b_Amount, ab.b_Label) { __musoqSequence = result.Count });
                                __op36OutputRows += 1;
                            }
                        }
                        finally
                        {
                            __op35Scope.AddInputRows(__op35InputRows);
                            __op35Scope.AddOutputRows(__op35OutputRows);
                            __op35Scope.Dispose();
                        }

                        var __op37Scope = profileRecorder?.BeginOperatorValue(__op37Handle) ?? OperatorProfileValueScope.None;
                        __op37Scope.AddInputRows(result.Count);
                        result.Sort(Comparer<ResultShape0>.Create((left, right) =>
                        {
                            var comparison = left.Id.CompareTo(right.Id);
                            if (comparison != 0)
                                return comparison;
                            return left.__musoqSequence.CompareTo(right.__musoqSequence);
                        }));
                        __op37Scope.AddOutputRows(result.Count);
                        __op37Scope.Dispose();
                        return result;
                    }
                    finally
                    {
                        if (__op36OutputRows > 0L)
                            profileRecorder?.AddOperatorOutputRows(__op36Handle, __op36OutputRows);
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
            catch (Exception __profileException)when (profileRecorder != null && profileRecorder.RecordActiveOperatorException(__profileException, __profileScopeDepth))
            {
                profileRecorder.DisposeActiveOperatorScopes(__profileScopeDepth);
                throw;
            }
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        private void OnDataSourceProgress(object sender, DataSourceEventArgs e)
        {
            DataSourceProgress?.Invoke(this, e);
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        private void OnPhaseChanged(string queryId, QueryPhase phase)
        {
            PhaseChanged?.Invoke(this, new QueryPhaseEventArgs(queryId, phase));
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        private static List<Statement0Row0> BuildCte0(Musoq.Schema.ISchemaProvider provider, IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> sourceRuntimeSettingsBySourceContextId, IReadOnlyDictionary<string, SourceExecutionPlan> sourceExecutionPlans, Microsoft.Extensions.Logging.ILogger logger, CancellationToken token, QueryRunContext? __musoqProgressContext, Musoq.Schema.DataSourceEventHandler OnDataSourceProgress, Musoq.Runtime.QueryProgressEventHandler OnQueryProgress, Action<string, QueryPhase> OnPhaseChanged, CteRowResults _cteRowResults)
        {
            var __statement0_aSchema = provider.GetSchema("#native");
            var statement0_aRowsSource = SourceInvocation<Musoq.Evaluator.Tests.LibraryExecutionNativeSourceArgumentQueryTestsFixtures.NativeEntity>.Open(__statement0_aSchema, "rows", new SourceExecutionContext("a:1", sourceExecutionPlans["a:1"], token, __schemaColumns_compiled_a_0, sourceRuntimeSettingsBySourceContextId["a:1"], logger, OnDataSourceProgress) { WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["a:1"].Identity) }, global::Musoq.Schema.SourceArguments.Empty);
            var statement0_aRows = __musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Evaluator.Tests.LibraryExecutionNativeSourceArgumentQueryTestsFixtures.NativeEntity>(statement0_aRowsSource.Chunks, __musoqProgressContext, "a:1") : statement0_aRowsSource.Chunks;
            var statement0 = new List<Statement0Row0>();
            foreach (var aChunk in statement0_aRows)
            {
                if (aChunk is global::Musoq.Schema.DataSources.RowChunk<Musoq.Evaluator.Tests.LibraryExecutionNativeSourceArgumentQueryTestsFixtures.NativeEntity> aChunkView)
                {
                    if (aChunkView.Source is Musoq.Evaluator.Tests.LibraryExecutionNativeSourceArgumentQueryTestsFixtures.NativeEntity[] aChunkViewArray)
                    {
                        int aChunkViewOffset = aChunkView.Offset;
                        for (int aIndex = 0, aIndexCount = aChunkView.Count; aIndex < aIndexCount; ++aIndex)
                        {
                            if ((aIndex & 1023) == 0)
                            {
                                token.ThrowIfCancellationRequested();
                            }

                            var a = aChunkViewArray[aChunkViewOffset + aIndex];
                            int aId = a.Id;
                            var __statement0_bSchema = provider.GetSchema("#native");
                            var statement0_bRowsSource = SourceInvocation<Musoq.Evaluator.Tests.LibraryExecutionNativeSourceArgumentQueryTestsFixtures.NativeEntity>.Open(__statement0_bSchema, "echo", new SourceExecutionContext("b:1", sourceExecutionPlans["b:1"], token, __schemaColumns_compiled_b_2, sourceRuntimeSettingsBySourceContextId["b:1"], logger, OnDataSourceProgress) { WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["b:1"].Identity) }, global::Musoq.Schema.SourceArguments.Create(a.Amount, global::Musoq.Schema.SourceArguments.Create(a.Label, global::Musoq.Schema.SourceArguments.Empty)));
                            var statement0_bRows = __musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Evaluator.Tests.LibraryExecutionNativeSourceArgumentQueryTestsFixtures.NativeEntity>(statement0_bRowsSource.Chunks, __musoqProgressContext, "b:1") : statement0_bRowsSource.Chunks;
                            foreach (var bChunk in statement0_bRows)
                            {
                                if (bChunk is global::Musoq.Schema.DataSources.RowChunk<Musoq.Evaluator.Tests.LibraryExecutionNativeSourceArgumentQueryTestsFixtures.NativeEntity> bChunkView)
                                {
                                    if (bChunkView.Source is Musoq.Evaluator.Tests.LibraryExecutionNativeSourceArgumentQueryTestsFixtures.NativeEntity[] bChunkViewArray)
                                    {
                                        int bChunkViewOffset = bChunkView.Offset;
                                        for (int bIndex = 0, bIndexCount = bChunkView.Count; bIndex < bIndexCount; ++bIndex)
                                        {
                                            if ((bIndex & 1023) == 0)
                                            {
                                                token.ThrowIfCancellationRequested();
                                            }

                                            var b = bChunkViewArray[bChunkViewOffset + bIndex];
                                            statement0.Add(new Statement0Row0(aId, b.Amount, b.Label));
                                        }

                                        continue;
                                    }

                                    if (bChunkView.Source is List<Musoq.Evaluator.Tests.LibraryExecutionNativeSourceArgumentQueryTestsFixtures.NativeEntity> bChunkViewList)
                                    {
                                        int bChunkViewOffset = bChunkView.Offset;
                                        for (int bIndex = 0, bIndexCount = bChunkView.Count; bIndex < bIndexCount; ++bIndex)
                                        {
                                            if ((bIndex & 1023) == 0)
                                            {
                                                token.ThrowIfCancellationRequested();
                                            }

                                            var b = bChunkViewList[bChunkViewOffset + bIndex];
                                            statement0.Add(new Statement0Row0(aId, b.Amount, b.Label));
                                        }

                                        continue;
                                    }
                                }

                                for (int bIndex = 0, bIndexCount = bChunk.Count; bIndex < bIndexCount; ++bIndex)
                                {
                                    if ((bIndex & 1023) == 0)
                                    {
                                        token.ThrowIfCancellationRequested();
                                    }

                                    var b = bChunk[bIndex];
                                    statement0.Add(new Statement0Row0(aId, b.Amount, b.Label));
                                }
                            }
                        }

                        continue;
                    }

                    if (aChunkView.Source is List<Musoq.Evaluator.Tests.LibraryExecutionNativeSourceArgumentQueryTestsFixtures.NativeEntity> aChunkViewList)
                    {
                        int aChunkViewOffset = aChunkView.Offset;
                        for (int aIndex = 0, aIndexCount = aChunkView.Count; aIndex < aIndexCount; ++aIndex)
                        {
                            if ((aIndex & 1023) == 0)
                            {
                                token.ThrowIfCancellationRequested();
                            }

                            var a = aChunkViewList[aChunkViewOffset + aIndex];
                            int aId = a.Id;
                            var __statement0_bSchema = provider.GetSchema("#native");
                            var statement0_bRowsSource = SourceInvocation<Musoq.Evaluator.Tests.LibraryExecutionNativeSourceArgumentQueryTestsFixtures.NativeEntity>.Open(__statement0_bSchema, "echo", new SourceExecutionContext("b:1", sourceExecutionPlans["b:1"], token, __schemaColumns_compiled_b_2, sourceRuntimeSettingsBySourceContextId["b:1"], logger, OnDataSourceProgress) { WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["b:1"].Identity) }, global::Musoq.Schema.SourceArguments.Create(a.Amount, global::Musoq.Schema.SourceArguments.Create(a.Label, global::Musoq.Schema.SourceArguments.Empty)));
                            var statement0_bRows = __musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Evaluator.Tests.LibraryExecutionNativeSourceArgumentQueryTestsFixtures.NativeEntity>(statement0_bRowsSource.Chunks, __musoqProgressContext, "b:1") : statement0_bRowsSource.Chunks;
                            foreach (var bChunk in statement0_bRows)
                            {
                                if (bChunk is global::Musoq.Schema.DataSources.RowChunk<Musoq.Evaluator.Tests.LibraryExecutionNativeSourceArgumentQueryTestsFixtures.NativeEntity> bChunkView)
                                {
                                    if (bChunkView.Source is Musoq.Evaluator.Tests.LibraryExecutionNativeSourceArgumentQueryTestsFixtures.NativeEntity[] bChunkViewArray)
                                    {
                                        int bChunkViewOffset = bChunkView.Offset;
                                        for (int bIndex = 0, bIndexCount = bChunkView.Count; bIndex < bIndexCount; ++bIndex)
                                        {
                                            if ((bIndex & 1023) == 0)
                                            {
                                                token.ThrowIfCancellationRequested();
                                            }

                                            var b = bChunkViewArray[bChunkViewOffset + bIndex];
                                            statement0.Add(new Statement0Row0(aId, b.Amount, b.Label));
                                        }

                                        continue;
                                    }

                                    if (bChunkView.Source is List<Musoq.Evaluator.Tests.LibraryExecutionNativeSourceArgumentQueryTestsFixtures.NativeEntity> bChunkViewList)
                                    {
                                        int bChunkViewOffset = bChunkView.Offset;
                                        for (int bIndex = 0, bIndexCount = bChunkView.Count; bIndex < bIndexCount; ++bIndex)
                                        {
                                            if ((bIndex & 1023) == 0)
                                            {
                                                token.ThrowIfCancellationRequested();
                                            }

                                            var b = bChunkViewList[bChunkViewOffset + bIndex];
                                            statement0.Add(new Statement0Row0(aId, b.Amount, b.Label));
                                        }

                                        continue;
                                    }
                                }

                                for (int bIndex = 0, bIndexCount = bChunk.Count; bIndex < bIndexCount; ++bIndex)
                                {
                                    if ((bIndex & 1023) == 0)
                                    {
                                        token.ThrowIfCancellationRequested();
                                    }

                                    var b = bChunk[bIndex];
                                    statement0.Add(new Statement0Row0(aId, b.Amount, b.Label));
                                }
                            }
                        }

                        continue;
                    }
                }

                for (int aIndex = 0, aIndexCount = aChunk.Count; aIndex < aIndexCount; ++aIndex)
                {
                    if ((aIndex & 1023) == 0)
                    {
                        token.ThrowIfCancellationRequested();
                    }

                    var a = aChunk[aIndex];
                    int aId = a.Id;
                    var __statement0_bSchema = provider.GetSchema("#native");
                    var statement0_bRowsSource = SourceInvocation<Musoq.Evaluator.Tests.LibraryExecutionNativeSourceArgumentQueryTestsFixtures.NativeEntity>.Open(__statement0_bSchema, "echo", new SourceExecutionContext("b:1", sourceExecutionPlans["b:1"], token, __schemaColumns_compiled_b_2, sourceRuntimeSettingsBySourceContextId["b:1"], logger, OnDataSourceProgress) { WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["b:1"].Identity) }, global::Musoq.Schema.SourceArguments.Create(a.Amount, global::Musoq.Schema.SourceArguments.Create(a.Label, global::Musoq.Schema.SourceArguments.Empty)));
                    var statement0_bRows = __musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Evaluator.Tests.LibraryExecutionNativeSourceArgumentQueryTestsFixtures.NativeEntity>(statement0_bRowsSource.Chunks, __musoqProgressContext, "b:1") : statement0_bRowsSource.Chunks;
                    foreach (var bChunk in statement0_bRows)
                    {
                        if (bChunk is global::Musoq.Schema.DataSources.RowChunk<Musoq.Evaluator.Tests.LibraryExecutionNativeSourceArgumentQueryTestsFixtures.NativeEntity> bChunkView)
                        {
                            if (bChunkView.Source is Musoq.Evaluator.Tests.LibraryExecutionNativeSourceArgumentQueryTestsFixtures.NativeEntity[] bChunkViewArray)
                            {
                                int bChunkViewOffset = bChunkView.Offset;
                                for (int bIndex = 0, bIndexCount = bChunkView.Count; bIndex < bIndexCount; ++bIndex)
                                {
                                    if ((bIndex & 1023) == 0)
                                    {
                                        token.ThrowIfCancellationRequested();
                                    }

                                    var b = bChunkViewArray[bChunkViewOffset + bIndex];
                                    statement0.Add(new Statement0Row0(aId, b.Amount, b.Label));
                                }

                                continue;
                            }

                            if (bChunkView.Source is List<Musoq.Evaluator.Tests.LibraryExecutionNativeSourceArgumentQueryTestsFixtures.NativeEntity> bChunkViewList)
                            {
                                int bChunkViewOffset = bChunkView.Offset;
                                for (int bIndex = 0, bIndexCount = bChunkView.Count; bIndex < bIndexCount; ++bIndex)
                                {
                                    if ((bIndex & 1023) == 0)
                                    {
                                        token.ThrowIfCancellationRequested();
                                    }

                                    var b = bChunkViewList[bChunkViewOffset + bIndex];
                                    statement0.Add(new Statement0Row0(aId, b.Amount, b.Label));
                                }

                                continue;
                            }
                        }

                        for (int bIndex = 0, bIndexCount = bChunk.Count; bIndex < bIndexCount; ++bIndex)
                        {
                            if ((bIndex & 1023) == 0)
                            {
                                token.ThrowIfCancellationRequested();
                            }

                            var b = bChunk[bIndex];
                            statement0.Add(new Statement0Row0(aId, b.Amount, b.Label));
                        }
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
                var __op25Handle = profileRecorder?.GetOperatorHandle("op25", "SourceScan") ?? OperatorProfileHandle.None;
                var __op26Handle = profileRecorder?.GetOperatorHandle("op26", "CreateTable") ?? OperatorProfileHandle.None;
                var __op28Handle = profileRecorder?.GetOperatorHandle("op28", "ChunkedForEach") ?? OperatorProfileHandle.None;
                var __op30Handle = profileRecorder?.GetOperatorHandle("op30", "SourceScan") ?? OperatorProfileHandle.None;
                var __op31Handle = profileRecorder?.GetOperatorHandle("op31", "ChunkedForEach") ?? OperatorProfileHandle.None;
                var __op32Handle = profileRecorder?.GetOperatorHandle("op32", "AppendRow") ?? OperatorProfileHandle.None;
                long __op32OutputRows = 0L;
                var __op25Scope = profileRecorder?.BeginOperatorValue(__op25Handle) ?? OperatorProfileValueScope.None;
                var __statement0_aSchema = provider.GetSchema("#native");
                var statement0_aRowsProfile = profileRecorder?.CreateSourceRecorder("a");
                var statement0_aRowsSource = SourceInvocation<Musoq.Evaluator.Tests.LibraryExecutionNativeSourceArgumentQueryTestsFixtures.NativeEntity>.Open(__statement0_aSchema, "rows", new SourceExecutionContext("a:1", sourceExecutionPlans["a:1"], token, __schemaColumns_compiled_a_0, sourceRuntimeSettingsBySourceContextId["a:1"], logger, OnDataSourceProgress, statement0_aRowsProfile == null ? SourceDiagnostics.None : statement0_aRowsProfile.CreateDiagnostics()) { WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["a:1"].Identity) }, global::Musoq.Schema.SourceArguments.Empty);
                var statement0_aRows = statement0_aRowsProfile == null ? __musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Evaluator.Tests.LibraryExecutionNativeSourceArgumentQueryTestsFixtures.NativeEntity>(statement0_aRowsSource.Chunks, __musoqProgressContext, "a:1") : statement0_aRowsSource.Chunks : ProfiledChunkedEnumerable<Musoq.Evaluator.Tests.LibraryExecutionNativeSourceArgumentQueryTestsFixtures.NativeEntity>.Create(__musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Evaluator.Tests.LibraryExecutionNativeSourceArgumentQueryTestsFixtures.NativeEntity>(statement0_aRowsSource.Chunks, __musoqProgressContext, "a:1") : statement0_aRowsSource.Chunks, statement0_aRowsProfile);
                __op25Scope.Dispose();
                var __op26Scope = profileRecorder?.BeginOperatorValue(__op26Handle) ?? OperatorProfileValueScope.None;
                var statement0 = new List<Statement0Row0>();
                __op26Scope.Dispose();
                long __op28InputRows = 0L;
                long __op28OutputRows = 0L;
                var __op28Scope = profileRecorder?.BeginOperatorValue(__op28Handle) ?? OperatorProfileValueScope.None;
                try
                {
                    foreach (var aChunk in statement0_aRows)
                    {
                        if (aChunk is global::Musoq.Schema.DataSources.RowChunk<Musoq.Evaluator.Tests.LibraryExecutionNativeSourceArgumentQueryTestsFixtures.NativeEntity> aChunkView)
                        {
                            if (aChunkView.Source is Musoq.Evaluator.Tests.LibraryExecutionNativeSourceArgumentQueryTestsFixtures.NativeEntity[] aChunkViewArray)
                            {
                                int aChunkViewOffset = aChunkView.Offset;
                                for (int aIndex = 0, aIndexCount = aChunkView.Count; aIndex < aIndexCount; ++aIndex)
                                {
                                    if ((aIndex & 1023) == 0)
                                    {
                                        token.ThrowIfCancellationRequested();
                                    }

                                    var a = aChunkViewArray[aChunkViewOffset + aIndex];
                                    __op28InputRows++;
                                    __op28OutputRows++;
                                    int aId = a.Id;
                                    var __op30Scope = profileRecorder?.BeginOperatorValue(__op30Handle) ?? OperatorProfileValueScope.None;
                                    var __statement0_bSchema = provider.GetSchema("#native");
                                    var statement0_bRowsProfile = profileRecorder?.CreateSourceRecorder("b");
                                    var statement0_bRowsSource = SourceInvocation<Musoq.Evaluator.Tests.LibraryExecutionNativeSourceArgumentQueryTestsFixtures.NativeEntity>.Open(__statement0_bSchema, "echo", new SourceExecutionContext("b:1", sourceExecutionPlans["b:1"], token, __schemaColumns_compiled_b_2, sourceRuntimeSettingsBySourceContextId["b:1"], logger, OnDataSourceProgress, statement0_bRowsProfile == null ? SourceDiagnostics.None : statement0_bRowsProfile.CreateDiagnostics()) { WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["b:1"].Identity) }, global::Musoq.Schema.SourceArguments.Create(a.Amount, global::Musoq.Schema.SourceArguments.Create(a.Label, global::Musoq.Schema.SourceArguments.Empty)));
                                    var statement0_bRows = statement0_bRowsProfile == null ? __musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Evaluator.Tests.LibraryExecutionNativeSourceArgumentQueryTestsFixtures.NativeEntity>(statement0_bRowsSource.Chunks, __musoqProgressContext, "b:1") : statement0_bRowsSource.Chunks : ProfiledChunkedEnumerable<Musoq.Evaluator.Tests.LibraryExecutionNativeSourceArgumentQueryTestsFixtures.NativeEntity>.Create(__musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Evaluator.Tests.LibraryExecutionNativeSourceArgumentQueryTestsFixtures.NativeEntity>(statement0_bRowsSource.Chunks, __musoqProgressContext, "b:1") : statement0_bRowsSource.Chunks, statement0_bRowsProfile);
                                    __op30Scope.Dispose();
                                    long __op31InputRows = 0L;
                                    long __op31OutputRows = 0L;
                                    var __op31Scope = profileRecorder?.BeginOperatorValue(__op31Handle) ?? OperatorProfileValueScope.None;
                                    try
                                    {
                                        foreach (var bChunk in statement0_bRows)
                                        {
                                            if (bChunk is global::Musoq.Schema.DataSources.RowChunk<Musoq.Evaluator.Tests.LibraryExecutionNativeSourceArgumentQueryTestsFixtures.NativeEntity> bChunkView)
                                            {
                                                if (bChunkView.Source is Musoq.Evaluator.Tests.LibraryExecutionNativeSourceArgumentQueryTestsFixtures.NativeEntity[] bChunkViewArray)
                                                {
                                                    int bChunkViewOffset = bChunkView.Offset;
                                                    for (int bIndex = 0, bIndexCount = bChunkView.Count; bIndex < bIndexCount; ++bIndex)
                                                    {
                                                        if ((bIndex & 1023) == 0)
                                                        {
                                                            token.ThrowIfCancellationRequested();
                                                        }

                                                        var b = bChunkViewArray[bChunkViewOffset + bIndex];
                                                        __op31InputRows++;
                                                        __op31OutputRows++;
                                                        statement0.Add(new Statement0Row0(aId, b.Amount, b.Label));
                                                        __op32OutputRows += 1;
                                                    }

                                                    continue;
                                                }

                                                if (bChunkView.Source is List<Musoq.Evaluator.Tests.LibraryExecutionNativeSourceArgumentQueryTestsFixtures.NativeEntity> bChunkViewList)
                                                {
                                                    int bChunkViewOffset = bChunkView.Offset;
                                                    for (int bIndex = 0, bIndexCount = bChunkView.Count; bIndex < bIndexCount; ++bIndex)
                                                    {
                                                        if ((bIndex & 1023) == 0)
                                                        {
                                                            token.ThrowIfCancellationRequested();
                                                        }

                                                        var b = bChunkViewList[bChunkViewOffset + bIndex];
                                                        __op31InputRows++;
                                                        __op31OutputRows++;
                                                        statement0.Add(new Statement0Row0(aId, b.Amount, b.Label));
                                                        __op32OutputRows += 1;
                                                    }

                                                    continue;
                                                }
                                            }

                                            for (int bIndex = 0, bIndexCount = bChunk.Count; bIndex < bIndexCount; ++bIndex)
                                            {
                                                if ((bIndex & 1023) == 0)
                                                {
                                                    token.ThrowIfCancellationRequested();
                                                }

                                                var b = bChunk[bIndex];
                                                __op31InputRows++;
                                                __op31OutputRows++;
                                                statement0.Add(new Statement0Row0(aId, b.Amount, b.Label));
                                                __op32OutputRows += 1;
                                            }
                                        }
                                    }
                                    finally
                                    {
                                        __op31Scope.AddInputRows(__op31InputRows);
                                        __op31Scope.AddOutputRows(__op31OutputRows);
                                        __op31Scope.Dispose();
                                    }
                                }

                                continue;
                            }

                            if (aChunkView.Source is List<Musoq.Evaluator.Tests.LibraryExecutionNativeSourceArgumentQueryTestsFixtures.NativeEntity> aChunkViewList)
                            {
                                int aChunkViewOffset = aChunkView.Offset;
                                for (int aIndex = 0, aIndexCount = aChunkView.Count; aIndex < aIndexCount; ++aIndex)
                                {
                                    if ((aIndex & 1023) == 0)
                                    {
                                        token.ThrowIfCancellationRequested();
                                    }

                                    var a = aChunkViewList[aChunkViewOffset + aIndex];
                                    __op28InputRows++;
                                    __op28OutputRows++;
                                    int aId = a.Id;
                                    var __op30Scope = profileRecorder?.BeginOperatorValue(__op30Handle) ?? OperatorProfileValueScope.None;
                                    var __statement0_bSchema = provider.GetSchema("#native");
                                    var statement0_bRowsProfile = profileRecorder?.CreateSourceRecorder("b");
                                    var statement0_bRowsSource = SourceInvocation<Musoq.Evaluator.Tests.LibraryExecutionNativeSourceArgumentQueryTestsFixtures.NativeEntity>.Open(__statement0_bSchema, "echo", new SourceExecutionContext("b:1", sourceExecutionPlans["b:1"], token, __schemaColumns_compiled_b_2, sourceRuntimeSettingsBySourceContextId["b:1"], logger, OnDataSourceProgress, statement0_bRowsProfile == null ? SourceDiagnostics.None : statement0_bRowsProfile.CreateDiagnostics()) { WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["b:1"].Identity) }, global::Musoq.Schema.SourceArguments.Create(a.Amount, global::Musoq.Schema.SourceArguments.Create(a.Label, global::Musoq.Schema.SourceArguments.Empty)));
                                    var statement0_bRows = statement0_bRowsProfile == null ? __musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Evaluator.Tests.LibraryExecutionNativeSourceArgumentQueryTestsFixtures.NativeEntity>(statement0_bRowsSource.Chunks, __musoqProgressContext, "b:1") : statement0_bRowsSource.Chunks : ProfiledChunkedEnumerable<Musoq.Evaluator.Tests.LibraryExecutionNativeSourceArgumentQueryTestsFixtures.NativeEntity>.Create(__musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Evaluator.Tests.LibraryExecutionNativeSourceArgumentQueryTestsFixtures.NativeEntity>(statement0_bRowsSource.Chunks, __musoqProgressContext, "b:1") : statement0_bRowsSource.Chunks, statement0_bRowsProfile);
                                    __op30Scope.Dispose();
                                    long __op31InputRows = 0L;
                                    long __op31OutputRows = 0L;
                                    var __op31Scope = profileRecorder?.BeginOperatorValue(__op31Handle) ?? OperatorProfileValueScope.None;
                                    try
                                    {
                                        foreach (var bChunk in statement0_bRows)
                                        {
                                            if (bChunk is global::Musoq.Schema.DataSources.RowChunk<Musoq.Evaluator.Tests.LibraryExecutionNativeSourceArgumentQueryTestsFixtures.NativeEntity> bChunkView)
                                            {
                                                if (bChunkView.Source is Musoq.Evaluator.Tests.LibraryExecutionNativeSourceArgumentQueryTestsFixtures.NativeEntity[] bChunkViewArray)
                                                {
                                                    int bChunkViewOffset = bChunkView.Offset;
                                                    for (int bIndex = 0, bIndexCount = bChunkView.Count; bIndex < bIndexCount; ++bIndex)
                                                    {
                                                        if ((bIndex & 1023) == 0)
                                                        {
                                                            token.ThrowIfCancellationRequested();
                                                        }

                                                        var b = bChunkViewArray[bChunkViewOffset + bIndex];
                                                        __op31InputRows++;
                                                        __op31OutputRows++;
                                                        statement0.Add(new Statement0Row0(aId, b.Amount, b.Label));
                                                        __op32OutputRows += 1;
                                                    }

                                                    continue;
                                                }

                                                if (bChunkView.Source is List<Musoq.Evaluator.Tests.LibraryExecutionNativeSourceArgumentQueryTestsFixtures.NativeEntity> bChunkViewList)
                                                {
                                                    int bChunkViewOffset = bChunkView.Offset;
                                                    for (int bIndex = 0, bIndexCount = bChunkView.Count; bIndex < bIndexCount; ++bIndex)
                                                    {
                                                        if ((bIndex & 1023) == 0)
                                                        {
                                                            token.ThrowIfCancellationRequested();
                                                        }

                                                        var b = bChunkViewList[bChunkViewOffset + bIndex];
                                                        __op31InputRows++;
                                                        __op31OutputRows++;
                                                        statement0.Add(new Statement0Row0(aId, b.Amount, b.Label));
                                                        __op32OutputRows += 1;
                                                    }

                                                    continue;
                                                }
                                            }

                                            for (int bIndex = 0, bIndexCount = bChunk.Count; bIndex < bIndexCount; ++bIndex)
                                            {
                                                if ((bIndex & 1023) == 0)
                                                {
                                                    token.ThrowIfCancellationRequested();
                                                }

                                                var b = bChunk[bIndex];
                                                __op31InputRows++;
                                                __op31OutputRows++;
                                                statement0.Add(new Statement0Row0(aId, b.Amount, b.Label));
                                                __op32OutputRows += 1;
                                            }
                                        }
                                    }
                                    finally
                                    {
                                        __op31Scope.AddInputRows(__op31InputRows);
                                        __op31Scope.AddOutputRows(__op31OutputRows);
                                        __op31Scope.Dispose();
                                    }
                                }

                                continue;
                            }
                        }

                        for (int aIndex = 0, aIndexCount = aChunk.Count; aIndex < aIndexCount; ++aIndex)
                        {
                            if ((aIndex & 1023) == 0)
                            {
                                token.ThrowIfCancellationRequested();
                            }

                            var a = aChunk[aIndex];
                            __op28InputRows++;
                            __op28OutputRows++;
                            int aId = a.Id;
                            var __op30Scope = profileRecorder?.BeginOperatorValue(__op30Handle) ?? OperatorProfileValueScope.None;
                            var __statement0_bSchema = provider.GetSchema("#native");
                            var statement0_bRowsProfile = profileRecorder?.CreateSourceRecorder("b");
                            var statement0_bRowsSource = SourceInvocation<Musoq.Evaluator.Tests.LibraryExecutionNativeSourceArgumentQueryTestsFixtures.NativeEntity>.Open(__statement0_bSchema, "echo", new SourceExecutionContext("b:1", sourceExecutionPlans["b:1"], token, __schemaColumns_compiled_b_2, sourceRuntimeSettingsBySourceContextId["b:1"], logger, OnDataSourceProgress, statement0_bRowsProfile == null ? SourceDiagnostics.None : statement0_bRowsProfile.CreateDiagnostics()) { WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["b:1"].Identity) }, global::Musoq.Schema.SourceArguments.Create(a.Amount, global::Musoq.Schema.SourceArguments.Create(a.Label, global::Musoq.Schema.SourceArguments.Empty)));
                            var statement0_bRows = statement0_bRowsProfile == null ? __musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Evaluator.Tests.LibraryExecutionNativeSourceArgumentQueryTestsFixtures.NativeEntity>(statement0_bRowsSource.Chunks, __musoqProgressContext, "b:1") : statement0_bRowsSource.Chunks : ProfiledChunkedEnumerable<Musoq.Evaluator.Tests.LibraryExecutionNativeSourceArgumentQueryTestsFixtures.NativeEntity>.Create(__musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Evaluator.Tests.LibraryExecutionNativeSourceArgumentQueryTestsFixtures.NativeEntity>(statement0_bRowsSource.Chunks, __musoqProgressContext, "b:1") : statement0_bRowsSource.Chunks, statement0_bRowsProfile);
                            __op30Scope.Dispose();
                            long __op31InputRows = 0L;
                            long __op31OutputRows = 0L;
                            var __op31Scope = profileRecorder?.BeginOperatorValue(__op31Handle) ?? OperatorProfileValueScope.None;
                            try
                            {
                                foreach (var bChunk in statement0_bRows)
                                {
                                    if (bChunk is global::Musoq.Schema.DataSources.RowChunk<Musoq.Evaluator.Tests.LibraryExecutionNativeSourceArgumentQueryTestsFixtures.NativeEntity> bChunkView)
                                    {
                                        if (bChunkView.Source is Musoq.Evaluator.Tests.LibraryExecutionNativeSourceArgumentQueryTestsFixtures.NativeEntity[] bChunkViewArray)
                                        {
                                            int bChunkViewOffset = bChunkView.Offset;
                                            for (int bIndex = 0, bIndexCount = bChunkView.Count; bIndex < bIndexCount; ++bIndex)
                                            {
                                                if ((bIndex & 1023) == 0)
                                                {
                                                    token.ThrowIfCancellationRequested();
                                                }

                                                var b = bChunkViewArray[bChunkViewOffset + bIndex];
                                                __op31InputRows++;
                                                __op31OutputRows++;
                                                statement0.Add(new Statement0Row0(aId, b.Amount, b.Label));
                                                __op32OutputRows += 1;
                                            }

                                            continue;
                                        }

                                        if (bChunkView.Source is List<Musoq.Evaluator.Tests.LibraryExecutionNativeSourceArgumentQueryTestsFixtures.NativeEntity> bChunkViewList)
                                        {
                                            int bChunkViewOffset = bChunkView.Offset;
                                            for (int bIndex = 0, bIndexCount = bChunkView.Count; bIndex < bIndexCount; ++bIndex)
                                            {
                                                if ((bIndex & 1023) == 0)
                                                {
                                                    token.ThrowIfCancellationRequested();
                                                }

                                                var b = bChunkViewList[bChunkViewOffset + bIndex];
                                                __op31InputRows++;
                                                __op31OutputRows++;
                                                statement0.Add(new Statement0Row0(aId, b.Amount, b.Label));
                                                __op32OutputRows += 1;
                                            }

                                            continue;
                                        }
                                    }

                                    for (int bIndex = 0, bIndexCount = bChunk.Count; bIndex < bIndexCount; ++bIndex)
                                    {
                                        if ((bIndex & 1023) == 0)
                                        {
                                            token.ThrowIfCancellationRequested();
                                        }

                                        var b = bChunk[bIndex];
                                        __op31InputRows++;
                                        __op31OutputRows++;
                                        statement0.Add(new Statement0Row0(aId, b.Amount, b.Label));
                                        __op32OutputRows += 1;
                                    }
                                }
                            }
                            finally
                            {
                                __op31Scope.AddInputRows(__op31InputRows);
                                __op31Scope.AddOutputRows(__op31OutputRows);
                                __op31Scope.Dispose();
                            }
                        }
                    }
                }
                finally
                {
                    __op28Scope.AddInputRows(__op28InputRows);
                    __op28Scope.AddOutputRows(__op28OutputRows);
                    __op28Scope.Dispose();
                }

                if (__op32OutputRows > 0L)
                    profileRecorder?.AddOperatorOutputRows(__op32Handle, __op32OutputRows);
                return statement0;
            }
            catch (Exception __profileException)when (profileRecorder != null && profileRecorder.RecordActiveOperatorException(__profileException, __profileScopeDepth))
            {
                profileRecorder.DisposeActiveOperatorScopes(__profileScopeDepth);
                throw;
            }
        }

        private sealed class CteRowResults
        {
            public List<Statement0Row0> Slot0;
        }

        private sealed class ResultRow0 : Row
        {
            public ResultRow0(int __value0, decimal? __value1, string __value2)
            {
                Id = __value0;
                Amount = __value1;
                Label = __value2;
            }

            public decimal? Amount { get; private set; }
            public override int Count => 3;
            public int Id { get; private set; }
            public string Label { get; private set; }

            public override void AssignValue<T>(int columnNumber, T value)
            {
                global::Musoq.Runtime.Tables.TypedColumnRead.Discard<T>(columnNumber switch
                {
                    0 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.Id = global::Musoq.Runtime.Tables.TypedColumnRead.Read<int, T>(value)),
                    1 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, decimal?>(this.Amount = global::Musoq.Runtime.Tables.TypedColumnRead.Read<decimal?, T>(value)),
                    2 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, string>(this.Label = global::Musoq.Runtime.Tables.TypedColumnRead.Read<string, T>(value)),
                    _ => throw new ArgumentOutOfRangeException(nameof(columnNumber))
                });
            }

            public override T GetValue<T>(int columnIndex) => columnIndex switch
            {
                0 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.Id),
                1 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, decimal?>(this.Amount),
                2 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, string>(this.Label),
                _ => throw new ArgumentOutOfRangeException(nameof(columnIndex))
            };
            public override bool HasColumn(string name) => name switch
            {
                "Id" => true,
                "Amount" => true,
                "Label" => true,
                _ => false

            };
            public override void VisitColumns<TVisitor>(ref TVisitor visitor)
            {
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(0, this.Id, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(1, this.Amount, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(2, this.Label, ref visitor);
            }
        }

        private sealed class ResultShape0 : Row
        {
            public ResultShape0(int Id, decimal? Amount, string Label)
            {
                this.Id = Id;
                this.Amount = Amount;
                this.Label = Label;
            }

            public decimal? Amount { get; private set; }
            public override int Count => 3;
            public int Id { get; private set; }
            public string Label { get; private set; }
            public int __musoqSequence { get; init; }

            public override void AssignValue<T>(int columnNumber, T value)
            {
                global::Musoq.Runtime.Tables.TypedColumnRead.Discard<T>(columnNumber switch
                {
                    0 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.Id = global::Musoq.Runtime.Tables.TypedColumnRead.Read<int, T>(value)),
                    1 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, decimal?>(this.Amount = global::Musoq.Runtime.Tables.TypedColumnRead.Read<decimal?, T>(value)),
                    2 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, string>(this.Label = global::Musoq.Runtime.Tables.TypedColumnRead.Read<string, T>(value)),
                    _ => throw new ArgumentOutOfRangeException(nameof(columnNumber))
                });
            }

            public override T GetValue<T>(int columnIndex) => columnIndex switch
            {
                0 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.Id),
                1 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, decimal?>(this.Amount),
                2 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, string>(this.Label),
                _ => throw new ArgumentOutOfRangeException(nameof(columnIndex))
            };
            public override bool HasColumn(string name) => name switch
            {
                "Id" => true,
                "Amount" => true,
                "Label" => true,
                _ => false

            };
            public override void VisitColumns<TVisitor>(ref TVisitor visitor)
            {
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(0, this.Id, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(1, this.Amount, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(2, this.Label, ref visitor);
            }
        }

        private sealed class Statement0Row0
        {
            public Statement0Row0(int __value0, decimal? __value1, string __value2)
            {
                a_Id = __value0;
                b_Amount = __value1;
                b_Label = __value2;
            }

            public int a_Id { get; }
            public decimal? b_Amount { get; }
            public string b_Label { get; }
        }
    }
}
