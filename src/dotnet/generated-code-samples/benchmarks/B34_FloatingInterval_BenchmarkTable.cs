// === Parsed Query ===
/*
select q.Id as QueryId
from bench.executions() q
where (q.StartTime::double, q.EndTime::double) overlaps (5::double, 10::double)
order by q.Id
*/

// === Logical Plan ===
/*
MultiStatement
  Sort [q.Id]
    Project [q.Id as QueryId]
      Filter [(FloatingOverlaps(q.StartTime::Double, q.EndTime::Double, 5::Double, 10::Double) = TRUE)]
        SchemaScan [#bench.executions() as q]
*/

// === Physical Plan ===
/*
PhysicalMultiStatement
  PhysicalSort [q.Id]
    PhysicalProject [q.Id as QueryId]
      PhysicalFilter [(FloatingOverlaps(q.StartTime::Double, q.EndTime::Double, 5::Double, 10::Double) = TRUE)]
        PhysicalSchemaScan [#bench.executions() as q]
*/

// === Execution Plan ===
/*
ExecutionPlan [compiled]
  Shapes
    SourceEntity [q: IntervalObservation]
      Id: int <- property Id
      StartTime: int <- property StartTime
      EndTime: int <- property EndTime
    GeneratedRecord [ResultRow0WithSortKeys]
      QueryId: int <- field QueryId
      __ordinal: int <- field __ordinal
    Generated [ResultRow0]
      QueryId: int <- field QueryId

  Body
    PhaseBoundary [Begin]
    PhaseBoundary [From]
    SourceScan [q: IntervalObservation] -> qRows
    CreateRecordList [resultOrderRecords: ResultRow0WithSortKeys]
    PhaseBoundary [Where]
    PhaseBoundary [Select]
    ChunkedForEach [q in qRows]
      If [(FloatingOverlaps(q.StartTime::Double, q.EndTime::Double, 5::Double, 10::Double, 244813135945) = TRUE)]
        AppendRecord [resultOrderRecords <- ResultRow0WithSortKeys(QueryId: q.Id)]
    OrderRecordList [resultOrderRecords: ResultRow0WithSortKeys by QueryId ASC]
    TransferOwnedRows [resultOrderRecords -> result: ResultRow0WithSortKeys]
    ReturnDeferredTable [result: ResultRow0WithSortKeys from owned buffer resultOrderRecords]
*/

// === Generated C# ===

// === SyntaxTree:  ===
namespace GeneratedSample_B34_FloatingInterval_BenchmarkTable
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Microsoft.Extensions.Logging;
    using Musoq.Schema;
    using Musoq.Schema.Optimization;
    using Musoq.Evaluator;
    using Musoq.Evaluator.Tables;
    using Musoq.Evaluator.Helpers;
    using Musoq.Evaluator.Runtime;
    using Musoq.Schema.DataSources;
    using System.Linq;

    public sealed class CompiledQuery : BaseOperations, ITableRunnable, IContextTableRunnable, IQueryProgressSource, IParameterizedRunnable, ITypedParameterizedRunnable
    {
        private static readonly IReadOnlyCollection<ISchemaColumn> __schemaColumns_compiled_q_0 = Array.AsReadOnly(new ISchemaColumn[] { new Column("Id", typeof(int), 0), new Column("StartTime", typeof(int), 1), new Column("EndTime", typeof(int), 2) });
        private static readonly Column[] __columns_compiled_result_1 = new Column[]
        {
            new Column("QueryId", typeof(int), 0)
        };
        public ISchemaProvider Provider { get; set; }
        public IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> SourceRuntimeSettingsBySourceContextId { get; set; }
        public IReadOnlyDictionary<string, IReadOnlyList<SourceRuntimeSettingDescription>> SourceRuntimeSettingDescriptionsBySourceContextId { get; set; }
        public IReadOnlyDictionary<string, SourceExecutionPlan> SourceExecutionPlans { get; set; }
        public ILogger Logger { get; set; }
        public TypedParameterSnapshot TypedParameters { get; set; } = TypedParameterSnapshot.Empty;
        public IReadOnlyList<ScriptParameterDefinition> ParameterDefinitions { get; } = Array.Empty<ScriptParameterDefinition>();
        public IReadOnlyList<ScriptParameterContract> ParameterContracts { get; } = Array.Empty<ScriptParameterContract>();

        public event QueryPhaseEventHandler PhaseChanged;
        public event DataSourceEventHandler DataSourceProgress;
        public event QueryProgressEventHandler QueryProgress;
        public Table Run(CancellationToken token)
        {
            var queryContext = new QueryRunContext(token, TypedParameters, PhaseChanged, DataSourceProgress, this, queryId: "compiled", provider: Provider, sourceRuntimeSettingsBySourceContextId: SourceRuntimeSettingsBySourceContextId, sourceRuntimeSettingDescriptionsBySourceContextId: SourceRuntimeSettingDescriptionsBySourceContextId, sourceExecutionPlans: SourceExecutionPlans, logger: Logger, queryProgress: QueryProgress);
            return QueryRows.DeferredTable<ResultRow0WithSortKeys>("result", __columns_compiled_result_1, (queryToken) => ComputeRows_compiled_0(queryContext.Provider!, queryContext.SourceRuntimeSettingsBySourceContextId, queryContext.SourceExecutionPlans, queryContext.Logger!, queryContext), queryContext.CancellationToken);
        }

        public Table Run(QueryRunContext queryContext)
        {
            return QueryRows.DeferredTable<ResultRow0WithSortKeys>("result", __columns_compiled_result_1, (queryToken) => ComputeRows_compiled_0(queryContext.Provider!, queryContext.SourceRuntimeSettingsBySourceContextId, queryContext.SourceExecutionPlans, queryContext.Logger!, queryContext), queryContext.CancellationToken);
        }

        private IEnumerable<ResultRow0WithSortKeys> ComputeShapeRows_compiled_0(ISchemaProvider provider, IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> sourceRuntimeSettingsBySourceContextId, IReadOnlyDictionary<string, SourceExecutionPlan> sourceExecutionPlans, ILogger logger, QueryRunContext queryContext)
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
                var __qSchema = provider.GetSchema("#bench");
                var qRowsSource = SourceInvocation<Musoq.Benchmarks.Scenarios.IntervalObservation>.Open(__qSchema, "executions", new SourceExecutionContext("q:1", sourceExecutionPlans["q:1"], token, __schemaColumns_compiled_q_0, sourceRuntimeSettingsBySourceContextId["q:1"], logger, OnDataSourceProgress) { WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["q:1"].Identity) }, global::Musoq.Schema.SourceArguments.Empty);
                var qRows = __musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Benchmarks.Scenarios.IntervalObservation>(qRowsSource.Chunks, __musoqProgressContext, "q:1") : qRowsSource.Chunks;
                var resultOrderRecords = new List<ResultRow0WithSortKeys>();
                OnPhaseChanged("compiled", QueryPhase.Where);
                OnPhaseChanged("compiled", QueryPhase.Select);
                foreach (var qChunk in qRows)
                {
                    if (qChunk is global::Musoq.Schema.DataSources.RowChunk<Musoq.Benchmarks.Scenarios.IntervalObservation> qChunkView)
                    {
                        if (qChunkView.Source is Musoq.Benchmarks.Scenarios.IntervalObservation[] qChunkViewArray)
                        {
                            int qChunkViewOffset = qChunkView.Offset;
                            for (int qIndex = 0, qIndexCount = qChunkView.Count; qIndex < qIndexCount; ++qIndex)
                            {
                                if ((qIndex & 1023) == 0)
                                {
                                    token.ThrowIfCancellationRequested();
                                }

                                var q = qChunkViewArray[qChunkViewOffset + qIndex];
                                if (((Operators.SqlCompare<bool?, bool>((bool?)Musoq.Evaluator.Helpers.IntervalOperations.FloatingOverlaps(global::Musoq.Evaluator.Helpers.StrictCastRuntime.ToDouble(q.StartTime), global::Musoq.Evaluator.Helpers.StrictCastRuntime.ToDouble(q.EndTime), global::Musoq.Evaluator.Helpers.StrictCastRuntime.ToDouble(5), global::Musoq.Evaluator.Helpers.StrictCastRuntime.ToDouble(10), 244813135945L), true, (bool? __sqlLeft, bool __sqlRight) => (__sqlLeft == __sqlRight)))) == true)
                                {
                                    resultOrderRecords.Add(new ResultRow0WithSortKeys(q.Id, resultOrderRecords.Count));
                                }
                            }

                            continue;
                        }

                        if (qChunkView.Source is List<Musoq.Benchmarks.Scenarios.IntervalObservation> qChunkViewList)
                        {
                            int qChunkViewOffset = qChunkView.Offset;
                            for (int qIndex = 0, qIndexCount = qChunkView.Count; qIndex < qIndexCount; ++qIndex)
                            {
                                if ((qIndex & 1023) == 0)
                                {
                                    token.ThrowIfCancellationRequested();
                                }

                                var q = qChunkViewList[qChunkViewOffset + qIndex];
                                if (((Operators.SqlCompare<bool?, bool>((bool?)Musoq.Evaluator.Helpers.IntervalOperations.FloatingOverlaps(global::Musoq.Evaluator.Helpers.StrictCastRuntime.ToDouble(q.StartTime), global::Musoq.Evaluator.Helpers.StrictCastRuntime.ToDouble(q.EndTime), global::Musoq.Evaluator.Helpers.StrictCastRuntime.ToDouble(5), global::Musoq.Evaluator.Helpers.StrictCastRuntime.ToDouble(10), 244813135945L), true, (bool? __sqlLeft, bool __sqlRight) => (__sqlLeft == __sqlRight)))) == true)
                                {
                                    resultOrderRecords.Add(new ResultRow0WithSortKeys(q.Id, resultOrderRecords.Count));
                                }
                            }

                            continue;
                        }
                    }

                    for (int qIndex = 0, qIndexCount = qChunk.Count; qIndex < qIndexCount; ++qIndex)
                    {
                        if ((qIndex & 1023) == 0)
                        {
                            token.ThrowIfCancellationRequested();
                        }

                        var q = qChunk[qIndex];
                        if (((Operators.SqlCompare<bool?, bool>((bool?)Musoq.Evaluator.Helpers.IntervalOperations.FloatingOverlaps(global::Musoq.Evaluator.Helpers.StrictCastRuntime.ToDouble(q.StartTime), global::Musoq.Evaluator.Helpers.StrictCastRuntime.ToDouble(q.EndTime), global::Musoq.Evaluator.Helpers.StrictCastRuntime.ToDouble(5), global::Musoq.Evaluator.Helpers.StrictCastRuntime.ToDouble(10), 244813135945L), true, (bool? __sqlLeft, bool __sqlRight) => (__sqlLeft == __sqlRight)))) == true)
                        {
                            resultOrderRecords.Add(new ResultRow0WithSortKeys(q.Id, resultOrderRecords.Count));
                        }
                    }
                }

                EvaluationHelper.SortRecordsIfUnordered(resultOrderRecords, ResultRow0WithSortKeysComparer.Instance);
                return resultOrderRecords;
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

        private IEnumerable<ResultRow0WithSortKeys> ComputeRows_compiled_0(ISchemaProvider provider, IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> sourceRuntimeSettingsBySourceContextId, IReadOnlyDictionary<string, SourceExecutionPlan> sourceExecutionPlans, ILogger logger, QueryRunContext queryContext)
        {
            foreach (var __musoqShapeRow in ComputeShapeRows_compiled_0(provider, sourceRuntimeSettingsBySourceContextId, sourceExecutionPlans, logger, queryContext))
            {
                yield return __musoqShapeRow;
            }
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        private void OnPhaseChanged(string queryId, QueryPhase phase)
        {
            PhaseChanged?.Invoke(this, new QueryPhaseEventArgs(queryId, phase));
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        private void OnDataSourceProgress(object sender, DataSourceEventArgs e)
        {
            DataSourceProgress?.Invoke(this, e);
        }

        private sealed class ResultRow0WithSortKeys : Row
        {
            public ResultRow0WithSortKeys(int QueryId, int __ordinal)
            {
                this.QueryId = QueryId;
                this.__ordinal = __ordinal;
            }

            public int QueryId { get; private set; }
            public int __ordinal { get; private set; }
            public override int Count => 1;

            public override void VisitColumns<TVisitor>(ref TVisitor visitor)
            {
                global::Musoq.Evaluator.Tables.TypedColumnVisit.Apply(0, this.QueryId, ref visitor);
            }

            public override T GetValue<T>(int columnIndex) => columnIndex switch
            {
                0 => global::Musoq.Evaluator.Tables.TypedColumnRead.Read<T, int>(this.QueryId),
                _ => throw new ArgumentOutOfRangeException(nameof(columnIndex))};
            public override bool HasColumn(string name) => name switch
            {
                "QueryId" => true,
                _ => false
            };
            public override void AssignValue<T>(int columnNumber, T value)
            {
                global::Musoq.Evaluator.Tables.TypedColumnRead.Discard<T>(columnNumber switch
                {
                    0 => global::Musoq.Evaluator.Tables.TypedColumnRead.Read<T, int>(this.QueryId = global::Musoq.Evaluator.Tables.TypedColumnRead.Read<int, T>(value)),
                    _ => throw new ArgumentOutOfRangeException(nameof(columnNumber))});
            }
        }

        private sealed class ResultRow0 : Row
        {
            public int QueryId { get; private set; }

            public ResultRow0(int __value0)
            {
                QueryId = __value0;
            }

            public override int Count => 1;

            public override void VisitColumns<TVisitor>(ref TVisitor visitor)
            {
                global::Musoq.Evaluator.Tables.TypedColumnVisit.Apply(0, this.QueryId, ref visitor);
            }

            public override T GetValue<T>(int columnIndex) => columnIndex switch
            {
                0 => global::Musoq.Evaluator.Tables.TypedColumnRead.Read<T, int>(this.QueryId),
                _ => throw new ArgumentOutOfRangeException(nameof(columnIndex))};
            public override bool HasColumn(string name) => name switch
            {
                "QueryId" => true,
                _ => false
            };
            public override void AssignValue<T>(int columnNumber, T value)
            {
                global::Musoq.Evaluator.Tables.TypedColumnRead.Discard<T>(columnNumber switch
                {
                    0 => global::Musoq.Evaluator.Tables.TypedColumnRead.Read<T, int>(this.QueryId = global::Musoq.Evaluator.Tables.TypedColumnRead.Read<int, T>(value)),
                    _ => throw new ArgumentOutOfRangeException(nameof(columnNumber))});
            }
        }

        private sealed class ResultRow0WithSortKeysComparer : IComparer<ResultRow0WithSortKeys>
        {
            public static readonly ResultRow0WithSortKeysComparer Instance = new ResultRow0WithSortKeysComparer();
            public int Compare(ResultRow0WithSortKeys left, ResultRow0WithSortKeys right)
            {
                var comparison = left.QueryId.CompareTo(right.QueryId);
                if (comparison != 0)
                    return comparison;
                return left.__ordinal.CompareTo(right.__ordinal);
            }
        }
    }
}
