// === Parsed Query ===
/*
select r.Id as Id, d.Id as Match
from bench.rows() r right join bench.reconcile() d on r.Key = d.Key
order by r.Id
*/

// === Logical Plan ===
/*
MultiStatement
  Project [r.Id as r.Id, r.Key as r.Key, d.Id as d.Id, d.Key as d.Key]
    Join [RightOuter] [(r.Key = d.Key)]
      SchemaScan [#bench.rows() as r]
      SchemaScan [#bench.reconcile() as d]
  Sort [r.Id]
    Project [r.Id as Id, d.Id as Match]
      CteRef [rd as rd]
*/

// === Physical Plan ===
/*
PhysicalSort [r.Id]
  PhysicalProject [r.Id as Id, d.Id as Match]
    PhysicalHashJoin [RightOuter] [build: r.Key] [probe: d.Key]
      PhysicalSchemaScan [#bench.rows() as r]
      PhysicalSchemaScan [#bench.reconcile() as d]
*/

// === Execution Plan ===
/*
ExecutionPlan [compiled]
  Shapes
    SourceEntity [r: FixtureRow]
      Id: int <- property Id
      Key: int <- property Key
    SourceEntity [d: FixtureRow]
      Id: int <- property Id
      Key: int <- property Key
    Generated [ResultRow0]
      Id: int? <- field Id
      Match: int <- field Match

  Body
    PhaseBoundary [Begin]
    PhaseBoundary [From]
    SourceScan [r: FixtureRow] -> rRows
    SourceScan [d: FixtureRow] -> dRows
    CreateShapeRows [result: ResultShape0 from ResultRow0]
    CreateHash [rHash: int? -> FixtureRow]
    PhaseBoundary [Select]
    ChunkedForEach [r in rRows] [reserve rHash after 64 new keys, minimum chunk 128, up to 8192 keys]
      HashAdd [rHash[r.Key] += r]
    ChunkedForEach [d in dRows]
      HashProbe [rHash[d.Key] -> rHashMatches] [match: rHashHasMatch]
        ForEach [r in rHashMatches]
          Assign [rHashHasMatch = TRUE]
          AppendShape [result <- ResultShape0(Id: r.Id, Match: d.Id)]
      HashProbeNoMatch
        AppendShape [result <- ResultShape0(Id: NULL, Match: d.Id)]
    SortOwnedBuffer [result by Id ASC, stable sequence __musoqSequence] (adaptive)
    CompleteResult [resultSorted: ResultShape0 from owned buffer result]
*/

// === Generated C# ===

// === SyntaxTree:  ===
namespace GeneratedSample_B08_RightJoin_BenchmarkStream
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
        private static readonly IReadOnlyCollection<ISchemaColumn> __schemaColumns_compiled_r_0 = Array.AsReadOnly(new ISchemaColumn[] { new Column("Id", typeof(int), 0), new Column("Key", typeof(int), 1) });
        private static readonly Column[] __columns_compiled_result_1 = new Column[]
        {
            new Column("Id", typeof(int?), 0),
            new Column("Match", typeof(int), 1)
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
                var __dSchema = provider.GetSchema("#bench");
                var dRowsSource = SourceInvocation<Musoq.Benchmarks.Scenarios.FixtureRow>.Open(__dSchema, "reconcile", new SourceExecutionContext("d:1", sourceExecutionPlans["d:1"], token, __schemaColumns_compiled_r_0, sourceRuntimeSettingsBySourceContextId["d:1"], logger, OnDataSourceProgress) { WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["d:1"].Identity) }, global::Musoq.Schema.SourceArguments.Empty);
                var dRows = __musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Benchmarks.Scenarios.FixtureRow>(dRowsSource.Chunks, __musoqProgressContext, "d:1") : dRowsSource.Chunks;
                var result = new List<ResultShape0>();
                var rHash = new Dictionary<int?, HashJoinBucket<Musoq.Benchmarks.Scenarios.FixtureRow>>();
                OnPhaseChanged("compiled", QueryPhase.Select);
                foreach (var rChunk in rRows)
                {
                    var rHashInitialKeys = rHash.Count;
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
                                if (rIndex == 64 && rIndexCount >= 128 && rHashInitialKeys <= rIndexCount && rHashInitialKeys < 8192 && rHash.Count - rHashInitialKeys == 64)
                                {
                                    rHash.EnsureCapacity((int)System.Math.Min(8192L, (long)rIndexCount + rHashInitialKeys));
                                }

                                int? key = r.Key;
                                if (key == null)
                                    continue;
                                {
                                    ref var matches = ref System.Runtime.InteropServices.CollectionsMarshal.GetValueRefOrAddDefault(rHash, key, out var matchesExists);
                                    if (!matchesExists)
                                    {
                                        matches = new HashJoinBucket<Musoq.Benchmarks.Scenarios.FixtureRow>(r);
                                    }
                                    else
                                    {
                                        matches.Add(r);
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
                                if (rIndex == 64 && rIndexCount >= 128 && rHashInitialKeys <= rIndexCount && rHashInitialKeys < 8192 && rHash.Count - rHashInitialKeys == 64)
                                {
                                    rHash.EnsureCapacity((int)System.Math.Min(8192L, (long)rIndexCount + rHashInitialKeys));
                                }

                                int? key = r.Key;
                                if (key == null)
                                    continue;
                                {
                                    ref var matches = ref System.Runtime.InteropServices.CollectionsMarshal.GetValueRefOrAddDefault(rHash, key, out var matchesExists);
                                    if (!matchesExists)
                                    {
                                        matches = new HashJoinBucket<Musoq.Benchmarks.Scenarios.FixtureRow>(r);
                                    }
                                    else
                                    {
                                        matches.Add(r);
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
                        if (rIndex == 64 && rIndexCount >= 128 && rHashInitialKeys <= rIndexCount && rHashInitialKeys < 8192 && rHash.Count - rHashInitialKeys == 64)
                        {
                            rHash.EnsureCapacity((int)System.Math.Min(8192L, (long)rIndexCount + rHashInitialKeys));
                        }

                        int? key = r.Key;
                        if (key == null)
                            continue;
                        {
                            ref var matches = ref System.Runtime.InteropServices.CollectionsMarshal.GetValueRefOrAddDefault(rHash, key, out var matchesExists);
                            if (!matchesExists)
                            {
                                matches = new HashJoinBucket<Musoq.Benchmarks.Scenarios.FixtureRow>(r);
                            }
                            else
                            {
                                matches.Add(r);
                            }
                        }
                    }
                }

                foreach (var dChunk in dRows)
                {
                    if (dChunk is global::Musoq.Schema.DataSources.RowChunk<Musoq.Benchmarks.Scenarios.FixtureRow> dChunkView)
                    {
                        if (dChunkView.Source is Musoq.Benchmarks.Scenarios.FixtureRow[] dChunkViewArray)
                        {
                            int dChunkViewOffset = dChunkView.Offset;
                            for (int dIndex = 0, dIndexCount = dChunkView.Count; dIndex < dIndexCount; ++dIndex)
                            {
                                if ((dIndex & 1023) == 0)
                                {
                                    token.ThrowIfCancellationRequested();
                                }

                                var d = dChunkViewArray[dChunkViewOffset + dIndex];
                                bool rHashHasMatch = false;
                                int? key = d.Key;
                                if (key != null && rHash.TryGetValue(key, out var rHashMatches))
                                {
                                    foreach (var r in rHashMatches)
                                    {
                                        token.ThrowIfCancellationRequested();
                                        rHashHasMatch = true;
                                        result.Add(new ResultShape0(r.Id, d.Id) { __musoqSequence = result.Count });
                                    }
                                }

                                if (!rHashHasMatch)
                                {
                                    result.Add(new ResultShape0(null, d.Id) { __musoqSequence = result.Count });
                                }
                            }

                            continue;
                        }

                        if (dChunkView.Source is List<Musoq.Benchmarks.Scenarios.FixtureRow> dChunkViewList)
                        {
                            int dChunkViewOffset = dChunkView.Offset;
                            for (int dIndex = 0, dIndexCount = dChunkView.Count; dIndex < dIndexCount; ++dIndex)
                            {
                                if ((dIndex & 1023) == 0)
                                {
                                    token.ThrowIfCancellationRequested();
                                }

                                var d = dChunkViewList[dChunkViewOffset + dIndex];
                                bool rHashHasMatch = false;
                                int? key = d.Key;
                                if (key != null && rHash.TryGetValue(key, out var rHashMatches))
                                {
                                    foreach (var r in rHashMatches)
                                    {
                                        token.ThrowIfCancellationRequested();
                                        rHashHasMatch = true;
                                        result.Add(new ResultShape0(r.Id, d.Id) { __musoqSequence = result.Count });
                                    }
                                }

                                if (!rHashHasMatch)
                                {
                                    result.Add(new ResultShape0(null, d.Id) { __musoqSequence = result.Count });
                                }
                            }

                            continue;
                        }
                    }

                    for (int dIndex = 0, dIndexCount = dChunk.Count; dIndex < dIndexCount; ++dIndex)
                    {
                        if ((dIndex & 1023) == 0)
                        {
                            token.ThrowIfCancellationRequested();
                        }

                        var d = dChunk[dIndex];
                        bool rHashHasMatch = false;
                        int? key = d.Key;
                        if (key != null && rHash.TryGetValue(key, out var rHashMatches))
                        {
                            foreach (var r in rHashMatches)
                            {
                                token.ThrowIfCancellationRequested();
                                rHashHasMatch = true;
                                result.Add(new ResultShape0(r.Id, d.Id) { __musoqSequence = result.Count });
                            }
                        }

                        if (!rHashHasMatch)
                        {
                            result.Add(new ResultShape0(null, d.Id) { __musoqSequence = result.Count });
                        }
                    }
                }

                EvaluationHelper.SortRecordsIfUnordered(result, Comparer<ResultShape0>.Create((left, right) =>
                {
                    var comparison = Nullable.Compare(left.Id, right.Id);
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
            public ResultShape0(int? Id, int Match)
            {
                this.Id = Id;
                this.Match = Match;
            }

            public int? Id { get; }
            public int Match { get; }
            public override int Count => 2;

            public override void VisitColumns<TVisitor>(ref TVisitor visitor)
            {
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(0, this.Id, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(1, this.Match, ref visitor);
            }

            public override T GetValue<T>(int columnIndex) => columnIndex switch
            {
                0 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int?>(this.Id),
                1 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.Match),
                _ => throw new ArgumentOutOfRangeException(nameof(columnIndex))};
            public int __musoqSequence { get; init; }
        }
    }
}
