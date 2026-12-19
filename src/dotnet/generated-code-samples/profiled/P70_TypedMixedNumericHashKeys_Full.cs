// === Parsed Query ===
/*
select a.Position as LeftPosition, b.Position as RightPosition from #schema.first() a inner join #schema.first() b on a.IntKey = b.LongKey and a.Label = b.Label order by LeftPosition, RightPosition
*/

// === Logical Plan ===
/*
MultiStatement
  Project [a.Position as a.Position, a.IntKey as a.IntKey, a.Label as a.Label, b.Position as b.Position, b.LongKey as b.LongKey, b.Label as b.Label]
    Join [Inner] [((a.IntKey = b.LongKey) AND (a.Label = b.Label))]
      SchemaScan [#schema.first() as a]
      SchemaScan [#schema.first() as b]
  Sort [a.Position, b.Position]
    Project [a.Position as LeftPosition, b.Position as RightPosition]
      CteRef [ab as ab]
*/

// === Physical Plan ===
/*
PhysicalSort [a.Position, b.Position]
  PhysicalProject [a.Position as LeftPosition, b.Position as RightPosition]
    PhysicalHashJoin [Inner] [build: b.Label] [probe: a.Label] [residual: (a.IntKey = b.LongKey)]
      PhysicalSchemaScan [#schema.first() as a]
      PhysicalSchemaScan [#schema.first() as b]
*/

// === Execution Plan ===
/*
ExecutionPlan [compiled]
  Shapes
    SourceEntity [a: MixedInput]
      Position: int <- property Position
      IntKey: int? <- property IntKey
      Label: string <- property Label
    SourceEntity [b: MixedInput]
      Position: int <- property Position
      LongKey: long? <- property LongKey
      Label: string <- property Label
    Generated [ResultRow0]
      LeftPosition: int <- field LeftPosition
      RightPosition: int <- field RightPosition

  Body
    PhaseBoundary [Begin]
    PhaseBoundary [From]
    SourceScan [a: MixedInput] -> aRows
    SourceScan [b: MixedInput] -> bRows
    CreateShapeRows [result: ResultShape0 from ResultRow0]
    CreateHash [bHash: string -> MixedInput]
    PhaseBoundary [Select]
    ChunkedForEach [b in bRows]
      HashAdd [bHash[b.Label] += b]
    ChunkedForEach [a in aRows]
      HashProbe [bHash[a.Label] -> bHashMatches]
        ForEach [b in bHashMatches]
          If [(a.IntKey = b.LongKey)]
            AppendShape [result <- ResultShape0(LeftPosition: a.Position, RightPosition: b.Position)]
    SortOwnedBuffer [result by LeftPosition ASC, RightPosition ASC, stable sequence __musoqSequence]
    ReturnRows [resultSorted: ResultShape0 from owned buffer result]
*/

// === Generated C# ===

// === SyntaxTree:  ===
namespace GeneratedSample_P70_TypedMixedNumericHashKeys_Full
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
            new Column("RightPosition", typeof(int), 1)
        };
        private static readonly IReadOnlyCollection<ISchemaColumn> __schemaColumns_compiled_a_0 = Array.AsReadOnly(new ISchemaColumn[] { new Column("Position", typeof(int), 0), new Column("IntKey", typeof(int?), 1), new Column("Label", typeof(string), 2) });
        private static readonly IReadOnlyCollection<ISchemaColumn> __schemaColumns_compiled_b_1 = Array.AsReadOnly(new ISchemaColumn[] { new Column("Position", typeof(int), 0), new Column("LongKey", typeof(long?), 1), new Column("Label", typeof(string), 2) });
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
                var __musoqExecutionState = ExecutionState.Capture(queryContext.TypedParameters);
                ScriptParameterBinder.ValidateNoUnknownParameters(__musoqExecutionState, Array.Empty<string>());
                OnPhaseChanged("compiled", QueryPhase.Begin);
                OnPhaseChanged("compiled", QueryPhase.From);
                var __aSchema = provider.GetSchema("#schema");
                var aRowsSource = SourceInvocation<Musoq.Evaluator.Tests.LibraryExecutionMixedKeyQueryTestsFixtures.MixedInput>.Open(__aSchema, "first", new SourceExecutionContext("a:1", sourceExecutionPlans["a:1"], token, __schemaColumns_compiled_a_0, sourceRuntimeSettingsBySourceContextId["a:1"], logger, OnDataSourceProgress) { WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["a:1"].Identity) }, global::Musoq.Schema.SourceArguments.Empty);
                var aRows = __musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Evaluator.Tests.LibraryExecutionMixedKeyQueryTestsFixtures.MixedInput>(aRowsSource.Chunks, __musoqProgressContext, "a:1") : aRowsSource.Chunks;
                var __bSchema = provider.GetSchema("#schema");
                var bRowsSource = SourceInvocation<Musoq.Evaluator.Tests.LibraryExecutionMixedKeyQueryTestsFixtures.MixedInput>.Open(__bSchema, "first", new SourceExecutionContext("b:1", sourceExecutionPlans["b:1"], token, __schemaColumns_compiled_b_1, sourceRuntimeSettingsBySourceContextId["b:1"], logger, OnDataSourceProgress) { WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["b:1"].Identity) }, global::Musoq.Schema.SourceArguments.Empty);
                var bRows = __musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Evaluator.Tests.LibraryExecutionMixedKeyQueryTestsFixtures.MixedInput>(bRowsSource.Chunks, __musoqProgressContext, "b:1") : bRowsSource.Chunks;
                var result = new List<ResultShape0>();
                var bHash = new Dictionary<string, HashJoinBucket<Musoq.Evaluator.Tests.LibraryExecutionMixedKeyQueryTestsFixtures.MixedInput>>();
                OnPhaseChanged("compiled", QueryPhase.Select);
                foreach (var bChunk in bRows)
                {
                    if (bChunk is global::Musoq.Schema.DataSources.RowChunk<Musoq.Evaluator.Tests.LibraryExecutionMixedKeyQueryTestsFixtures.MixedInput> bChunkView)
                    {
                        if (bChunkView.Source is Musoq.Evaluator.Tests.LibraryExecutionMixedKeyQueryTestsFixtures.MixedInput[] bChunkViewArray)
                        {
                            int bChunkViewOffset = bChunkView.Offset;
                            for (int bIndex = 0, bIndexCount = bChunkView.Count; bIndex < bIndexCount; ++bIndex)
                            {
                                if ((bIndex & 1023) == 0)
                                {
                                    token.ThrowIfCancellationRequested();
                                }

                                var b = bChunkViewArray[bChunkViewOffset + bIndex];
                                string key = b.Label;
                                if (key == null)
                                    continue;
                                {
                                    ref var matches = ref System.Runtime.InteropServices.CollectionsMarshal.GetValueRefOrAddDefault(bHash, key, out var matchesExists);
                                    if (!matchesExists)
                                    {
                                        matches = new HashJoinBucket<Musoq.Evaluator.Tests.LibraryExecutionMixedKeyQueryTestsFixtures.MixedInput>(b);
                                    }
                                    else
                                    {
                                        matches.Add(b);
                                    }
                                }
                            }

                            continue;
                        }

                        if (bChunkView.Source is List<Musoq.Evaluator.Tests.LibraryExecutionMixedKeyQueryTestsFixtures.MixedInput> bChunkViewList)
                        {
                            int bChunkViewOffset = bChunkView.Offset;
                            for (int bIndex = 0, bIndexCount = bChunkView.Count; bIndex < bIndexCount; ++bIndex)
                            {
                                if ((bIndex & 1023) == 0)
                                {
                                    token.ThrowIfCancellationRequested();
                                }

                                var b = bChunkViewList[bChunkViewOffset + bIndex];
                                string key = b.Label;
                                if (key == null)
                                    continue;
                                {
                                    ref var matches = ref System.Runtime.InteropServices.CollectionsMarshal.GetValueRefOrAddDefault(bHash, key, out var matchesExists);
                                    if (!matchesExists)
                                    {
                                        matches = new HashJoinBucket<Musoq.Evaluator.Tests.LibraryExecutionMixedKeyQueryTestsFixtures.MixedInput>(b);
                                    }
                                    else
                                    {
                                        matches.Add(b);
                                    }
                                }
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
                        string key = b.Label;
                        if (key == null)
                            continue;
                        {
                            ref var matches = ref System.Runtime.InteropServices.CollectionsMarshal.GetValueRefOrAddDefault(bHash, key, out var matchesExists);
                            if (!matchesExists)
                            {
                                matches = new HashJoinBucket<Musoq.Evaluator.Tests.LibraryExecutionMixedKeyQueryTestsFixtures.MixedInput>(b);
                            }
                            else
                            {
                                matches.Add(b);
                            }
                        }
                    }
                }

                foreach (var aChunk in aRows)
                {
                    if (aChunk is global::Musoq.Schema.DataSources.RowChunk<Musoq.Evaluator.Tests.LibraryExecutionMixedKeyQueryTestsFixtures.MixedInput> aChunkView)
                    {
                        if (aChunkView.Source is Musoq.Evaluator.Tests.LibraryExecutionMixedKeyQueryTestsFixtures.MixedInput[] aChunkViewArray)
                        {
                            int aChunkViewOffset = aChunkView.Offset;
                            for (int aIndex = 0, aIndexCount = aChunkView.Count; aIndex < aIndexCount; ++aIndex)
                            {
                                if ((aIndex & 1023) == 0)
                                {
                                    token.ThrowIfCancellationRequested();
                                }

                                var a = aChunkViewArray[aChunkViewOffset + aIndex];
                                string key = a.Label;
                                if (key != null && bHash.TryGetValue(key, out var bHashMatches))
                                {
                                    foreach (var b in bHashMatches)
                                    {
                                        token.ThrowIfCancellationRequested();
                                        if ((Operators.SqlCompare<int?, long?>(a.IntKey, b.LongKey, (int? __sqlLeft, long? __sqlRight) => (__sqlLeft == __sqlRight))) == true)
                                        {
                                            result.Add(new ResultShape0(a.Position, b.Position) { __musoqSequence = result.Count });
                                        }
                                    }
                                }
                            }

                            continue;
                        }

                        if (aChunkView.Source is List<Musoq.Evaluator.Tests.LibraryExecutionMixedKeyQueryTestsFixtures.MixedInput> aChunkViewList)
                        {
                            int aChunkViewOffset = aChunkView.Offset;
                            for (int aIndex = 0, aIndexCount = aChunkView.Count; aIndex < aIndexCount; ++aIndex)
                            {
                                if ((aIndex & 1023) == 0)
                                {
                                    token.ThrowIfCancellationRequested();
                                }

                                var a = aChunkViewList[aChunkViewOffset + aIndex];
                                string key = a.Label;
                                if (key != null && bHash.TryGetValue(key, out var bHashMatches))
                                {
                                    foreach (var b in bHashMatches)
                                    {
                                        token.ThrowIfCancellationRequested();
                                        if ((Operators.SqlCompare<int?, long?>(a.IntKey, b.LongKey, (int? __sqlLeft, long? __sqlRight) => (__sqlLeft == __sqlRight))) == true)
                                        {
                                            result.Add(new ResultShape0(a.Position, b.Position) { __musoqSequence = result.Count });
                                        }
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
                        string key = a.Label;
                        if (key != null && bHash.TryGetValue(key, out var bHashMatches))
                        {
                            foreach (var b in bHashMatches)
                            {
                                token.ThrowIfCancellationRequested();
                                if ((Operators.SqlCompare<int?, long?>(a.IntKey, b.LongKey, (int? __sqlLeft, long? __sqlRight) => (__sqlLeft == __sqlRight))) == true)
                                {
                                    result.Add(new ResultShape0(a.Position, b.Position) { __musoqSequence = result.Count });
                                }
                            }
                        }
                    }
                }

                result.Sort(Comparer<ResultShape0>.Create((left, right) =>
                {
                    var comparison = left.LeftPosition.CompareTo(right.LeftPosition);
                    if (comparison != 0)
                        return comparison;
                    comparison = left.RightPosition.CompareTo(right.RightPosition);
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
                    var __musoqExecutionState = ExecutionState.Capture(queryContext.TypedParameters);
                    ScriptParameterBinder.ValidateNoUnknownParameters(__musoqExecutionState, Array.Empty<string>());
                    var __op15Handle = profileRecorder?.GetOperatorHandle("op15", "PhaseBoundary") ?? OperatorProfileHandle.None;
                    var __op16Handle = profileRecorder?.GetOperatorHandle("op16", "PhaseBoundary") ?? OperatorProfileHandle.None;
                    var __op17Handle = profileRecorder?.GetOperatorHandle("op17", "SourceScan") ?? OperatorProfileHandle.None;
                    var __op18Handle = profileRecorder?.GetOperatorHandle("op18", "SourceScan") ?? OperatorProfileHandle.None;
                    var __op19Handle = profileRecorder?.GetOperatorHandle("op19", "CreateShapeRows") ?? OperatorProfileHandle.None;
                    var __op20Handle = profileRecorder?.GetOperatorHandle("op20", "CreateHash") ?? OperatorProfileHandle.None;
                    var __op21Handle = profileRecorder?.GetOperatorHandle("op21", "PhaseBoundary") ?? OperatorProfileHandle.None;
                    var __op22Handle = profileRecorder?.GetOperatorHandle("op22", "ChunkedForEach") ?? OperatorProfileHandle.None;
                    var __op23Handle = profileRecorder?.GetOperatorHandle("op23", "HashAdd") ?? OperatorProfileHandle.None;
                    var __op24Handle = profileRecorder?.GetOperatorHandle("op24", "ChunkedForEach") ?? OperatorProfileHandle.None;
                    var __op25Handle = profileRecorder?.GetOperatorHandle("op25", "HashProbe") ?? OperatorProfileHandle.None;
                    var __op26Handle = profileRecorder?.GetOperatorHandle("op26", "ForEach") ?? OperatorProfileHandle.None;
                    var __op28Handle = profileRecorder?.GetOperatorHandle("op28", "AppendShape") ?? OperatorProfileHandle.None;
                    var __op29Handle = profileRecorder?.GetOperatorHandle("op29", "SortOwnedBuffer") ?? OperatorProfileHandle.None;
                    long __op23OutputRows = 0L;
                    long __op25InputRows = 0L;
                    long __op26InputRows = 0L;
                    long __op26OutputRows = 0L;
                    long __op28OutputRows = 0L;
                    try
                    {
                        var __op15Scope = profileRecorder?.BeginOperatorValue(__op15Handle) ?? OperatorProfileValueScope.None;
                        OnPhaseChanged("compiled", QueryPhase.Begin);
                        __op15Scope.Dispose();
                        var __op16Scope = profileRecorder?.BeginOperatorValue(__op16Handle) ?? OperatorProfileValueScope.None;
                        OnPhaseChanged("compiled", QueryPhase.From);
                        __op16Scope.Dispose();
                        var __op17Scope = profileRecorder?.BeginOperatorValue(__op17Handle) ?? OperatorProfileValueScope.None;
                        var __aSchema = provider.GetSchema("#schema");
                        var aRowsProfile = profileRecorder?.CreateSourceRecorder("a");
                        var aRowsSource = SourceInvocation<Musoq.Evaluator.Tests.LibraryExecutionMixedKeyQueryTestsFixtures.MixedInput>.Open(__aSchema, "first", new SourceExecutionContext("a:1", sourceExecutionPlans["a:1"], token, __schemaColumns_compiled_a_0, sourceRuntimeSettingsBySourceContextId["a:1"], logger, OnDataSourceProgress, aRowsProfile == null ? SourceDiagnostics.None : aRowsProfile.CreateDiagnostics()) { WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["a:1"].Identity) }, global::Musoq.Schema.SourceArguments.Empty);
                        var aRows = aRowsProfile == null ? __musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Evaluator.Tests.LibraryExecutionMixedKeyQueryTestsFixtures.MixedInput>(aRowsSource.Chunks, __musoqProgressContext, "a:1") : aRowsSource.Chunks : ProfiledChunkedEnumerable<Musoq.Evaluator.Tests.LibraryExecutionMixedKeyQueryTestsFixtures.MixedInput>.Create(__musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Evaluator.Tests.LibraryExecutionMixedKeyQueryTestsFixtures.MixedInput>(aRowsSource.Chunks, __musoqProgressContext, "a:1") : aRowsSource.Chunks, aRowsProfile);
                        __op17Scope.Dispose();
                        var __op18Scope = profileRecorder?.BeginOperatorValue(__op18Handle) ?? OperatorProfileValueScope.None;
                        var __bSchema = provider.GetSchema("#schema");
                        var bRowsProfile = profileRecorder?.CreateSourceRecorder("b");
                        var bRowsSource = SourceInvocation<Musoq.Evaluator.Tests.LibraryExecutionMixedKeyQueryTestsFixtures.MixedInput>.Open(__bSchema, "first", new SourceExecutionContext("b:1", sourceExecutionPlans["b:1"], token, __schemaColumns_compiled_b_1, sourceRuntimeSettingsBySourceContextId["b:1"], logger, OnDataSourceProgress, bRowsProfile == null ? SourceDiagnostics.None : bRowsProfile.CreateDiagnostics()) { WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["b:1"].Identity) }, global::Musoq.Schema.SourceArguments.Empty);
                        var bRows = bRowsProfile == null ? __musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Evaluator.Tests.LibraryExecutionMixedKeyQueryTestsFixtures.MixedInput>(bRowsSource.Chunks, __musoqProgressContext, "b:1") : bRowsSource.Chunks : ProfiledChunkedEnumerable<Musoq.Evaluator.Tests.LibraryExecutionMixedKeyQueryTestsFixtures.MixedInput>.Create(__musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Evaluator.Tests.LibraryExecutionMixedKeyQueryTestsFixtures.MixedInput>(bRowsSource.Chunks, __musoqProgressContext, "b:1") : bRowsSource.Chunks, bRowsProfile);
                        __op18Scope.Dispose();
                        var __op19Scope = profileRecorder?.BeginOperatorValue(__op19Handle) ?? OperatorProfileValueScope.None;
                        var result = new List<ResultShape0>();
                        __op19Scope.Dispose();
                        var __op20Scope = profileRecorder?.BeginOperatorValue(__op20Handle) ?? OperatorProfileValueScope.None;
                        var bHash = new Dictionary<string, HashJoinBucket<Musoq.Evaluator.Tests.LibraryExecutionMixedKeyQueryTestsFixtures.MixedInput>>();
                        __op20Scope.Dispose();
                        var __op21Scope = profileRecorder?.BeginOperatorValue(__op21Handle) ?? OperatorProfileValueScope.None;
                        OnPhaseChanged("compiled", QueryPhase.Select);
                        __op21Scope.Dispose();
                        long __op22InputRows = 0L;
                        long __op22OutputRows = 0L;
                        var __op22Scope = profileRecorder?.BeginOperatorValue(__op22Handle) ?? OperatorProfileValueScope.None;
                        try
                        {
                            foreach (var bChunk in bRows)
                            {
                                if (bChunk is global::Musoq.Schema.DataSources.RowChunk<Musoq.Evaluator.Tests.LibraryExecutionMixedKeyQueryTestsFixtures.MixedInput> bChunkView)
                                {
                                    if (bChunkView.Source is Musoq.Evaluator.Tests.LibraryExecutionMixedKeyQueryTestsFixtures.MixedInput[] bChunkViewArray)
                                    {
                                        int bChunkViewOffset = bChunkView.Offset;
                                        for (int bIndex = 0, bIndexCount = bChunkView.Count; bIndex < bIndexCount; ++bIndex)
                                        {
                                            if ((bIndex & 1023) == 0)
                                            {
                                                token.ThrowIfCancellationRequested();
                                            }

                                            var b = bChunkViewArray[bChunkViewOffset + bIndex];
                                            __op22InputRows++;
                                            __op22OutputRows++;
                                            string key = b.Label;
                                            if (key == null)
                                                continue;
                                            {
                                                ref var matches = ref System.Runtime.InteropServices.CollectionsMarshal.GetValueRefOrAddDefault(bHash, key, out var matchesExists);
                                                if (!matchesExists)
                                                {
                                                    matches = new HashJoinBucket<Musoq.Evaluator.Tests.LibraryExecutionMixedKeyQueryTestsFixtures.MixedInput>(b);
                                                }
                                                else
                                                {
                                                    matches.Add(b);
                                                }
                                            }

                                            __op23OutputRows += 1;
                                        }

                                        continue;
                                    }

                                    if (bChunkView.Source is List<Musoq.Evaluator.Tests.LibraryExecutionMixedKeyQueryTestsFixtures.MixedInput> bChunkViewList)
                                    {
                                        int bChunkViewOffset = bChunkView.Offset;
                                        for (int bIndex = 0, bIndexCount = bChunkView.Count; bIndex < bIndexCount; ++bIndex)
                                        {
                                            if ((bIndex & 1023) == 0)
                                            {
                                                token.ThrowIfCancellationRequested();
                                            }

                                            var b = bChunkViewList[bChunkViewOffset + bIndex];
                                            __op22InputRows++;
                                            __op22OutputRows++;
                                            string key = b.Label;
                                            if (key == null)
                                                continue;
                                            {
                                                ref var matches = ref System.Runtime.InteropServices.CollectionsMarshal.GetValueRefOrAddDefault(bHash, key, out var matchesExists);
                                                if (!matchesExists)
                                                {
                                                    matches = new HashJoinBucket<Musoq.Evaluator.Tests.LibraryExecutionMixedKeyQueryTestsFixtures.MixedInput>(b);
                                                }
                                                else
                                                {
                                                    matches.Add(b);
                                                }
                                            }

                                            __op23OutputRows += 1;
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
                                    __op22InputRows++;
                                    __op22OutputRows++;
                                    string key = b.Label;
                                    if (key == null)
                                        continue;
                                    {
                                        ref var matches = ref System.Runtime.InteropServices.CollectionsMarshal.GetValueRefOrAddDefault(bHash, key, out var matchesExists);
                                        if (!matchesExists)
                                        {
                                            matches = new HashJoinBucket<Musoq.Evaluator.Tests.LibraryExecutionMixedKeyQueryTestsFixtures.MixedInput>(b);
                                        }
                                        else
                                        {
                                            matches.Add(b);
                                        }
                                    }

                                    __op23OutputRows += 1;
                                }
                            }
                        }
                        finally
                        {
                            __op22Scope.AddInputRows(__op22InputRows);
                            __op22Scope.AddOutputRows(__op22OutputRows);
                            __op22Scope.Dispose();
                        }

                        long __op24InputRows = 0L;
                        long __op24OutputRows = 0L;
                        var __op24Scope = profileRecorder?.BeginOperatorValue(__op24Handle) ?? OperatorProfileValueScope.None;
                        try
                        {
                            foreach (var aChunk in aRows)
                            {
                                if (aChunk is global::Musoq.Schema.DataSources.RowChunk<Musoq.Evaluator.Tests.LibraryExecutionMixedKeyQueryTestsFixtures.MixedInput> aChunkView)
                                {
                                    if (aChunkView.Source is Musoq.Evaluator.Tests.LibraryExecutionMixedKeyQueryTestsFixtures.MixedInput[] aChunkViewArray)
                                    {
                                        int aChunkViewOffset = aChunkView.Offset;
                                        for (int aIndex = 0, aIndexCount = aChunkView.Count; aIndex < aIndexCount; ++aIndex)
                                        {
                                            if ((aIndex & 1023) == 0)
                                            {
                                                token.ThrowIfCancellationRequested();
                                            }

                                            var a = aChunkViewArray[aChunkViewOffset + aIndex];
                                            __op24InputRows++;
                                            __op24OutputRows++;
                                            __op25InputRows += 1;
                                            string key = a.Label;
                                            if (key != null && bHash.TryGetValue(key, out var bHashMatches))
                                            {
                                                foreach (var b in bHashMatches)
                                                {
                                                    token.ThrowIfCancellationRequested();
                                                    __op26InputRows++;
                                                    __op26OutputRows++;
                                                    if ((Operators.SqlCompare<int?, long?>(a.IntKey, b.LongKey, (int? __sqlLeft, long? __sqlRight) => (__sqlLeft == __sqlRight))) == true)
                                                    {
                                                        result.Add(new ResultShape0(a.Position, b.Position) { __musoqSequence = result.Count });
                                                        __op28OutputRows += 1;
                                                    }
                                                }
                                            }
                                        }

                                        continue;
                                    }

                                    if (aChunkView.Source is List<Musoq.Evaluator.Tests.LibraryExecutionMixedKeyQueryTestsFixtures.MixedInput> aChunkViewList)
                                    {
                                        int aChunkViewOffset = aChunkView.Offset;
                                        for (int aIndex = 0, aIndexCount = aChunkView.Count; aIndex < aIndexCount; ++aIndex)
                                        {
                                            if ((aIndex & 1023) == 0)
                                            {
                                                token.ThrowIfCancellationRequested();
                                            }

                                            var a = aChunkViewList[aChunkViewOffset + aIndex];
                                            __op24InputRows++;
                                            __op24OutputRows++;
                                            __op25InputRows += 1;
                                            string key = a.Label;
                                            if (key != null && bHash.TryGetValue(key, out var bHashMatches))
                                            {
                                                foreach (var b in bHashMatches)
                                                {
                                                    token.ThrowIfCancellationRequested();
                                                    __op26InputRows++;
                                                    __op26OutputRows++;
                                                    if ((Operators.SqlCompare<int?, long?>(a.IntKey, b.LongKey, (int? __sqlLeft, long? __sqlRight) => (__sqlLeft == __sqlRight))) == true)
                                                    {
                                                        result.Add(new ResultShape0(a.Position, b.Position) { __musoqSequence = result.Count });
                                                        __op28OutputRows += 1;
                                                    }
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
                                    __op24InputRows++;
                                    __op24OutputRows++;
                                    __op25InputRows += 1;
                                    string key = a.Label;
                                    if (key != null && bHash.TryGetValue(key, out var bHashMatches))
                                    {
                                        foreach (var b in bHashMatches)
                                        {
                                            token.ThrowIfCancellationRequested();
                                            __op26InputRows++;
                                            __op26OutputRows++;
                                            if ((Operators.SqlCompare<int?, long?>(a.IntKey, b.LongKey, (int? __sqlLeft, long? __sqlRight) => (__sqlLeft == __sqlRight))) == true)
                                            {
                                                result.Add(new ResultShape0(a.Position, b.Position) { __musoqSequence = result.Count });
                                                __op28OutputRows += 1;
                                            }
                                        }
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

                        var __op29Scope = profileRecorder?.BeginOperatorValue(__op29Handle) ?? OperatorProfileValueScope.None;
                        __op29Scope.AddInputRows(result.Count);
                        result.Sort(Comparer<ResultShape0>.Create((left, right) =>
                        {
                            var comparison = left.LeftPosition.CompareTo(right.LeftPosition);
                            if (comparison != 0)
                                return comparison;
                            comparison = left.RightPosition.CompareTo(right.RightPosition);
                            if (comparison != 0)
                                return comparison;
                            return left.__musoqSequence.CompareTo(right.__musoqSequence);
                        }));
                        __op29Scope.AddOutputRows(result.Count);
                        __op29Scope.Dispose();
                        return result;
                    }
                    finally
                    {
                        if (__op23OutputRows > 0L)
                            profileRecorder?.AddOperatorOutputRows(__op23Handle, __op23OutputRows);
                        if (__op25InputRows > 0L)
                            profileRecorder?.AddOperatorInputRows(__op25Handle, __op25InputRows);
                        if (__op26InputRows > 0L)
                            profileRecorder?.AddOperatorInputRows(__op26Handle, __op26InputRows);
                        if (__op26OutputRows > 0L)
                            profileRecorder?.AddOperatorOutputRows(__op26Handle, __op26OutputRows);
                        if (__op28OutputRows > 0L)
                            profileRecorder?.AddOperatorOutputRows(__op28Handle, __op28OutputRows);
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

        private sealed class ResultRow0 : Row
        {
            public ResultRow0(int __value0, int __value1)
            {
                LeftPosition = __value0;
                RightPosition = __value1;
            }

            public override int Count => 2;
            public int LeftPosition { get; private set; }
            public int RightPosition { get; private set; }

            public override void AssignValue<T>(int columnNumber, T value)
            {
                global::Musoq.Runtime.Tables.TypedColumnRead.Discard<T>(columnNumber switch
                {
                    0 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.LeftPosition = global::Musoq.Runtime.Tables.TypedColumnRead.Read<int, T>(value)),
                    1 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.RightPosition = global::Musoq.Runtime.Tables.TypedColumnRead.Read<int, T>(value)),
                    _ => throw new ArgumentOutOfRangeException(nameof(columnNumber))
                });
            }

            public override T GetValue<T>(int columnIndex) => columnIndex switch
            {
                0 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.LeftPosition),
                1 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.RightPosition),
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
            public ResultShape0(int LeftPosition, int RightPosition)
            {
                this.LeftPosition = LeftPosition;
                this.RightPosition = RightPosition;
            }

            public override int Count => 2;
            public int LeftPosition { get; private set; }
            public int RightPosition { get; private set; }
            public int __musoqSequence { get; init; }

            public override void AssignValue<T>(int columnNumber, T value)
            {
                global::Musoq.Runtime.Tables.TypedColumnRead.Discard<T>(columnNumber switch
                {
                    0 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.LeftPosition = global::Musoq.Runtime.Tables.TypedColumnRead.Read<int, T>(value)),
                    1 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.RightPosition = global::Musoq.Runtime.Tables.TypedColumnRead.Read<int, T>(value)),
                    _ => throw new ArgumentOutOfRangeException(nameof(columnNumber))
                });
            }

            public override T GetValue<T>(int columnIndex) => columnIndex switch
            {
                0 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.LeftPosition),
                1 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.RightPosition),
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
    }
}
