// === Parsed Query ===
/*
select Position, Sum(Value) over (order by Value range between 2 preceding and 1 following) as Total, Count(Value) over (order by Value range between 2 preceding and 1 following) as Present from #schema.first() order by Position
*/

// === Logical Plan ===
/*
MultiStatement
  Sort [ko3iko.Position]
    Project [ko3iko.Position as Position, WindowRef(0) as Total, WindowRef(1) as Present]
      Window [Sum(idx:0; order: ko3iko.Value; args: ko3iko.Value; frame: range between 2 preceding and 1 following), Count(idx:1; order: ko3iko.Value; args: ko3iko.Value; frame: range between 2 preceding and 1 following)]
        SchemaScan [#schema.first() as ko3iko]
*/

// === Physical Plan ===
/*
PhysicalMultiStatement
  PhysicalSort [ko3iko.Position]
    PhysicalProject [ko3iko.Position as Position, WindowRef(0) as Total, WindowRef(1) as Present]
      PhysicalWindow [Sum(idx:0; order: ko3iko.Value; args: ko3iko.Value; frame: range between 2 preceding and 1 following), Count(idx:1; order: ko3iko.Value; args: ko3iko.Value; frame: range between 2 preceding and 1 following)]
        PhysicalMaterialize
          PhysicalSchemaScan [#schema.first() as ko3iko]
*/

// === Execution Plan ===
/*
ExecutionPlan [compiled]
  Shapes
    SourceEntity [ko3iko: CoverageRow]
      Position: int <- property Position
      Value: int? <- property Value
    Generated [ResultRow0]
      Position: int <- field Position
      Total: int? <- field Total
      Present: long <- field Present

  Body
    PhaseBoundary [Begin]
    PhaseBoundary [From]
    SourceScan [ko3iko: CoverageRow] -> ko3ikoRows
    MaterializeChunked [ko3ikoRows -> resultWindowRows]
    ComputeSumWindowKernel[BoundedRows] [resultSums0 <- resultWindowRows value ko3iko.Value order by ko3iko.Value ASC frame range between 2 preceding and 1 following] [reuse peer frame] [bounds: resultSums0]
    ComputeCountWindowKernel[BoundedRows] [resultCounts1 <- resultWindowRows value ko3iko.Value order by ko3iko.Value ASC frame range between 2 preceding and 1 following] shared values resultSums0BatchValues [reuse peer frame] [bounds: resultSums0]
    CreateShapeRows [result: ResultShape0 from ResultRow0]
    ForEachIndexed [windowIndex, ko3iko in resultWindowRows]
      AppendShape [result <- ResultShape0(Position: ko3iko.Position, Total: resultSums0[windowIndex], Present: resultCounts1[windowIndex])]
    SortOwnedBuffer [result by Position ASC, stable sequence __musoqSequence]
    ReturnRows [resultSorted: ResultShape0 from owned buffer result]
    PhaseBoundary [Select]
*/

// === Generated C# ===

// === SyntaxTree:  ===
namespace GeneratedSample_P91_NativeNumericRangeOffsets_Full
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
        private static readonly Column[] __columns_compiled_result_1 = new Column[]
        {
            new Column("Position", typeof(int), 0),
            new Column("Total", typeof(int?), 1),
            new Column("Present", typeof(long), 2)
        };
        private static readonly IReadOnlyCollection<ISchemaColumn> __schemaColumns_compiled_ko3iko_0 = Array.AsReadOnly(new ISchemaColumn[] { new Column("Position", typeof(int), 0), new Column("Value", typeof(int?), 1) });
        public ILogger Logger { get; set; }
        public IReadOnlyList<ScriptParameterContract> ParameterContracts { get; } = Array.Empty<ScriptParameterContract>();
        public IReadOnlyList<ScriptParameterDefinition> ParameterDefinitions { get; } = Array.Empty<ScriptParameterDefinition>();
        public ResultColumns ProfileColumns => ResultColumns;
        public ISchemaProvider Provider { get; set; }
        public ResultColumns ResultColumns { get; } = new ResultColumns(__columns_compiled_result_1);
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
                var __ko3ikoSchema = provider.GetSchema("#schema");
                var ko3ikoRowsSource = SourceInvocation<Musoq.Evaluator.Tests.LibraryExecutionCoverageQueryTestsFixtures.CoverageRow>.Open(__ko3ikoSchema, "first", new SourceExecutionContext("ko3iko:1", sourceExecutionPlans["ko3iko:1"], token, __schemaColumns_compiled_ko3iko_0, sourceRuntimeSettingsBySourceContextId["ko3iko:1"], logger, OnDataSourceProgress) { WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["ko3iko:1"].Identity) }, global::Musoq.Schema.SourceArguments.Empty);
                var ko3ikoRows = __musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Evaluator.Tests.LibraryExecutionCoverageQueryTestsFixtures.CoverageRow>(ko3ikoRowsSource.Chunks, __musoqProgressContext, "ko3iko:1") : ko3ikoRowsSource.Chunks;
                var resultWindowRows = EvaluationHelper.MaterializeChunkedRowsList(ko3ikoRows);
                var resultSums0FrameStarts = new int[resultWindowRows.Count];
                var resultSums0FrameEnds = new int[resultWindowRows.Count];
                var resultSums0OrderKeys = new WindowResultSums0OrderKeysKey[resultWindowRows.Count];
                var resultSums0RangeKeys = new int? [resultWindowRows.Count];
                for (int windowIndex = 0; windowIndex < resultWindowRows.Count; ++windowIndex)
                {
                    Musoq.Evaluator.Tests.LibraryExecutionCoverageQueryTestsFixtures.CoverageRow ko3iko = resultWindowRows[windowIndex];
                    resultSums0OrderKeys[windowIndex] = new WindowResultSums0OrderKeysKey(ko3iko.Value);
                    resultSums0RangeKeys[windowIndex] = (int?)resultSums0OrderKeys[windowIndex].RawValues;
                }

                var resultSums0Partitions = WindowFunctionHelpers.ResolvePartitionSet(resultWindowRows.Count);
                WindowFunctionHelpers.SortStructPartitionSetInPlace(resultSums0Partitions, resultSums0OrderKeys, false);
                var resultSums0 = new int? [resultWindowRows.Count];
                var resultSums0BatchValues = new int? [resultWindowRows.Count];
                for (int resultSums0CaptureIndex = 0; resultSums0CaptureIndex < resultWindowRows.Count; ++resultSums0CaptureIndex)
                {
                    Musoq.Evaluator.Tests.LibraryExecutionCoverageQueryTestsFixtures.CoverageRow ko3iko = resultWindowRows[resultSums0CaptureIndex];
                    resultSums0BatchValues[resultSums0CaptureIndex] = (int?)ko3iko.Value;
                }

                for (int resultSums0PartitionSetIndex = 0; resultSums0PartitionSetIndex < resultSums0Partitions.PartitionCount; ++resultSums0PartitionSetIndex)
                {
                    var resultSums0PartitionStart = resultSums0Partitions.GetStart(resultSums0PartitionSetIndex);
                    var resultSums0PartitionCount = resultSums0Partitions.GetLength(resultSums0PartitionSetIndex);
                    var resultSums0PartitionIndices = resultSums0Partitions.Indices;
                    Musoq.Plugins.SumAggregateKernel<int>.State resultSums0State = default(Musoq.Plugins.SumAggregateKernel<int>.State)!;
                    Musoq.Plugins.SumAggregateKernel<int>.Reset(ref resultSums0State);
                    for (int resultSums0PartitionIndex = 0; resultSums0PartitionIndex < resultSums0PartitionCount; ++resultSums0PartitionIndex)
                    {
                        var resultSums0OutputIndex = resultSums0PartitionIndices[resultSums0PartitionStart + resultSums0PartitionIndex];
                        if (resultSums0PartitionIndex > 0)
                        {
                            var resultSums0PreviousPeer = resultSums0PartitionIndices[resultSums0PartitionStart + resultSums0PartitionIndex - 1];
                            if (resultSums0RangeKeys[resultSums0PreviousPeer] == resultSums0RangeKeys[resultSums0OutputIndex])
                            {
                                resultSums0[resultSums0OutputIndex] = resultSums0[resultSums0PreviousPeer];
                                continue;
                            }
                        }

                        var resultSums0FrameStart = resultSums0FrameStarts[resultSums0OutputIndex] = WindowFunctionHelpers.ResolveRangeFrameStart(resultSums0RangeKeys, resultSums0OrderKeys, resultSums0PartitionIndices, resultSums0PartitionStart, resultSums0PartitionCount, resultSums0PartitionIndex, -2, false, true);
                        var resultSums0FrameEnd = resultSums0FrameEnds[resultSums0OutputIndex] = WindowFunctionHelpers.ResolveRangeFrameEnd(resultSums0RangeKeys, resultSums0OrderKeys, resultSums0PartitionIndices, resultSums0PartitionStart, resultSums0PartitionCount, resultSums0PartitionIndex, 1, false, true);
                        Musoq.Plugins.SumAggregateKernel<int>.Reset(ref resultSums0State);
                        for (var resultSums0FrameIndex = Math.Max(0, resultSums0FrameStart); resultSums0FrameIndex <= resultSums0FrameEnd && resultSums0FrameIndex < resultSums0PartitionCount; resultSums0FrameIndex++)
                        {
                            var resultSums0CurrentIndex = resultSums0PartitionIndices[resultSums0PartitionStart + resultSums0FrameIndex];
                            Musoq.Plugins.SumAggregateKernel<int>.Set(ref resultSums0State, (int?)resultSums0BatchValues[resultSums0CurrentIndex]);
                        }

                        resultSums0[resultSums0OutputIndex] = Musoq.Plugins.SumAggregateKernel<int>.Get(in resultSums0State);
                    }
                }

                var resultCounts1 = new long[resultWindowRows.Count];
                for (int resultCounts1PartitionSetIndex = 0; resultCounts1PartitionSetIndex < resultSums0Partitions.PartitionCount; ++resultCounts1PartitionSetIndex)
                {
                    var resultCounts1PartitionStart = resultSums0Partitions.GetStart(resultCounts1PartitionSetIndex);
                    var resultCounts1PartitionCount = resultSums0Partitions.GetLength(resultCounts1PartitionSetIndex);
                    var resultCounts1PartitionIndices = resultSums0Partitions.Indices;
                    Musoq.Plugins.CountNullableAggregateKernel<int>.State resultCounts1State = default(Musoq.Plugins.CountNullableAggregateKernel<int>.State)!;
                    Musoq.Plugins.CountNullableAggregateKernel<int>.Reset(ref resultCounts1State);
                    for (int resultCounts1PartitionIndex = 0; resultCounts1PartitionIndex < resultCounts1PartitionCount; ++resultCounts1PartitionIndex)
                    {
                        var resultCounts1OutputIndex = resultCounts1PartitionIndices[resultCounts1PartitionStart + resultCounts1PartitionIndex];
                        if (resultCounts1PartitionIndex > 0)
                        {
                            var resultCounts1PreviousPeer = resultCounts1PartitionIndices[resultCounts1PartitionStart + resultCounts1PartitionIndex - 1];
                            if (resultSums0RangeKeys[resultCounts1PreviousPeer] == resultSums0RangeKeys[resultCounts1OutputIndex])
                            {
                                resultCounts1[resultCounts1OutputIndex] = resultCounts1[resultCounts1PreviousPeer];
                                continue;
                            }
                        }

                        var resultCounts1FrameStart = resultSums0FrameStarts[resultCounts1OutputIndex];
                        var resultCounts1FrameEnd = resultSums0FrameEnds[resultCounts1OutputIndex];
                        Musoq.Plugins.CountNullableAggregateKernel<int>.Reset(ref resultCounts1State);
                        for (var resultCounts1FrameIndex = Math.Max(0, resultCounts1FrameStart); resultCounts1FrameIndex <= resultCounts1FrameEnd && resultCounts1FrameIndex < resultCounts1PartitionCount; resultCounts1FrameIndex++)
                        {
                            var resultCounts1CurrentIndex = resultCounts1PartitionIndices[resultCounts1PartitionStart + resultCounts1FrameIndex];
                            Musoq.Plugins.CountNullableAggregateKernel<int>.Set(ref resultCounts1State, (int?)resultSums0BatchValues[resultCounts1CurrentIndex]);
                        }

                        resultCounts1[resultCounts1OutputIndex] = Musoq.Plugins.CountNullableAggregateKernel<int>.Get(in resultCounts1State);
                    }
                }

                var result = new List<ResultShape0>(resultWindowRows.Count);
                for (int windowIndex = 0; windowIndex < resultWindowRows.Count; ++windowIndex)
                {
                    if ((windowIndex & 1023) == 0)
                    {
                        token.ThrowIfCancellationRequested();
                    }

                    Musoq.Evaluator.Tests.LibraryExecutionCoverageQueryTestsFixtures.CoverageRow ko3iko = resultWindowRows[windowIndex];
                    result.Add(new ResultShape0(ko3iko.Position, (int?)resultSums0[windowIndex], (long)resultCounts1[windowIndex]) { __musoqSequence = result.Count });
                }

                result.Sort(Comparer<ResultShape0>.Create((left, right) =>
                {
                    var comparison = left.Position.CompareTo(right.Position);
                    if (comparison != 0)
                        return comparison;
                    return left.__musoqSequence.CompareTo(right.__musoqSequence);
                }));
                OnPhaseChanged("compiled", QueryPhase.Select);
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
                    var __op11Handle = profileRecorder?.GetOperatorHandle("op11", "PhaseBoundary") ?? OperatorProfileHandle.None;
                    var __op12Handle = profileRecorder?.GetOperatorHandle("op12", "PhaseBoundary") ?? OperatorProfileHandle.None;
                    var __op13Handle = profileRecorder?.GetOperatorHandle("op13", "SourceScan") ?? OperatorProfileHandle.None;
                    var __op14Handle = profileRecorder?.GetOperatorHandle("op14", "MaterializeChunked") ?? OperatorProfileHandle.None;
                    var __op15Handle = profileRecorder?.GetOperatorHandle("op15", "ComputeSumWindowKernel") ?? OperatorProfileHandle.None;
                    var __op16Handle = profileRecorder?.GetOperatorHandle("op16", "ComputeCountWindowKernel") ?? OperatorProfileHandle.None;
                    var __op17Handle = profileRecorder?.GetOperatorHandle("op17", "CreateShapeRows") ?? OperatorProfileHandle.None;
                    var __op18Handle = profileRecorder?.GetOperatorHandle("op18", "ForEachIndexed") ?? OperatorProfileHandle.None;
                    var __op19Handle = profileRecorder?.GetOperatorHandle("op19", "AppendShape") ?? OperatorProfileHandle.None;
                    var __op20Handle = profileRecorder?.GetOperatorHandle("op20", "SortOwnedBuffer") ?? OperatorProfileHandle.None;
                    var __op22Handle = profileRecorder?.GetOperatorHandle("op22", "PhaseBoundary") ?? OperatorProfileHandle.None;
                    long __op19OutputRows = 0L;
                    try
                    {
                        var __op11Scope = profileRecorder?.BeginOperatorValue(__op11Handle) ?? OperatorProfileValueScope.None;
                        OnPhaseChanged("compiled", QueryPhase.Begin);
                        __op11Scope.Dispose();
                        var __op12Scope = profileRecorder?.BeginOperatorValue(__op12Handle) ?? OperatorProfileValueScope.None;
                        OnPhaseChanged("compiled", QueryPhase.From);
                        __op12Scope.Dispose();
                        var __op13Scope = profileRecorder?.BeginOperatorValue(__op13Handle) ?? OperatorProfileValueScope.None;
                        var __ko3ikoSchema = provider.GetSchema("#schema");
                        var ko3ikoRowsProfile = profileRecorder?.CreateSourceRecorder("ko3iko");
                        var ko3ikoRowsSource = SourceInvocation<Musoq.Evaluator.Tests.LibraryExecutionCoverageQueryTestsFixtures.CoverageRow>.Open(__ko3ikoSchema, "first", new SourceExecutionContext("ko3iko:1", sourceExecutionPlans["ko3iko:1"], token, __schemaColumns_compiled_ko3iko_0, sourceRuntimeSettingsBySourceContextId["ko3iko:1"], logger, OnDataSourceProgress, ko3ikoRowsProfile == null ? SourceDiagnostics.None : ko3ikoRowsProfile.CreateDiagnostics()) { WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["ko3iko:1"].Identity) }, global::Musoq.Schema.SourceArguments.Empty);
                        var ko3ikoRows = ko3ikoRowsProfile == null ? __musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Evaluator.Tests.LibraryExecutionCoverageQueryTestsFixtures.CoverageRow>(ko3ikoRowsSource.Chunks, __musoqProgressContext, "ko3iko:1") : ko3ikoRowsSource.Chunks : ProfiledChunkedEnumerable<Musoq.Evaluator.Tests.LibraryExecutionCoverageQueryTestsFixtures.CoverageRow>.Create(__musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Evaluator.Tests.LibraryExecutionCoverageQueryTestsFixtures.CoverageRow>(ko3ikoRowsSource.Chunks, __musoqProgressContext, "ko3iko:1") : ko3ikoRowsSource.Chunks, ko3ikoRowsProfile);
                        __op13Scope.Dispose();
                        var __op14Scope = profileRecorder?.BeginOperatorValue(__op14Handle) ?? OperatorProfileValueScope.None;
                        var resultWindowRows = EvaluationHelper.MaterializeChunkedRowsList(ko3ikoRows);
                        __op14Scope.AddOutputRows(resultWindowRows.Count);
                        __op14Scope.Dispose();
                        var __op15Scope = profileRecorder?.BeginOperatorValue(__op15Handle) ?? OperatorProfileValueScope.None;
                        var resultSums0FrameStarts = new int[resultWindowRows.Count];
                        var resultSums0FrameEnds = new int[resultWindowRows.Count];
                        var resultSums0OrderKeys = new WindowResultSums0OrderKeysKey[resultWindowRows.Count];
                        var resultSums0RangeKeys = new int? [resultWindowRows.Count];
                        for (int windowIndex = 0; windowIndex < resultWindowRows.Count; ++windowIndex)
                        {
                            Musoq.Evaluator.Tests.LibraryExecutionCoverageQueryTestsFixtures.CoverageRow ko3iko = resultWindowRows[windowIndex];
                            resultSums0OrderKeys[windowIndex] = new WindowResultSums0OrderKeysKey(ko3iko.Value);
                            resultSums0RangeKeys[windowIndex] = (int?)resultSums0OrderKeys[windowIndex].RawValues;
                        }

                        var resultSums0Partitions = WindowFunctionHelpers.ResolvePartitionSet(resultWindowRows.Count);
                        WindowFunctionHelpers.SortStructPartitionSetInPlace(resultSums0Partitions, resultSums0OrderKeys, false);
                        var resultSums0 = new int? [resultWindowRows.Count];
                        var resultSums0BatchValues = new int? [resultWindowRows.Count];
                        for (int resultSums0CaptureIndex = 0; resultSums0CaptureIndex < resultWindowRows.Count; ++resultSums0CaptureIndex)
                        {
                            Musoq.Evaluator.Tests.LibraryExecutionCoverageQueryTestsFixtures.CoverageRow ko3iko = resultWindowRows[resultSums0CaptureIndex];
                            resultSums0BatchValues[resultSums0CaptureIndex] = (int?)ko3iko.Value;
                        }

                        for (int resultSums0PartitionSetIndex = 0; resultSums0PartitionSetIndex < resultSums0Partitions.PartitionCount; ++resultSums0PartitionSetIndex)
                        {
                            var resultSums0PartitionStart = resultSums0Partitions.GetStart(resultSums0PartitionSetIndex);
                            var resultSums0PartitionCount = resultSums0Partitions.GetLength(resultSums0PartitionSetIndex);
                            var resultSums0PartitionIndices = resultSums0Partitions.Indices;
                            Musoq.Plugins.SumAggregateKernel<int>.State resultSums0State = default(Musoq.Plugins.SumAggregateKernel<int>.State)!;
                            Musoq.Plugins.SumAggregateKernel<int>.Reset(ref resultSums0State);
                            for (int resultSums0PartitionIndex = 0; resultSums0PartitionIndex < resultSums0PartitionCount; ++resultSums0PartitionIndex)
                            {
                                var resultSums0OutputIndex = resultSums0PartitionIndices[resultSums0PartitionStart + resultSums0PartitionIndex];
                                if (resultSums0PartitionIndex > 0)
                                {
                                    var resultSums0PreviousPeer = resultSums0PartitionIndices[resultSums0PartitionStart + resultSums0PartitionIndex - 1];
                                    if (resultSums0RangeKeys[resultSums0PreviousPeer] == resultSums0RangeKeys[resultSums0OutputIndex])
                                    {
                                        resultSums0[resultSums0OutputIndex] = resultSums0[resultSums0PreviousPeer];
                                        continue;
                                    }
                                }

                                var resultSums0FrameStart = resultSums0FrameStarts[resultSums0OutputIndex] = WindowFunctionHelpers.ResolveRangeFrameStart(resultSums0RangeKeys, resultSums0OrderKeys, resultSums0PartitionIndices, resultSums0PartitionStart, resultSums0PartitionCount, resultSums0PartitionIndex, -2, false, true);
                                var resultSums0FrameEnd = resultSums0FrameEnds[resultSums0OutputIndex] = WindowFunctionHelpers.ResolveRangeFrameEnd(resultSums0RangeKeys, resultSums0OrderKeys, resultSums0PartitionIndices, resultSums0PartitionStart, resultSums0PartitionCount, resultSums0PartitionIndex, 1, false, true);
                                Musoq.Plugins.SumAggregateKernel<int>.Reset(ref resultSums0State);
                                for (var resultSums0FrameIndex = Math.Max(0, resultSums0FrameStart); resultSums0FrameIndex <= resultSums0FrameEnd && resultSums0FrameIndex < resultSums0PartitionCount; resultSums0FrameIndex++)
                                {
                                    var resultSums0CurrentIndex = resultSums0PartitionIndices[resultSums0PartitionStart + resultSums0FrameIndex];
                                    Musoq.Plugins.SumAggregateKernel<int>.Set(ref resultSums0State, (int?)resultSums0BatchValues[resultSums0CurrentIndex]);
                                }

                                resultSums0[resultSums0OutputIndex] = Musoq.Plugins.SumAggregateKernel<int>.Get(in resultSums0State);
                            }
                        }

                        __op15Scope.Dispose();
                        var __op16Scope = profileRecorder?.BeginOperatorValue(__op16Handle) ?? OperatorProfileValueScope.None;
                        var resultCounts1 = new long[resultWindowRows.Count];
                        for (int resultCounts1PartitionSetIndex = 0; resultCounts1PartitionSetIndex < resultSums0Partitions.PartitionCount; ++resultCounts1PartitionSetIndex)
                        {
                            var resultCounts1PartitionStart = resultSums0Partitions.GetStart(resultCounts1PartitionSetIndex);
                            var resultCounts1PartitionCount = resultSums0Partitions.GetLength(resultCounts1PartitionSetIndex);
                            var resultCounts1PartitionIndices = resultSums0Partitions.Indices;
                            Musoq.Plugins.CountNullableAggregateKernel<int>.State resultCounts1State = default(Musoq.Plugins.CountNullableAggregateKernel<int>.State)!;
                            Musoq.Plugins.CountNullableAggregateKernel<int>.Reset(ref resultCounts1State);
                            for (int resultCounts1PartitionIndex = 0; resultCounts1PartitionIndex < resultCounts1PartitionCount; ++resultCounts1PartitionIndex)
                            {
                                var resultCounts1OutputIndex = resultCounts1PartitionIndices[resultCounts1PartitionStart + resultCounts1PartitionIndex];
                                if (resultCounts1PartitionIndex > 0)
                                {
                                    var resultCounts1PreviousPeer = resultCounts1PartitionIndices[resultCounts1PartitionStart + resultCounts1PartitionIndex - 1];
                                    if (resultSums0RangeKeys[resultCounts1PreviousPeer] == resultSums0RangeKeys[resultCounts1OutputIndex])
                                    {
                                        resultCounts1[resultCounts1OutputIndex] = resultCounts1[resultCounts1PreviousPeer];
                                        continue;
                                    }
                                }

                                var resultCounts1FrameStart = resultSums0FrameStarts[resultCounts1OutputIndex];
                                var resultCounts1FrameEnd = resultSums0FrameEnds[resultCounts1OutputIndex];
                                Musoq.Plugins.CountNullableAggregateKernel<int>.Reset(ref resultCounts1State);
                                for (var resultCounts1FrameIndex = Math.Max(0, resultCounts1FrameStart); resultCounts1FrameIndex <= resultCounts1FrameEnd && resultCounts1FrameIndex < resultCounts1PartitionCount; resultCounts1FrameIndex++)
                                {
                                    var resultCounts1CurrentIndex = resultCounts1PartitionIndices[resultCounts1PartitionStart + resultCounts1FrameIndex];
                                    Musoq.Plugins.CountNullableAggregateKernel<int>.Set(ref resultCounts1State, (int?)resultSums0BatchValues[resultCounts1CurrentIndex]);
                                }

                                resultCounts1[resultCounts1OutputIndex] = Musoq.Plugins.CountNullableAggregateKernel<int>.Get(in resultCounts1State);
                            }
                        }

                        __op16Scope.Dispose();
                        var __op17Scope = profileRecorder?.BeginOperatorValue(__op17Handle) ?? OperatorProfileValueScope.None;
                        var result = new List<ResultShape0>(resultWindowRows.Count);
                        __op17Scope.Dispose();
                        long __op18InputRows = 0L;
                        long __op18OutputRows = 0L;
                        var __op18Scope = profileRecorder?.BeginOperatorValue(__op18Handle) ?? OperatorProfileValueScope.None;
                        try
                        {
                            for (int windowIndex = 0; windowIndex < resultWindowRows.Count; ++windowIndex)
                            {
                                if ((windowIndex & 1023) == 0)
                                {
                                    token.ThrowIfCancellationRequested();
                                }

                                Musoq.Evaluator.Tests.LibraryExecutionCoverageQueryTestsFixtures.CoverageRow ko3iko = resultWindowRows[windowIndex];
                                __op18InputRows++;
                                __op18OutputRows++;
                                result.Add(new ResultShape0(ko3iko.Position, (int?)resultSums0[windowIndex], (long)resultCounts1[windowIndex]) { __musoqSequence = result.Count });
                                __op19OutputRows += 1;
                            }
                        }
                        finally
                        {
                            __op18Scope.AddInputRows(__op18InputRows);
                            __op18Scope.AddOutputRows(__op18OutputRows);
                            __op18Scope.Dispose();
                        }

                        var __op20Scope = profileRecorder?.BeginOperatorValue(__op20Handle) ?? OperatorProfileValueScope.None;
                        __op20Scope.AddInputRows(result.Count);
                        result.Sort(Comparer<ResultShape0>.Create((left, right) =>
                        {
                            var comparison = left.Position.CompareTo(right.Position);
                            if (comparison != 0)
                                return comparison;
                            return left.__musoqSequence.CompareTo(right.__musoqSequence);
                        }));
                        __op20Scope.AddOutputRows(result.Count);
                        __op20Scope.Dispose();
                        var __op22Scope = profileRecorder?.BeginOperatorValue(__op22Handle) ?? OperatorProfileValueScope.None;
                        OnPhaseChanged("compiled", QueryPhase.Select);
                        __op22Scope.Dispose();
                        return result;
                    }
                    finally
                    {
                        if (__op19OutputRows > 0L)
                            profileRecorder?.AddOperatorOutputRows(__op19Handle, __op19OutputRows);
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
            public ResultRow0(int __value0, int? __value1, long __value2)
            {
                Position = __value0;
                Total = __value1;
                Present = __value2;
            }

            public override int Count => 3;
            public int Position { get; private set; }
            public long Present { get; private set; }
            public int? Total { get; private set; }

            public override void AssignValue<T>(int columnNumber, T value)
            {
                global::Musoq.Runtime.Tables.TypedColumnRead.Discard<T>(columnNumber switch
                {
                    0 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.Position = global::Musoq.Runtime.Tables.TypedColumnRead.Read<int, T>(value)),
                    1 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int?>(this.Total = global::Musoq.Runtime.Tables.TypedColumnRead.Read<int?, T>(value)),
                    2 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, long>(this.Present = global::Musoq.Runtime.Tables.TypedColumnRead.Read<long, T>(value)),
                    _ => throw new ArgumentOutOfRangeException(nameof(columnNumber))
                });
            }

            public override T GetValue<T>(int columnIndex) => columnIndex switch
            {
                0 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.Position),
                1 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int?>(this.Total),
                2 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, long>(this.Present),
                _ => throw new ArgumentOutOfRangeException(nameof(columnIndex))
            };
            public override bool HasColumn(string name) => name switch
            {
                "Position" => true,
                "Total" => true,
                "Present" => true,
                _ => false

            };
            public override void VisitColumns<TVisitor>(ref TVisitor visitor)
            {
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(0, this.Position, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(1, this.Total, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(2, this.Present, ref visitor);
            }
        }

        private sealed class ResultShape0 : Row
        {
            public ResultShape0(int Position, int? Total, long Present)
            {
                this.Position = Position;
                this.Total = Total;
                this.Present = Present;
            }

            public override int Count => 3;
            public int Position { get; private set; }
            public long Present { get; private set; }
            public int? Total { get; private set; }
            public int __musoqSequence { get; init; }

            public override void AssignValue<T>(int columnNumber, T value)
            {
                global::Musoq.Runtime.Tables.TypedColumnRead.Discard<T>(columnNumber switch
                {
                    0 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.Position = global::Musoq.Runtime.Tables.TypedColumnRead.Read<int, T>(value)),
                    1 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int?>(this.Total = global::Musoq.Runtime.Tables.TypedColumnRead.Read<int?, T>(value)),
                    2 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, long>(this.Present = global::Musoq.Runtime.Tables.TypedColumnRead.Read<long, T>(value)),
                    _ => throw new ArgumentOutOfRangeException(nameof(columnNumber))
                });
            }

            public override T GetValue<T>(int columnIndex) => columnIndex switch
            {
                0 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.Position),
                1 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int?>(this.Total),
                2 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, long>(this.Present),
                _ => throw new ArgumentOutOfRangeException(nameof(columnIndex))
            };
            public override bool HasColumn(string name) => name switch
            {
                "Position" => true,
                "Total" => true,
                "Present" => true,
                _ => false

            };
            public override void VisitColumns<TVisitor>(ref TVisitor visitor)
            {
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(0, this.Position, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(1, this.Total, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(2, this.Present, ref visitor);
            }
        }

        private readonly struct WindowResultSums0OrderKeysKey : System.IEquatable<WindowResultSums0OrderKeysKey>, System.IComparable<WindowResultSums0OrderKeysKey>
        {
            private readonly int? _value0;
            public WindowResultSums0OrderKeysKey(int? value0)
            {
                _value0 = value0;
            }

            public int? RawValues => _value0;

            public int CompareTo(WindowResultSums0OrderKeysKey other)
            {
                var comparison0 = CompareValue0(_value0, other._value0);
                if (comparison0 != 0)
                    return comparison0;
                return 0;
            }

            public bool Equals(WindowResultSums0OrderKeysKey other)
            {
                return System.Collections.Generic.EqualityComparer<int?>.Default.Equals(_value0, other._value0);
            }

            public override bool Equals(object obj)
            {
                return obj is WindowResultSums0OrderKeysKey other && Equals(other);
            }

            public override int GetHashCode()
            {
                var hash = new System.HashCode();
                hash.Add(_value0);
                return hash.ToHashCode();
            }

            private static int CompareValue0(int? left, int? right)
            {
                if (!left.HasValue)
                    return !right.HasValue ? 0 : -1;
                if (!right.HasValue)
                    return 1;
                var comparison = left.Value.CompareTo(right.Value);
                return comparison;
            }
        }
    }
}
