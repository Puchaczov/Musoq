// === Parsed Query ===
/*
select r.Id as Id, i.Value as Value, i.Ordinal as Position
from bench.rows() r
cross apply r.Items i with ordinality
order by r.Id, Position
*/

// === Logical Plan ===
/*
MultiStatement
  Project [r.Id as r.Id, r.Items as r.Items, i.Value as i.Value, i.Ordinal as i.Ordinal]
    Apply [Cross, with ordinality]
      SchemaScan [#bench.rows() as r]
      PropertySource [r.Items as i] [apply: Cross] [type: Int32[]]
  Sort [r.Id, i.Ordinal]
    Project [r.Id as Id, i.Value as Value, i.Ordinal as Position]
      CteRef [ri as ri]
*/

// === Physical Plan ===
/*
PhysicalSort [r.Id, i.Ordinal]
  PhysicalProject [r.Id as Id, i.Value as Value, i.Ordinal as Position]
    PhysicalNestedLoopApply [Cross, with ordinality]
      PhysicalSchemaScan [#bench.rows() as r]
      PhysicalPropertySource [r.Items as i] [apply: Cross] [type: Int32[]]
*/

// === Execution Plan ===
/*
ExecutionPlan [compiled]
  Shapes
    SourceEntity [r: FixtureRow]
      Id: int <- property Id
      Items: int[] <- property Items
    SourceEntity [i: int]
      Value: int <- direct scalar value
      Ordinal: int <- apply ordinality iOrdinal
    Generated [ResultRow0]
      Id: int <- field Id
      Value: int <- field Value
      Position: int <- field Position

  Body
    PhaseBoundary [Begin]
    PhaseBoundary [From]
    SourceScan [r: FixtureRow] -> rRows
    CreateShapeRows [result: ResultShape0 from ResultRow0]
    PhaseBoundary [Select]
    ChunkedForEach [r in rRows]
      Let [rId: int = r.Id]
      EnumerableSource [r.Items -> iRows]
      ForEachWithOrdinality [iOrdinal, i in iRows]
        AppendShape [result <- ResultShape0(Id: rId, Value: i.Value, Position: i.Ordinal)]
    SortOwnedBuffer [result by Id ASC, Position ASC, stable sequence __musoqSequence] (adaptive)
    CompleteResult [resultSorted: ResultShape0 from owned buffer result]
*/

// === Generated C# ===

// === SyntaxTree:  ===
namespace GeneratedSample_B13_Apply_BenchmarkStream
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Microsoft.Extensions.Logging;
    using Musoq.Schema;
    using Musoq.Schema.Optimization;
    using Musoq.Runtime;
    using Musoq.Runtime.Tables;
    using Musoq.Runtime.Helpers;
    using Musoq.Schema.DataSources;
    using System.Linq;

    public sealed class CompiledQuery : BaseOperations, IRowRunnable, IQueryProgressSource, IParameterizedRunnable, ITypedParameterizedRunnable
    {
        private static readonly IReadOnlyCollection<ISchemaColumn> __schemaColumns_compiled_r_0 = Array.AsReadOnly(new ISchemaColumn[] { new Column("Id", typeof(int), 0), new Column("Items", typeof(int[]), 1) });
        private static readonly Column[] __columns_compiled_result_1 = new Column[]
        {
            new Column("Id", typeof(int), 0),
            new Column("Value", typeof(int), 1),
            new Column("Position", typeof(int), 2)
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

        public event QueryPhaseEventHandler PhaseChanged;
        public event DataSourceEventHandler DataSourceProgress;
        public event QueryProgressEventHandler QueryProgress;
        public IEnumerable<IReadOnlyRow> Stream(QueryRunContext queryContext)
        {
            return ComputeRows_compiled_0(queryContext);
        }

        private IEnumerable<ResultShape0> ComputeShapeRows_compiled_0(QueryRunContext queryContext)
        {
            var provider = queryContext.Provider!;
            var sourceRuntimeSettingsBySourceContextId = queryContext.SourceRuntimeSettingsBySourceContextId;
            var sourceExecutionPlans = queryContext.SourceExecutionPlans;
            var logger = queryContext.Logger!;
            var token = queryContext.CancellationToken;
            var __musoqProgressContext = queryContext.QueryProgress == null ? null : queryContext;
            Action<string, QueryPhase> OnPhaseChanged = queryContext.NotifyPhaseChanged;
            DataSourceEventHandler OnDataSourceProgress = queryContext.NotifyDataSourceProgress;
            QueryProgressEventHandler OnQueryProgress = queryContext.QueryProgress;
            try
            {
                ScriptParameterBinder.ValidateNoParameters(queryContext.TypedParameters);
                OnPhaseChanged("compiled", QueryPhase.Begin);
                OnPhaseChanged("compiled", QueryPhase.From);
                var __rSchema = provider.GetSchema("#bench");
                var rRowsSource = SourceInvocation<Musoq.Benchmarks.Scenarios.FixtureRow>.Open(__rSchema, "rows", new SourceExecutionContext("r:1", sourceExecutionPlans["r:1"], token, __schemaColumns_compiled_r_0, sourceRuntimeSettingsBySourceContextId["r:1"], logger, OnDataSourceProgress) { WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["r:1"].Identity) }, global::Musoq.Schema.SourceArguments.Empty);
                var rRows = __musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Benchmarks.Scenarios.FixtureRow>(rRowsSource.Chunks, __musoqProgressContext, "r:1") : rRowsSource.Chunks;
                var result = new List<ResultShape0>();
                OnPhaseChanged("compiled", QueryPhase.Select);
                foreach (var rChunk in rRows)
                {
                    if (rChunk is global::Musoq.Schema.DataSources.RowChunk<Musoq.Benchmarks.Scenarios.FixtureRow> rChunkView)
                    {
                        if (rChunkView.Source is Musoq.Benchmarks.Scenarios.FixtureRow[] rChunkViewArray)
                        {
                            int rChunkViewOffset = rChunkView.Offset;
                            for (int rIndex = 0, rIndexCount = rChunkView.Count; rIndex < rIndexCount; ++rIndex)
                            {
                                if ((rIndex & 1023) == 0)
                                {
                                    token.ThrowIfCancellationRequested();
                                }

                                var r = rChunkViewArray[rChunkViewOffset + rIndex];
                                int rId = r.Id;
                                var iRows = (IEnumerable<int>)(r.Items) ?? Array.Empty<int>();
                                var iOrdinalRows = iRows;
                                if (iOrdinalRows is int[] iOrdinalArray)
                                    for (int iOrdinal = 0, iOrdinalCount = iOrdinalArray.Length; iOrdinal < iOrdinalCount; ++iOrdinal)
                                    {
                                        if ((iOrdinal & 1023) == 0)
                                        {
                                            token.ThrowIfCancellationRequested();
                                        }

                                        int i = iOrdinalArray[iOrdinal];
                                        result.Add(new ResultShape0(rId, i, iOrdinal) { __musoqSequence = result.Count });
                                    }
                                else if (iOrdinalRows is List<int> iOrdinalConcreteList)
                                    for (int iOrdinal = 0, iOrdinalCount = iOrdinalConcreteList.Count; iOrdinal < iOrdinalCount; ++iOrdinal)
                                    {
                                        if ((iOrdinal & 1023) == 0)
                                        {
                                            token.ThrowIfCancellationRequested();
                                        }

                                        int i = iOrdinalConcreteList[iOrdinal];
                                        result.Add(new ResultShape0(rId, i, iOrdinal) { __musoqSequence = result.Count });
                                    }
                                else
                                {
                                    int iOrdinal = 0;
                                    foreach (var i in iOrdinalRows)
                                    {
                                        token.ThrowIfCancellationRequested();
                                        result.Add(new ResultShape0(rId, i, iOrdinal) { __musoqSequence = result.Count });
                                        ++iOrdinal;
                                    }
                                }
                            }

                            continue;
                        }

                        if (rChunkView.Source is List<Musoq.Benchmarks.Scenarios.FixtureRow> rChunkViewList)
                        {
                            int rChunkViewOffset = rChunkView.Offset;
                            for (int rIndex = 0, rIndexCount = rChunkView.Count; rIndex < rIndexCount; ++rIndex)
                            {
                                if ((rIndex & 1023) == 0)
                                {
                                    token.ThrowIfCancellationRequested();
                                }

                                var r = rChunkViewList[rChunkViewOffset + rIndex];
                                int rId = r.Id;
                                var iRows = (IEnumerable<int>)(r.Items) ?? Array.Empty<int>();
                                var iOrdinalRows = iRows;
                                if (iOrdinalRows is int[] iOrdinalArray)
                                    for (int iOrdinal = 0, iOrdinalCount = iOrdinalArray.Length; iOrdinal < iOrdinalCount; ++iOrdinal)
                                    {
                                        if ((iOrdinal & 1023) == 0)
                                        {
                                            token.ThrowIfCancellationRequested();
                                        }

                                        int i = iOrdinalArray[iOrdinal];
                                        result.Add(new ResultShape0(rId, i, iOrdinal) { __musoqSequence = result.Count });
                                    }
                                else if (iOrdinalRows is List<int> iOrdinalConcreteList)
                                    for (int iOrdinal = 0, iOrdinalCount = iOrdinalConcreteList.Count; iOrdinal < iOrdinalCount; ++iOrdinal)
                                    {
                                        if ((iOrdinal & 1023) == 0)
                                        {
                                            token.ThrowIfCancellationRequested();
                                        }

                                        int i = iOrdinalConcreteList[iOrdinal];
                                        result.Add(new ResultShape0(rId, i, iOrdinal) { __musoqSequence = result.Count });
                                    }
                                else
                                {
                                    int iOrdinal = 0;
                                    foreach (var i in iOrdinalRows)
                                    {
                                        token.ThrowIfCancellationRequested();
                                        result.Add(new ResultShape0(rId, i, iOrdinal) { __musoqSequence = result.Count });
                                        ++iOrdinal;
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
                        int rId = r.Id;
                        var iRows = (IEnumerable<int>)(r.Items) ?? Array.Empty<int>();
                        var iOrdinalRows = iRows;
                        if (iOrdinalRows is int[] iOrdinalArray)
                            for (int iOrdinal = 0, iOrdinalCount = iOrdinalArray.Length; iOrdinal < iOrdinalCount; ++iOrdinal)
                            {
                                if ((iOrdinal & 1023) == 0)
                                {
                                    token.ThrowIfCancellationRequested();
                                }

                                int i = iOrdinalArray[iOrdinal];
                                result.Add(new ResultShape0(rId, i, iOrdinal) { __musoqSequence = result.Count });
                            }
                        else if (iOrdinalRows is List<int> iOrdinalConcreteList)
                            for (int iOrdinal = 0, iOrdinalCount = iOrdinalConcreteList.Count; iOrdinal < iOrdinalCount; ++iOrdinal)
                            {
                                if ((iOrdinal & 1023) == 0)
                                {
                                    token.ThrowIfCancellationRequested();
                                }

                                int i = iOrdinalConcreteList[iOrdinal];
                                result.Add(new ResultShape0(rId, i, iOrdinal) { __musoqSequence = result.Count });
                            }
                        else
                        {
                            int iOrdinal = 0;
                            foreach (var i in iOrdinalRows)
                            {
                                token.ThrowIfCancellationRequested();
                                result.Add(new ResultShape0(rId, i, iOrdinal) { __musoqSequence = result.Count });
                                ++iOrdinal;
                            }
                        }
                    }
                }

                EvaluationHelper.SortRecordsIfUnordered(result, Comparer<ResultShape0>.Create((left, right) =>
                {
                    var comparison = left.Id.CompareTo(right.Id);
                    if (comparison != 0)
                        return comparison;
                    comparison = left.Position.CompareTo(right.Position);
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

        private IEnumerable<ResultShape0> ComputeRows_compiled_0(QueryRunContext queryContext)
        {
            return ComputeShapeRows_compiled_0(queryContext);
        }

        private sealed class ResultShape0 : Row
        {
            public ResultShape0(int Id, int Value, int Position)
            {
                this.Id = Id;
                this.Value = Value;
                this.Position = Position;
            }

            public int Id { get; }
            public int Value { get; }
            public int Position { get; }
            public override int Count => 3;

            public override void VisitColumns<TVisitor>(ref TVisitor visitor)
            {
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(0, this.Id, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(1, this.Value, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(2, this.Position, ref visitor);
            }

            public override T GetValue<T>(int columnIndex) => columnIndex switch
            {
                0 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.Id),
                1 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.Value),
                2 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.Position),
                _ => throw new ArgumentOutOfRangeException(nameof(columnIndex))};
            public int __musoqSequence { get; init; }
        }
    }
}
