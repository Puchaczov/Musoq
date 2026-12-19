// === Parsed Query ===
/*
select l.Id as LeftId, r.Id as RightId from #queryrowsample.rows() l inner join #queryrowsample.rows() r on l.Id = r.Id
*/

// === Logical Plan ===
/*
MultiStatement
  Project [l.Id as l.Id, r.Id as r.Id]
    Join [Inner] [(l.Id = r.Id)]
      SchemaScan [#queryrowsample.rows() as l]
      SchemaScan [#queryrowsample.rows() as r]
  Project [l.Id as LeftId, r.Id as RightId]
    CteRef [lr as lr]
*/

// === Physical Plan ===
/*
PhysicalMultiStatement
  PhysicalProject [l.Id as l.Id, r.Id as r.Id]
    PhysicalHashJoin [Inner] [build: r.Id] [probe: l.Id]
      PhysicalSchemaScan [#queryrowsample.rows() as l] [query-row:SealedClass;lifetime=EscapesScan;shape=3D4EDDB8B07DA3CD9EFD8F267D363EC943ADE8917A3F2B49DF8EE4CBED47227B]
      PhysicalSchemaScan [#queryrowsample.rows() as r] [query-row:SealedClass;lifetime=EscapesScan;shape=3D4EDDB8B07DA3CD9EFD8F267D363EC943ADE8917A3F2B49DF8EE4CBED47227B]
  PhysicalProject [l.Id as LeftId, r.Id as RightId]
    PhysicalCteRef [lr as lr]
*/

// === Execution Plan ===
/*
ExecutionPlan [compiled]
  Shapes
    Generated [QueryRow_3D4EDDB8B07D_C]
      Id: int <- field Field0
    Generated [QueryRow_3D4EDDB8B07D_C]
      Id: int <- field Field0
    Generated [ResultRow0]
      LeftId: int <- field LeftId
      RightId: int <- field RightId

  Body
    PhaseBoundary [Begin]
    PhaseBoundary [From]
    PhaseBoundary [Begin:cte0]
    PhaseBoundary [Select]
    SourceScan [l: QueryRow_3D4EDDB8B07D_C] -> lRows [query-row:SealedClass;lifetime=EscapesScan;shape=3D4EDDB8B07DA3CD9EFD8F267D363EC943ADE8917A3F2B49DF8EE4CBED47227B]
    SourceScan [r: QueryRow_3D4EDDB8B07D_C] -> rRows [query-row:SealedClass;lifetime=EscapesScan;shape=3D4EDDB8B07DA3CD9EFD8F267D363EC943ADE8917A3F2B49DF8EE4CBED47227B]
    CreateShapeRows [result: ResultRow0 from ResultRow0]
    CreateHash [rHash: int -> object]
    ChunkedForEach [r in rRows]
      HashAdd [rHash[r.Id] += r]
    ChunkedForEach [l in lRows]
      HashProbe [rHash[l.Id] -> rHashMatches]
        ForEach [r in rHashMatches]
          AppendShape [result <- ResultRow0(LeftId: l.Id, RightId: r.Id)]
    PhaseBoundary [End:cte0]
    ReturnRows [result: ResultRow0 <- ResultRow0]
*/

// === Generated C# ===

// === SyntaxTree:  ===
namespace GeneratedSample_Q241_QueryRowLifetimeBoundary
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
        private static readonly Column[] __columns_compiled_result_1 = new Column[]
        {
            new Column("LeftId", typeof(int), 0),
            new Column("RightId", typeof(int), 1)
        };
        private static readonly QueryRowShape __queryRowShape_3D4EDDB8B07D = new QueryRowShape(new QueryRowField[] { new QueryRowField(0, 0, "Id", typeof(int), false) });
        private static readonly IReadOnlyCollection<ISchemaColumn> __schemaColumns_compiled_l_0 = Array.AsReadOnly(new ISchemaColumn[] { new Column("Id", typeof(int), 0) });
        public ILogger Logger { get; set; }
        public IReadOnlyList<ScriptParameterContract> ParameterContracts { get; } = Array.Empty<ScriptParameterContract>();
        public IReadOnlyList<ScriptParameterDefinition> ParameterDefinitions { get; } = Array.Empty<ScriptParameterDefinition>();
        public ISchemaProvider Provider { get; set; }
        public ResultColumns ResultColumns { get; } = new ResultColumns(__columns_compiled_result_1);
        public IReadOnlyDictionary<string, SourceExecutionPlan> SourceExecutionPlans { get; set; }
        public IReadOnlyDictionary<string, IReadOnlyList<SourceRuntimeSettingDescription>> SourceRuntimeSettingDescriptionsBySourceContextId { get; set; }
        public IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> SourceRuntimeSettingsBySourceContextId { get; set; }
        public TypedParameterSnapshot TypedParameters { get; set; } = TypedParameterSnapshot.Empty;

        public event DataSourceEventHandler DataSourceProgress;
        public event QueryPhaseEventHandler PhaseChanged;
        public event QueryProgressEventHandler QueryProgress;
        public IEnumerable<IReadOnlyRow> Stream(QueryRunContext queryContext)
        {
            return ComputeRows_compiled_0(queryContext.Provider!, queryContext.SourceRuntimeSettingsBySourceContextId, queryContext.SourceExecutionPlans, queryContext.Logger!, queryContext);
        }

        private IEnumerable<ResultRow0> ComputeRows_compiled_0(ISchemaProvider provider, IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> sourceRuntimeSettingsBySourceContextId, IReadOnlyDictionary<string, SourceExecutionPlan> sourceExecutionPlans, ILogger logger, QueryRunContext queryContext)
        {
            foreach (var __musoqShapeRow in ComputeShapeRows_compiled_0(provider, sourceRuntimeSettingsBySourceContextId, sourceExecutionPlans, logger, queryContext))
            {
                yield return __musoqShapeRow;
            }
        }

        private IEnumerable<ResultRow0> ComputeShapeRows_compiled_0(ISchemaProvider provider, IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> sourceRuntimeSettingsBySourceContextId, IReadOnlyDictionary<string, SourceExecutionPlan> sourceExecutionPlans, ILogger logger, QueryRunContext queryContext)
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
                OnPhaseChanged("compiled:cte0", QueryPhase.Begin);
                try
                {
                    OnPhaseChanged("compiled", QueryPhase.Select);
                    var __lSchema = provider.GetSchema("#queryrowsample");
                    var __lSchemaQueryRows = __lSchema as Musoq.Schema.IQueryScopedRowSourceSchema ?? throw new InvalidOperationException("Source '#queryrowsample.rows' advertised QueryScopedRows but its runtime schema does not implement IQueryScopedRowSourceSchema (shape 3D4EDDB8B07DA3CD9EFD8F267D363EC943ADE8917A3F2B49DF8EE4CBED47227B).");
                    var lRowsSource = QuerySourceInvocation<QueryRow_3D4EDDB8B07D_C, QueryRowMaterializer_3D4EDDB8B07D_C>.Open(__lSchemaQueryRows, "rows", new QueryScopedRowSourceRequest(new SourceExecutionContext("l:1", sourceExecutionPlans["l:1"], token, __schemaColumns_compiled_l_0, sourceRuntimeSettingsBySourceContextId["l:1"], logger, OnDataSourceProgress) { WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["l:1"].Identity) }, __queryRowShape_3D4EDDB8B07D), global::Musoq.Schema.SourceArguments.Empty);
                    var lRows = __musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<QueryRow_3D4EDDB8B07D_C>(lRowsSource.Chunks, __musoqProgressContext, "l:1") : lRowsSource.Chunks;
                    var __rSchema = provider.GetSchema("#queryrowsample");
                    var __rSchemaQueryRows = __rSchema as Musoq.Schema.IQueryScopedRowSourceSchema ?? throw new InvalidOperationException("Source '#queryrowsample.rows' advertised QueryScopedRows but its runtime schema does not implement IQueryScopedRowSourceSchema (shape 3D4EDDB8B07DA3CD9EFD8F267D363EC943ADE8917A3F2B49DF8EE4CBED47227B).");
                    var rRowsSource = QuerySourceInvocation<QueryRow_3D4EDDB8B07D_C, QueryRowMaterializer_3D4EDDB8B07D_C>.Open(__rSchemaQueryRows, "rows", new QueryScopedRowSourceRequest(new SourceExecutionContext("r:1", sourceExecutionPlans["r:1"], token, __schemaColumns_compiled_l_0, sourceRuntimeSettingsBySourceContextId["r:1"], logger, OnDataSourceProgress) { WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["r:1"].Identity) }, __queryRowShape_3D4EDDB8B07D), global::Musoq.Schema.SourceArguments.Empty);
                    var rRows = __musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<QueryRow_3D4EDDB8B07D_C>(rRowsSource.Chunks, __musoqProgressContext, "r:1") : rRowsSource.Chunks;
                    var rHash = new Dictionary<int, HashJoinBucket<QueryRow_3D4EDDB8B07D_C>>();
                    foreach (var rChunk in rRows)
                    {
                        if (rChunk is global::Musoq.Schema.DataSources.RowChunk<QueryRow_3D4EDDB8B07D_C> rChunkView)
                        {
                            if (rChunkView.Source is QueryRow_3D4EDDB8B07D_C[] rChunkViewArray)
                            {
                                int rChunkViewOffset = rChunkView.Offset;
                                for (int rIndex = 0, rIndexCount = rChunkView.Count; rIndex < rIndexCount; ++rIndex)
                                {
                                    if ((rIndex & 1023) == 0)
                                    {
                                        token.ThrowIfCancellationRequested();
                                    }

                                    var r = rChunkViewArray[rChunkViewOffset + rIndex];
                                    int key = r.Field0;
                                    {
                                        ref var matches = ref System.Runtime.InteropServices.CollectionsMarshal.GetValueRefOrAddDefault(rHash, key, out var matchesExists);
                                        if (!matchesExists)
                                        {
                                            matches = new HashJoinBucket<QueryRow_3D4EDDB8B07D_C>(r);
                                        }
                                        else
                                        {
                                            matches.Add(r);
                                        }
                                    }
                                }

                                continue;
                            }

                            if (rChunkView.Source is List<QueryRow_3D4EDDB8B07D_C> rChunkViewList)
                            {
                                int rChunkViewOffset = rChunkView.Offset;
                                for (int rIndex = 0, rIndexCount = rChunkView.Count; rIndex < rIndexCount; ++rIndex)
                                {
                                    if ((rIndex & 1023) == 0)
                                    {
                                        token.ThrowIfCancellationRequested();
                                    }

                                    var r = rChunkViewList[rChunkViewOffset + rIndex];
                                    int key = r.Field0;
                                    {
                                        ref var matches = ref System.Runtime.InteropServices.CollectionsMarshal.GetValueRefOrAddDefault(rHash, key, out var matchesExists);
                                        if (!matchesExists)
                                        {
                                            matches = new HashJoinBucket<QueryRow_3D4EDDB8B07D_C>(r);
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
                            int key = r.Field0;
                            {
                                ref var matches = ref System.Runtime.InteropServices.CollectionsMarshal.GetValueRefOrAddDefault(rHash, key, out var matchesExists);
                                if (!matchesExists)
                                {
                                    matches = new HashJoinBucket<QueryRow_3D4EDDB8B07D_C>(r);
                                }
                                else
                                {
                                    matches.Add(r);
                                }
                            }
                        }
                    }

                    foreach (var lChunk in lRows)
                    {
                        if (lChunk is global::Musoq.Schema.DataSources.RowChunk<QueryRow_3D4EDDB8B07D_C> lChunkView)
                        {
                            if (lChunkView.Source is QueryRow_3D4EDDB8B07D_C[] lChunkViewArray)
                            {
                                int lChunkViewOffset = lChunkView.Offset;
                                for (int lIndex = 0, lIndexCount = lChunkView.Count; lIndex < lIndexCount; ++lIndex)
                                {
                                    if ((lIndex & 1023) == 0)
                                    {
                                        token.ThrowIfCancellationRequested();
                                    }

                                    var l = lChunkViewArray[lChunkViewOffset + lIndex];
                                    int key = l.Field0;
                                    if (rHash.TryGetValue(key, out var rHashMatches))
                                    {
                                        foreach (var r in rHashMatches)
                                        {
                                            token.ThrowIfCancellationRequested();
                                            yield return new ResultRow0(l.Field0, r.Field0);
                                        }
                                    }
                                }

                                continue;
                            }

                            if (lChunkView.Source is List<QueryRow_3D4EDDB8B07D_C> lChunkViewList)
                            {
                                int lChunkViewOffset = lChunkView.Offset;
                                for (int lIndex = 0, lIndexCount = lChunkView.Count; lIndex < lIndexCount; ++lIndex)
                                {
                                    if ((lIndex & 1023) == 0)
                                    {
                                        token.ThrowIfCancellationRequested();
                                    }

                                    var l = lChunkViewList[lChunkViewOffset + lIndex];
                                    int key = l.Field0;
                                    if (rHash.TryGetValue(key, out var rHashMatches))
                                    {
                                        foreach (var r in rHashMatches)
                                        {
                                            token.ThrowIfCancellationRequested();
                                            yield return new ResultRow0(l.Field0, r.Field0);
                                        }
                                    }
                                }

                                continue;
                            }
                        }

                        for (int lIndex = 0, lIndexCount = lChunk.Count; lIndex < lIndexCount; ++lIndex)
                        {
                            if ((lIndex & 1023) == 0)
                            {
                                token.ThrowIfCancellationRequested();
                            }

                            var l = lChunk[lIndex];
                            int key = l.Field0;
                            if (rHash.TryGetValue(key, out var rHashMatches))
                            {
                                foreach (var r in rHashMatches)
                                {
                                    token.ThrowIfCancellationRequested();
                                    yield return new ResultRow0(l.Field0, r.Field0);
                                }
                            }
                        }
                    }
                }
                finally
                {
                    OnPhaseChanged("compiled:cte0", QueryPhase.End);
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

        private readonly struct QueryRowMaterializer_3D4EDDB8B07D_C : IQueryRowMaterializer<QueryRow_3D4EDDB8B07D_C>
        {
            public static QueryRow_3D4EDDB8B07D_C Materialize<TReader>(scoped ref TReader reader)
                where TReader : IQuerySourceFieldReader, allows ref struct => new QueryRow_3D4EDDB8B07D_C(reader.Read<int>(0));
        }

        private sealed class QueryRow_3D4EDDB8B07D_C
        {
            public QueryRow_3D4EDDB8B07D_C(int __value0)
            {
                Field0 = __value0;
            }

            public int Field0 { get; }
        }

        private sealed class ResultRow0 : Row
        {
            public ResultRow0(int __value0, int __value1)
            {
                LeftId = __value0;
                RightId = __value1;
            }

            public override int Count => 2;
            public int LeftId { get; private set; }
            public int RightId { get; private set; }

            public override void AssignValue<T>(int columnNumber, T value)
            {
                global::Musoq.Runtime.Tables.TypedColumnRead.Discard<T>(columnNumber switch
                {
                    0 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.LeftId = global::Musoq.Runtime.Tables.TypedColumnRead.Read<int, T>(value)),
                    1 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.RightId = global::Musoq.Runtime.Tables.TypedColumnRead.Read<int, T>(value)),
                    _ => throw new ArgumentOutOfRangeException(nameof(columnNumber))});
            }

            public override T GetValue<T>(int columnIndex) => columnIndex switch
            {
                0 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.LeftId),
                1 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.RightId),
                _ => throw new ArgumentOutOfRangeException(nameof(columnIndex))};
            public override bool HasColumn(string name) => name switch
            {
                "LeftId" => true,
                "RightId" => true,
                _ => false
            };
            public override void VisitColumns<TVisitor>(ref TVisitor visitor)
            {
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(0, this.LeftId, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(1, this.RightId, ref visitor);
            }
        }
    }
}
