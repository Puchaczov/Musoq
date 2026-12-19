// === Parsed Query ===
/*
select a.Position as LeftPosition, b.Position as RightPosition from #schema.first() a asof left join #schema.first() b on a.Partition = b.Partition and a.Label = b.Label and a.Key >= b.Key tie break by b.Position desc order by LeftPosition
*/

// === Logical Plan ===
/*
MultiStatement
  Project [a.Position as a.Position, a.Partition as a.Partition, a.Label as a.Label, a.Key as a.Key, b.Position as b.Position, b.Partition as b.Partition, b.Label as b.Label, b.Key as b.Key]
    Join [AsofLeft] [(((a.Partition = b.Partition) AND (a.Label = b.Label)) AND (a.Key >= b.Key))] [tie: b.Position DESC]
      SchemaScan [#schema.first() as a]
      SchemaScan [#schema.first() as b]
  Sort [a.Position]
    Project [a.Position as LeftPosition, b.Position as RightPosition]
      CteRef [ab as ab]
*/

// === Physical Plan ===
/*
PhysicalMultiStatement
  PhysicalProject [a.Position as a.Position, b.Position as b.Position]
    PhysicalNestedLoopJoin [AsofLeft] [(((a.Partition = b.Partition) AND (a.Label = b.Label)) AND (a.Key >= b.Key))] [tie: b.Position DESC]
      PhysicalSchemaScan [#schema.first() as a]
      PhysicalSchemaScan [#schema.first() as b]
  PhysicalSort [a.Position]
    PhysicalProject [a.Position as LeftPosition, b.Position as RightPosition]
      PhysicalCteRef [ab as ab]
*/

// === Execution Plan ===
/*
ExecutionPlan [compiled]
  Shapes
    SourceEntity [a: AsOfInput]
      Position: int <- property Position
      Partition: int? <- property Partition
      Label: string <- property Label
      Key: decimal? <- property Key
    SourceEntity [b: AsOfInput]
      Position: int <- property Position
      Partition: int? <- property Partition
      Label: string <- property Label
      Key: decimal? <- property Key
    Generated [Statement0Row0]
      a.Position: int <- field a_Position
      b.Position: int? <- field b_Position
    TableRow [ab]
      a.Position: int <- field a_Position
      b.Position: int? <- field b_Position
    Generated [ResultRow0]
      LeftPosition: int <- field LeftPosition
      RightPosition: int? <- field RightPosition

  Body
    PhaseBoundary [Begin]
    PhaseBoundary [From]
    SourceScan [a: AsOfInput] -> statement0_aRows
    SourceScan [b: AsOfInput] -> statement0_bRows
    CreateTable [statement0: Statement0Row0]
    CreateAsOfIndex [statement0AsOfIndex <- statement0_bRows by bCandidate.Partition, bCandidate.Label, bCandidate.Key; tie bCandidate.Position DESC]
    PhaseBoundary [Select]
    ChunkedForEach [a in statement0_aRows]
      AsOfProbe [b <- statement0_bRows using statement0AsOfIndex where a.Partition = bCandidate.Partition and a.Label = bCandidate.Label and a.Key >= bCandidate.Key tie break by bCandidate.Position DESC]
        AppendRow [statement0 <- Statement0Row0(a.Position: a.Position, b.Position: b.Position)]
      AsOfProbeNoMatch
        AppendRow [statement0 <- Statement0Row0(a.Position: a.Position, b.Position: NULL)]
    StoreTable [statement0 -> _cteRowResults.Slot0: List<Statement0Row0>]
    CreateShapeRows [result: ResultShape0 from ResultRow0]
    ForEach [ab in _cteRowResults.Slot0]
      AppendShape [result <- ResultShape0(LeftPosition: ab.a.Position, RightPosition: ab.b.Position)]
    SortOwnedBuffer [result by LeftPosition ASC, stable sequence __musoqSequence]
    ReturnRows [resultSorted: ResultShape0 from owned buffer result]
*/

// === Generated C# ===

// === SyntaxTree:  ===
namespace GeneratedSample_P71_TypedNullableCompositeAsOf_Full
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
        private static readonly Column[] __columns_compiled_result_2 = new Column[]
        {
            new Column("LeftPosition", typeof(int), 0),
            new Column("RightPosition", typeof(int?), 1)
        };
        private static readonly Column[] __columns_compiled_statement0_1 = new Column[]
        {
            new Column("a.Position", typeof(int), 0),
            new Column("b.Position", typeof(int?), 1)
        };
        private static readonly IReadOnlyCollection<ISchemaColumn> __schemaColumns_compiled_a_0 = Array.AsReadOnly(new ISchemaColumn[] { new Column("Position", typeof(int), 0), new Column("Partition", typeof(int?), 1), new Column("Label", typeof(string), 2), new Column("Key", typeof(decimal?), 3) });
        public ILogger Logger { get; set; }
        public IReadOnlyList<ScriptParameterContract> ParameterContracts { get; } = Array.Empty<ScriptParameterContract>();
        public IReadOnlyList<ScriptParameterDefinition> ParameterDefinitions { get; } = Array.Empty<ScriptParameterDefinition>();
        public ResultColumns ProfileColumns => ResultColumns;
        public ISchemaProvider Provider { get; set; }
        public ResultColumns ResultColumns { get; } = new ResultColumns(__columns_compiled_result_2);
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
                    result.Add(new ResultShape0(ab.a_Position, ab.b_Position) { __musoqSequence = result.Count });
                }

                result.Sort(Comparer<ResultShape0>.Create((left, right) =>
                {
                    var comparison = left.LeftPosition.CompareTo(right.LeftPosition);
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
                    var __op29Handle = profileRecorder?.GetOperatorHandle("op29", "PhaseBoundary") ?? OperatorProfileHandle.None;
                    var __op36Handle = profileRecorder?.GetOperatorHandle("op36", "CreateShapeRows") ?? OperatorProfileHandle.None;
                    var __op37Handle = profileRecorder?.GetOperatorHandle("op37", "ForEach") ?? OperatorProfileHandle.None;
                    var __op38Handle = profileRecorder?.GetOperatorHandle("op38", "AppendShape") ?? OperatorProfileHandle.None;
                    var __op39Handle = profileRecorder?.GetOperatorHandle("op39", "SortOwnedBuffer") ?? OperatorProfileHandle.None;
                    long __op38OutputRows = 0L;
                    try
                    {
                        var __op23Scope = profileRecorder?.BeginOperatorValue(__op23Handle) ?? OperatorProfileValueScope.None;
                        OnPhaseChanged("compiled", QueryPhase.Begin);
                        __op23Scope.Dispose();
                        var __op24Scope = profileRecorder?.BeginOperatorValue(__op24Handle) ?? OperatorProfileValueScope.None;
                        OnPhaseChanged("compiled", QueryPhase.From);
                        __op24Scope.Dispose();
                        var __op29Scope = profileRecorder?.BeginOperatorValue(__op29Handle) ?? OperatorProfileValueScope.None;
                        OnPhaseChanged("compiled", QueryPhase.Select);
                        __op29Scope.Dispose();
                        _cteRowResults.Slot0 = BuildCte0(provider, sourceRuntimeSettingsBySourceContextId, sourceExecutionPlans, logger, token, __musoqProgressContext, OnDataSourceProgress, OnQueryProgress, OnPhaseChanged, profileRecorder, _cteRowResults);
                        var __op36Scope = profileRecorder?.BeginOperatorValue(__op36Handle) ?? OperatorProfileValueScope.None;
                        var result = new List<ResultShape0>();
                        __op36Scope.Dispose();
                        long __op37InputRows = 0L;
                        long __op37OutputRows = 0L;
                        var __op37Scope = profileRecorder?.BeginOperatorValue(__op37Handle) ?? OperatorProfileValueScope.None;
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
                                __op37InputRows++;
                                __op37OutputRows++;
                                result.Add(new ResultShape0(ab.a_Position, ab.b_Position) { __musoqSequence = result.Count });
                                __op38OutputRows += 1;
                            }
                        }
                        finally
                        {
                            __op37Scope.AddInputRows(__op37InputRows);
                            __op37Scope.AddOutputRows(__op37OutputRows);
                            __op37Scope.Dispose();
                        }

                        var __op39Scope = profileRecorder?.BeginOperatorValue(__op39Handle) ?? OperatorProfileValueScope.None;
                        __op39Scope.AddInputRows(result.Count);
                        result.Sort(Comparer<ResultShape0>.Create((left, right) =>
                        {
                            var comparison = left.LeftPosition.CompareTo(right.LeftPosition);
                            if (comparison != 0)
                                return comparison;
                            return left.__musoqSequence.CompareTo(right.__musoqSequence);
                        }));
                        __op39Scope.AddOutputRows(result.Count);
                        __op39Scope.Dispose();
                        return result;
                    }
                    finally
                    {
                        if (__op38OutputRows > 0L)
                            profileRecorder?.AddOperatorOutputRows(__op38Handle, __op38OutputRows);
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
            var __statement0_aSchema = provider.GetSchema("#schema");
            var statement0_aRowsSource = SourceInvocation<Musoq.Evaluator.Tests.LibraryExecutionAsOfQueryTestsFixtures.AsOfInput>.Open(__statement0_aSchema, "first", new SourceExecutionContext("a:1", sourceExecutionPlans["a:1"], token, __schemaColumns_compiled_a_0, sourceRuntimeSettingsBySourceContextId["a:1"], logger, OnDataSourceProgress) { WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["a:1"].Identity) }, global::Musoq.Schema.SourceArguments.Empty);
            var statement0_aRows = __musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Evaluator.Tests.LibraryExecutionAsOfQueryTestsFixtures.AsOfInput>(statement0_aRowsSource.Chunks, __musoqProgressContext, "a:1") : statement0_aRowsSource.Chunks;
            var __statement0_bSchema = provider.GetSchema("#schema");
            var statement0_bRowsSource = SourceInvocation<Musoq.Evaluator.Tests.LibraryExecutionAsOfQueryTestsFixtures.AsOfInput>.Open(__statement0_bSchema, "first", new SourceExecutionContext("b:1", sourceExecutionPlans["b:1"], token, __schemaColumns_compiled_a_0, sourceRuntimeSettingsBySourceContextId["b:1"], logger, OnDataSourceProgress) { WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["b:1"].Identity) }, global::Musoq.Schema.SourceArguments.Empty);
            var statement0_bRows = __musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Evaluator.Tests.LibraryExecutionAsOfQueryTestsFixtures.AsOfInput>(statement0_bRowsSource.Chunks, __musoqProgressContext, "b:1") : statement0_bRowsSource.Chunks;
            var statement0 = new List<Statement0Row0>();
            var statement0AsOfIndex = EvaluationHelper.CreateAsOfIndex<Musoq.Evaluator.Tests.LibraryExecutionAsOfQueryTestsFixtures.AsOfInput, decimal?, ValueTuple<int, string>, int?>(statement0_bRows, (bCandidate) =>
            {
                int? __asOfEqualityPart0 = bCandidate.Partition;
                string __asOfEqualityPart1 = bCandidate.Label;
                var __asOfEquality = new NativeEqualityKey<ValueTuple<int, string>>(true && __asOfEqualityPart0 != null && __asOfEqualityPart1 != null, true && __asOfEqualityPart0 != null && __asOfEqualityPart1 != null ? ((int)__asOfEqualityPart0.GetValueOrDefault(), (string)__asOfEqualityPart1) : default(ValueTuple<int, string>));
                return __asOfEquality;
            }, (bCandidate) => bCandidate.Key, Musoq.Runtime.BinaryOpKind.GreaterOrEqual, (bCandidate) => bCandidate.Position, true, Musoq.Runtime.Ordering.NullOrdering.Default);
            foreach (var aChunk in statement0_aRows)
            {
                if (aChunk is global::Musoq.Schema.DataSources.RowChunk<Musoq.Evaluator.Tests.LibraryExecutionAsOfQueryTestsFixtures.AsOfInput> aChunkView)
                {
                    if (aChunkView.Source is Musoq.Evaluator.Tests.LibraryExecutionAsOfQueryTestsFixtures.AsOfInput[] aChunkViewArray)
                    {
                        int aChunkViewOffset = aChunkView.Offset;
                        for (int aIndex = 0, aIndexCount = aChunkView.Count; aIndex < aIndexCount; ++aIndex)
                        {
                            if ((aIndex & 1023) == 0)
                            {
                                token.ThrowIfCancellationRequested();
                            }

                            var a = aChunkViewArray[aChunkViewOffset + aIndex];
                            {
                                int? bEqualityPart0 = a.Partition;
                                string bEqualityPart1 = a.Label;
                                var bEquality = new NativeEqualityKey<ValueTuple<int, string>>(true && bEqualityPart0 != null && bEqualityPart1 != null, true && bEqualityPart0 != null && bEqualityPart1 != null ? ((int)bEqualityPart0.GetValueOrDefault(), (string)bEqualityPart1) : default(ValueTuple<int, string>));
                                var b = statement0AsOfIndex.Find(bEquality, a.Key);
                                if (b != null)
                                {
                                    statement0.Add(new Statement0Row0(a.Position, b.Position));
                                }
                                else
                                {
                                    statement0.Add(new Statement0Row0(a.Position, null));
                                }
                            }
                        }

                        continue;
                    }

                    if (aChunkView.Source is List<Musoq.Evaluator.Tests.LibraryExecutionAsOfQueryTestsFixtures.AsOfInput> aChunkViewList)
                    {
                        int aChunkViewOffset = aChunkView.Offset;
                        for (int aIndex = 0, aIndexCount = aChunkView.Count; aIndex < aIndexCount; ++aIndex)
                        {
                            if ((aIndex & 1023) == 0)
                            {
                                token.ThrowIfCancellationRequested();
                            }

                            var a = aChunkViewList[aChunkViewOffset + aIndex];
                            {
                                int? bEqualityPart0 = a.Partition;
                                string bEqualityPart1 = a.Label;
                                var bEquality = new NativeEqualityKey<ValueTuple<int, string>>(true && bEqualityPart0 != null && bEqualityPart1 != null, true && bEqualityPart0 != null && bEqualityPart1 != null ? ((int)bEqualityPart0.GetValueOrDefault(), (string)bEqualityPart1) : default(ValueTuple<int, string>));
                                var b = statement0AsOfIndex.Find(bEquality, a.Key);
                                if (b != null)
                                {
                                    statement0.Add(new Statement0Row0(a.Position, b.Position));
                                }
                                else
                                {
                                    statement0.Add(new Statement0Row0(a.Position, null));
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
                    {
                        int? bEqualityPart0 = a.Partition;
                        string bEqualityPart1 = a.Label;
                        var bEquality = new NativeEqualityKey<ValueTuple<int, string>>(true && bEqualityPart0 != null && bEqualityPart1 != null, true && bEqualityPart0 != null && bEqualityPart1 != null ? ((int)bEqualityPart0.GetValueOrDefault(), (string)bEqualityPart1) : default(ValueTuple<int, string>));
                        var b = statement0AsOfIndex.Find(bEquality, a.Key);
                        if (b != null)
                        {
                            statement0.Add(new Statement0Row0(a.Position, b.Position));
                        }
                        else
                        {
                            statement0.Add(new Statement0Row0(a.Position, null));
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
                var __op26Handle = profileRecorder?.GetOperatorHandle("op26", "SourceScan") ?? OperatorProfileHandle.None;
                var __op27Handle = profileRecorder?.GetOperatorHandle("op27", "CreateTable") ?? OperatorProfileHandle.None;
                var __op28Handle = profileRecorder?.GetOperatorHandle("op28", "CreateAsOfIndex") ?? OperatorProfileHandle.None;
                var __op30Handle = profileRecorder?.GetOperatorHandle("op30", "ChunkedForEach") ?? OperatorProfileHandle.None;
                var __op31Handle = profileRecorder?.GetOperatorHandle("op31", "AsOfProbe") ?? OperatorProfileHandle.None;
                var __op32Handle = profileRecorder?.GetOperatorHandle("op32", "AppendRow") ?? OperatorProfileHandle.None;
                var __op34Handle = profileRecorder?.GetOperatorHandle("op34", "AppendRow") ?? OperatorProfileHandle.None;
                long __op32OutputRows = 0L;
                long __op34OutputRows = 0L;
                var __op25Scope = profileRecorder?.BeginOperatorValue(__op25Handle) ?? OperatorProfileValueScope.None;
                var __statement0_aSchema = provider.GetSchema("#schema");
                var statement0_aRowsProfile = profileRecorder?.CreateSourceRecorder("a");
                var statement0_aRowsSource = SourceInvocation<Musoq.Evaluator.Tests.LibraryExecutionAsOfQueryTestsFixtures.AsOfInput>.Open(__statement0_aSchema, "first", new SourceExecutionContext("a:1", sourceExecutionPlans["a:1"], token, __schemaColumns_compiled_a_0, sourceRuntimeSettingsBySourceContextId["a:1"], logger, OnDataSourceProgress, statement0_aRowsProfile == null ? SourceDiagnostics.None : statement0_aRowsProfile.CreateDiagnostics()) { WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["a:1"].Identity) }, global::Musoq.Schema.SourceArguments.Empty);
                var statement0_aRows = statement0_aRowsProfile == null ? __musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Evaluator.Tests.LibraryExecutionAsOfQueryTestsFixtures.AsOfInput>(statement0_aRowsSource.Chunks, __musoqProgressContext, "a:1") : statement0_aRowsSource.Chunks : ProfiledChunkedEnumerable<Musoq.Evaluator.Tests.LibraryExecutionAsOfQueryTestsFixtures.AsOfInput>.Create(__musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Evaluator.Tests.LibraryExecutionAsOfQueryTestsFixtures.AsOfInput>(statement0_aRowsSource.Chunks, __musoqProgressContext, "a:1") : statement0_aRowsSource.Chunks, statement0_aRowsProfile);
                __op25Scope.Dispose();
                var __op26Scope = profileRecorder?.BeginOperatorValue(__op26Handle) ?? OperatorProfileValueScope.None;
                var __statement0_bSchema = provider.GetSchema("#schema");
                var statement0_bRowsProfile = profileRecorder?.CreateSourceRecorder("b");
                var statement0_bRowsSource = SourceInvocation<Musoq.Evaluator.Tests.LibraryExecutionAsOfQueryTestsFixtures.AsOfInput>.Open(__statement0_bSchema, "first", new SourceExecutionContext("b:1", sourceExecutionPlans["b:1"], token, __schemaColumns_compiled_a_0, sourceRuntimeSettingsBySourceContextId["b:1"], logger, OnDataSourceProgress, statement0_bRowsProfile == null ? SourceDiagnostics.None : statement0_bRowsProfile.CreateDiagnostics()) { WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["b:1"].Identity) }, global::Musoq.Schema.SourceArguments.Empty);
                var statement0_bRows = statement0_bRowsProfile == null ? __musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Evaluator.Tests.LibraryExecutionAsOfQueryTestsFixtures.AsOfInput>(statement0_bRowsSource.Chunks, __musoqProgressContext, "b:1") : statement0_bRowsSource.Chunks : ProfiledChunkedEnumerable<Musoq.Evaluator.Tests.LibraryExecutionAsOfQueryTestsFixtures.AsOfInput>.Create(__musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Evaluator.Tests.LibraryExecutionAsOfQueryTestsFixtures.AsOfInput>(statement0_bRowsSource.Chunks, __musoqProgressContext, "b:1") : statement0_bRowsSource.Chunks, statement0_bRowsProfile);
                __op26Scope.Dispose();
                var __op27Scope = profileRecorder?.BeginOperatorValue(__op27Handle) ?? OperatorProfileValueScope.None;
                var statement0 = new List<Statement0Row0>();
                __op27Scope.Dispose();
                var __op28Scope = profileRecorder?.BeginOperatorValue(__op28Handle) ?? OperatorProfileValueScope.None;
                var statement0AsOfIndex = EvaluationHelper.CreateAsOfIndex<Musoq.Evaluator.Tests.LibraryExecutionAsOfQueryTestsFixtures.AsOfInput, decimal?, ValueTuple<int, string>, int?>(statement0_bRows, (bCandidate) =>
                {
                    int? __asOfEqualityPart0 = bCandidate.Partition;
                    string __asOfEqualityPart1 = bCandidate.Label;
                    var __asOfEquality = new NativeEqualityKey<ValueTuple<int, string>>(true && __asOfEqualityPart0 != null && __asOfEqualityPart1 != null, true && __asOfEqualityPart0 != null && __asOfEqualityPart1 != null ? ((int)__asOfEqualityPart0.GetValueOrDefault(), (string)__asOfEqualityPart1) : default(ValueTuple<int, string>));
                    return __asOfEquality;
                }, (bCandidate) => bCandidate.Key, Musoq.Runtime.BinaryOpKind.GreaterOrEqual, (bCandidate) => bCandidate.Position, true, Musoq.Runtime.Ordering.NullOrdering.Default);
                __op28Scope.Dispose();
                long __op30InputRows = 0L;
                long __op30OutputRows = 0L;
                var __op30Scope = profileRecorder?.BeginOperatorValue(__op30Handle) ?? OperatorProfileValueScope.None;
                try
                {
                    foreach (var aChunk in statement0_aRows)
                    {
                        if (aChunk is global::Musoq.Schema.DataSources.RowChunk<Musoq.Evaluator.Tests.LibraryExecutionAsOfQueryTestsFixtures.AsOfInput> aChunkView)
                        {
                            if (aChunkView.Source is Musoq.Evaluator.Tests.LibraryExecutionAsOfQueryTestsFixtures.AsOfInput[] aChunkViewArray)
                            {
                                int aChunkViewOffset = aChunkView.Offset;
                                for (int aIndex = 0, aIndexCount = aChunkView.Count; aIndex < aIndexCount; ++aIndex)
                                {
                                    if ((aIndex & 1023) == 0)
                                    {
                                        token.ThrowIfCancellationRequested();
                                    }

                                    var a = aChunkViewArray[aChunkViewOffset + aIndex];
                                    __op30InputRows++;
                                    __op30OutputRows++;
                                    var __op31Scope = profileRecorder?.BeginOperatorValue(__op31Handle) ?? OperatorProfileValueScope.None;
                                    try
                                    {
                                        {
                                            int? bEqualityPart0 = a.Partition;
                                            string bEqualityPart1 = a.Label;
                                            var bEquality = new NativeEqualityKey<ValueTuple<int, string>>(true && bEqualityPart0 != null && bEqualityPart1 != null, true && bEqualityPart0 != null && bEqualityPart1 != null ? ((int)bEqualityPart0.GetValueOrDefault(), (string)bEqualityPart1) : default(ValueTuple<int, string>));
                                            var b = statement0AsOfIndex.Find(bEquality, a.Key);
                                            if (b != null)
                                            {
                                                statement0.Add(new Statement0Row0(a.Position, b.Position));
                                                __op32OutputRows += 1;
                                            }
                                            else
                                            {
                                                statement0.Add(new Statement0Row0(a.Position, null));
                                                __op34OutputRows += 1;
                                            }
                                        }
                                    }
                                    finally
                                    {
                                        __op31Scope.Dispose();
                                    }
                                }

                                continue;
                            }

                            if (aChunkView.Source is List<Musoq.Evaluator.Tests.LibraryExecutionAsOfQueryTestsFixtures.AsOfInput> aChunkViewList)
                            {
                                int aChunkViewOffset = aChunkView.Offset;
                                for (int aIndex = 0, aIndexCount = aChunkView.Count; aIndex < aIndexCount; ++aIndex)
                                {
                                    if ((aIndex & 1023) == 0)
                                    {
                                        token.ThrowIfCancellationRequested();
                                    }

                                    var a = aChunkViewList[aChunkViewOffset + aIndex];
                                    __op30InputRows++;
                                    __op30OutputRows++;
                                    var __op31Scope = profileRecorder?.BeginOperatorValue(__op31Handle) ?? OperatorProfileValueScope.None;
                                    try
                                    {
                                        {
                                            int? bEqualityPart0 = a.Partition;
                                            string bEqualityPart1 = a.Label;
                                            var bEquality = new NativeEqualityKey<ValueTuple<int, string>>(true && bEqualityPart0 != null && bEqualityPart1 != null, true && bEqualityPart0 != null && bEqualityPart1 != null ? ((int)bEqualityPart0.GetValueOrDefault(), (string)bEqualityPart1) : default(ValueTuple<int, string>));
                                            var b = statement0AsOfIndex.Find(bEquality, a.Key);
                                            if (b != null)
                                            {
                                                statement0.Add(new Statement0Row0(a.Position, b.Position));
                                                __op32OutputRows += 1;
                                            }
                                            else
                                            {
                                                statement0.Add(new Statement0Row0(a.Position, null));
                                                __op34OutputRows += 1;
                                            }
                                        }
                                    }
                                    finally
                                    {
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
                            __op30InputRows++;
                            __op30OutputRows++;
                            var __op31Scope = profileRecorder?.BeginOperatorValue(__op31Handle) ?? OperatorProfileValueScope.None;
                            try
                            {
                                {
                                    int? bEqualityPart0 = a.Partition;
                                    string bEqualityPart1 = a.Label;
                                    var bEquality = new NativeEqualityKey<ValueTuple<int, string>>(true && bEqualityPart0 != null && bEqualityPart1 != null, true && bEqualityPart0 != null && bEqualityPart1 != null ? ((int)bEqualityPart0.GetValueOrDefault(), (string)bEqualityPart1) : default(ValueTuple<int, string>));
                                    var b = statement0AsOfIndex.Find(bEquality, a.Key);
                                    if (b != null)
                                    {
                                        statement0.Add(new Statement0Row0(a.Position, b.Position));
                                        __op32OutputRows += 1;
                                    }
                                    else
                                    {
                                        statement0.Add(new Statement0Row0(a.Position, null));
                                        __op34OutputRows += 1;
                                    }
                                }
                            }
                            finally
                            {
                                __op31Scope.Dispose();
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

                if (__op32OutputRows > 0L)
                    profileRecorder?.AddOperatorOutputRows(__op32Handle, __op32OutputRows);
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

        private sealed class CteRowResults
        {
            public List<Statement0Row0> Slot0;
        }

        private sealed class ResultRow0 : Row
        {
            public ResultRow0(int __value0, int? __value1)
            {
                LeftPosition = __value0;
                RightPosition = __value1;
            }

            public override int Count => 2;
            public int LeftPosition { get; private set; }
            public int? RightPosition { get; private set; }

            public override void AssignValue<T>(int columnNumber, T value)
            {
                global::Musoq.Runtime.Tables.TypedColumnRead.Discard<T>(columnNumber switch
                {
                    0 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.LeftPosition = global::Musoq.Runtime.Tables.TypedColumnRead.Read<int, T>(value)),
                    1 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int?>(this.RightPosition = global::Musoq.Runtime.Tables.TypedColumnRead.Read<int?, T>(value)),
                    _ => throw new ArgumentOutOfRangeException(nameof(columnNumber))
                });
            }

            public override T GetValue<T>(int columnIndex) => columnIndex switch
            {
                0 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.LeftPosition),
                1 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int?>(this.RightPosition),
                _ => throw new ArgumentOutOfRangeException(nameof(columnIndex))
            };
            public override bool HasColumn(string name) => name switch
            {
                "LeftPosition" => true,
                "RightPosition" => true,
                _ => false

            };
            public override void VisitColumns<TVisitor>(ref TVisitor visitor)
            {
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(0, this.LeftPosition, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(1, this.RightPosition, ref visitor);
            }
        }

        private sealed class ResultShape0 : Row
        {
            public ResultShape0(int LeftPosition, int? RightPosition)
            {
                this.LeftPosition = LeftPosition;
                this.RightPosition = RightPosition;
            }

            public override int Count => 2;
            public int LeftPosition { get; private set; }
            public int? RightPosition { get; private set; }
            public int __musoqSequence { get; init; }

            public override void AssignValue<T>(int columnNumber, T value)
            {
                global::Musoq.Runtime.Tables.TypedColumnRead.Discard<T>(columnNumber switch
                {
                    0 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.LeftPosition = global::Musoq.Runtime.Tables.TypedColumnRead.Read<int, T>(value)),
                    1 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int?>(this.RightPosition = global::Musoq.Runtime.Tables.TypedColumnRead.Read<int?, T>(value)),
                    _ => throw new ArgumentOutOfRangeException(nameof(columnNumber))
                });
            }

            public override T GetValue<T>(int columnIndex) => columnIndex switch
            {
                0 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.LeftPosition),
                1 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int?>(this.RightPosition),
                _ => throw new ArgumentOutOfRangeException(nameof(columnIndex))
            };
            public override bool HasColumn(string name) => name switch
            {
                "LeftPosition" => true,
                "RightPosition" => true,
                _ => false

            };
            public override void VisitColumns<TVisitor>(ref TVisitor visitor)
            {
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(0, this.LeftPosition, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(1, this.RightPosition, ref visitor);
            }
        }

        private sealed class Statement0Row0
        {
            public Statement0Row0(int __value0, int? __value1)
            {
                a_Position = __value0;
                b_Position = __value1;
            }

            public int a_Position { get; }
            public int? b_Position { get; }
        }
    }
}
