// === Parsed Query ===
/*
with cte as (select distinct a.Country as Country from #A.Entities() a inner join #B.Entities() b on a.Country = b.Country) select Country from cte
*/

// === Logical Plan ===
/*
Cte
  Definition [cte]
    MultiStatement
      Project [a.Country as a.Country, b.Country as b.Country]
        Join [Inner] [(a.Country = b.Country)]
          SchemaScan [#A.Entities() as a]
          SchemaScan [#B.Entities() as b]
      Project [a.Country as a.Country]
        Aggregate [keys: a.Country] [aggs: ]
          CteRef [ab as ab]
      Project [a.Country as Country]
        CteRef [abScore as abScore]
  Query
    MultiStatement
      Project [cte.Country as Country]
        CteRef [cte as cte]
*/

// === Physical Plan ===
/*
PhysicalCte
  Definition [cte]
    PhysicalMultiStatement
      PhysicalProject [a.Country as a.Country]
        PhysicalSingleKeyAggregate [key: a.Country (String)] [aggs: ]
          PhysicalHashJoin [Inner] [build: b.Country] [probe: a.Country]
            PhysicalSchemaScan [#A.Entities() as a]
            PhysicalSchemaScan [#B.Entities() as b]
      PhysicalProject [a.Country as Country]
        PhysicalCteRef [abScore as abScore]
  Query
    PhysicalMultiStatement
      PhysicalProject [cte.Country as Country]
        PhysicalCteRef [cte as cte]
*/

// === Execution Plan ===
/*
ExecutionPlan [compiled]
  Shapes
    SourceEntity [a: BasicEntity]
      Country: string <- property Country
    SourceEntity [b: BasicEntity]
      Country: string <- property Country
    Generated [Cte0Row0]
      Country: string <- field Country
    TableRow [cte]
      Country: string <- field Country
    Generated [ResultRow0]
      Country: string <- field Country

  Body
    PhaseBoundary [Begin]
    PhaseBoundary [Begin:cte0]
    PhaseBoundary [From:cte0]
    SourceScan [a: BasicEntity] -> cte0_aRows
    PhaseBoundary [GroupBy:cte0]
    SourceScan [b: BasicEntity] -> cte0_bRows
    CreateHash [cte0BHash: string -> BasicEntity]
    ChunkedForEach [b in cte0_bRows] [reserve cte0BHash after 64 new keys, minimum chunk 128, up to 8192 keys]
      HashAdd [cte0BHash[b.Country] += b]
    CreateTable [cte0: Cte0Row0]
    CreateKeySet [cte0DistinctKeys: string]
    PhaseBoundary [Select:cte0]
    ChunkedForEach [a in cte0_aRows]
      HashProbe [cte0BHash[a.Country] -> cte0BHashMatches]
        ForEach [b in cte0BHashMatches]
          Let [country: string = a.Country]
          If [Add(country)]
            AppendRow [cte0 <- Cte0Row0(Country: country)]
    StoreTable [cte0 -> _cteRowResults.Slot0: List<Cte0Row0>]
    PhaseBoundary [End:cte0]
    BeginResult [result: ResultRow0 from ResultRow0]
    PhaseBoundary [From]
    ForEach [cte in _cteRowResults.Slot0]
      EmitRow [result <- ResultRow0(Country: cte.Country)]
    PhaseBoundary [Select]
    CompleteResult [result: ResultRow0 <- ResultRow0]
*/

// === Generated C# ===

// === SyntaxTree:  ===
namespace GeneratedSample_Q50_CteDistinctJoinByCountry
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
        private static readonly Column[] __columns_compiled_cte0_1 = new Column[]
        {
            new Column("Country", typeof(string), 0)
        };
        private static readonly IReadOnlyCollection<ISchemaColumn> __schemaColumns_compiled_a_0 = Array.AsReadOnly(new ISchemaColumn[] { new Column("Country", typeof(string), 0) });
        public ILogger Logger { get; set; }
        public IReadOnlyList<ScriptParameterContract> ParameterContracts { get; } = Array.Empty<ScriptParameterContract>();
        public IReadOnlyList<ScriptParameterDefinition> ParameterDefinitions { get; } = Array.Empty<ScriptParameterDefinition>();
        public ISchemaProvider Provider { get; set; }
        public ResultColumns ResultColumns { get; } = new ResultColumns(__columns_compiled_cte0_1);
        public IReadOnlyDictionary<string, SourceExecutionPlan> SourceExecutionPlans { get; set; }
        public IReadOnlyDictionary<string, IReadOnlyList<SourceRuntimeSettingDescription>> SourceRuntimeSettingDescriptionsBySourceContextId { get; set; }
        public IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> SourceRuntimeSettingsBySourceContextId { get; set; }
        public TypedParameterSnapshot TypedParameters { get; set; } = TypedParameterSnapshot.Empty;

        public event DataSourceEventHandler DataSourceProgress;
        public event QueryPhaseEventHandler PhaseChanged;
        public event QueryProgressEventHandler QueryProgress;
        public IEnumerable<IReadOnlyRow> Stream(QueryRunContext queryContext)
        {
            return ComputeRows_compiled_0(queryContext);
        }

        private IEnumerable<ResultRow0> ComputeRows_compiled_0(QueryRunContext queryContext)
        {
            return ComputeShapeRows_compiled_0(queryContext);
        }

        private IEnumerable<ResultRow0> ComputeShapeRows_compiled_0(QueryRunContext queryContext)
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
                var _cteRowResults = new CteRowResults();
                ScriptParameterBinder.ValidateNoParameters(queryContext.TypedParameters);
                OnPhaseChanged("compiled", QueryPhase.Begin);
                _cteRowResults.Slot0 = BuildCte0(provider, sourceRuntimeSettingsBySourceContextId, sourceExecutionPlans, logger, token, __musoqProgressContext, OnDataSourceProgress, OnQueryProgress, OnPhaseChanged, _cteRowResults);
                OnPhaseChanged("compiled", QueryPhase.From);
                var __storedTable0Rows = _cteRowResults.Slot0;
                for (int __storedTable0Index = 0; __storedTable0Index < __storedTable0Rows.Count; ++__storedTable0Index)
                {
                    if ((__storedTable0Index & 1023) == 0)
                    {
                        token.ThrowIfCancellationRequested();
                    }

                    Cte0Row0 cte = __storedTable0Rows[__storedTable0Index];
                    yield return new ResultRow0(cte.Country);
                }

                OnPhaseChanged("compiled", QueryPhase.Select);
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
        private static List<Cte0Row0> BuildCte0(Musoq.Schema.ISchemaProvider provider, IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> sourceRuntimeSettingsBySourceContextId, IReadOnlyDictionary<string, SourceExecutionPlan> sourceExecutionPlans, Microsoft.Extensions.Logging.ILogger logger, CancellationToken token, QueryRunContext? __musoqProgressContext, Musoq.Schema.DataSourceEventHandler OnDataSourceProgress, Musoq.Runtime.QueryProgressEventHandler OnQueryProgress, Action<string, QueryPhase> OnPhaseChanged, CteRowResults _cteRowResults)
        {
            OnPhaseChanged("compiled:cte0", QueryPhase.Begin);
            try
            {
                var __cte0_aSchema = provider.GetSchema("#A");
                var cte0_aRowsSource = SourceInvocation<Musoq.Evaluator.Tests.Schema.Basic.BasicEntity>.Open(__cte0_aSchema, "Entities", new SourceExecutionContext("a:1", sourceExecutionPlans["a:1"], token, __schemaColumns_compiled_a_0, sourceRuntimeSettingsBySourceContextId["a:1"], logger, OnDataSourceProgress) { WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["a:1"].Identity) }, global::Musoq.Schema.SourceArguments.Empty);
                var cte0_aRows = __musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Evaluator.Tests.Schema.Basic.BasicEntity>(cte0_aRowsSource.Chunks, __musoqProgressContext, "a:1") : cte0_aRowsSource.Chunks;
                var __cte0_bSchema = provider.GetSchema("#B");
                var cte0_bRowsSource = SourceInvocation<Musoq.Evaluator.Tests.Schema.Basic.BasicEntity>.Open(__cte0_bSchema, "Entities", new SourceExecutionContext("b:1", sourceExecutionPlans["b:1"], token, __schemaColumns_compiled_a_0, sourceRuntimeSettingsBySourceContextId["b:1"], logger, OnDataSourceProgress) { WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["b:1"].Identity) }, global::Musoq.Schema.SourceArguments.Empty);
                var cte0_bRows = __musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Evaluator.Tests.Schema.Basic.BasicEntity>(cte0_bRowsSource.Chunks, __musoqProgressContext, "b:1") : cte0_bRowsSource.Chunks;
                var cte0BHash = new Dictionary<string, HashJoinBucket<Musoq.Evaluator.Tests.Schema.Basic.BasicEntity>>();
                foreach (var bChunk in cte0_bRows)
                {
                    var cte0BHashInitialKeys = cte0BHash.Count;
                    if (bChunk is global::Musoq.Schema.DataSources.RowChunk<Musoq.Evaluator.Tests.Schema.Basic.BasicEntity> bChunkView)
                    {
                        if (bChunkView.Source is Musoq.Evaluator.Tests.Schema.Basic.BasicEntity[] bChunkViewArray)
                        {
                            int bChunkViewOffset = bChunkView.Offset;
                            for (int bIndex = 0, bIndexCount = bChunkView.Count; bIndex < bIndexCount; ++bIndex)
                            {
                                if ((bIndex & 1023) == 0)
                                {
                                    token.ThrowIfCancellationRequested();
                                }

                                var b = bChunkViewArray[bChunkViewOffset + bIndex];
                                if (bIndex == 64 && bIndexCount >= 128 && cte0BHashInitialKeys <= bIndexCount && cte0BHashInitialKeys < 8192 && cte0BHash.Count - cte0BHashInitialKeys == 64)
                                {
                                    cte0BHash.EnsureCapacity((int)System.Math.Min(8192L, (long)bIndexCount + cte0BHashInitialKeys));
                                }

                                string key = b.Country;
                                if (key == null)
                                    continue;
                                {
                                    ref var matches = ref System.Runtime.InteropServices.CollectionsMarshal.GetValueRefOrAddDefault(cte0BHash, key, out var matchesExists);
                                    if (!matchesExists)
                                    {
                                        matches = new HashJoinBucket<Musoq.Evaluator.Tests.Schema.Basic.BasicEntity>(b);
                                    }
                                    else
                                    {
                                        matches.Add(b);
                                    }
                                }
                            }

                            continue;
                        }

                        if (bChunkView.Source is List<Musoq.Evaluator.Tests.Schema.Basic.BasicEntity> bChunkViewList)
                        {
                            int bChunkViewOffset = bChunkView.Offset;
                            for (int bIndex = 0, bIndexCount = bChunkView.Count; bIndex < bIndexCount; ++bIndex)
                            {
                                if ((bIndex & 1023) == 0)
                                {
                                    token.ThrowIfCancellationRequested();
                                }

                                var b = bChunkViewList[bChunkViewOffset + bIndex];
                                if (bIndex == 64 && bIndexCount >= 128 && cte0BHashInitialKeys <= bIndexCount && cte0BHashInitialKeys < 8192 && cte0BHash.Count - cte0BHashInitialKeys == 64)
                                {
                                    cte0BHash.EnsureCapacity((int)System.Math.Min(8192L, (long)bIndexCount + cte0BHashInitialKeys));
                                }

                                string key = b.Country;
                                if (key == null)
                                    continue;
                                {
                                    ref var matches = ref System.Runtime.InteropServices.CollectionsMarshal.GetValueRefOrAddDefault(cte0BHash, key, out var matchesExists);
                                    if (!matchesExists)
                                    {
                                        matches = new HashJoinBucket<Musoq.Evaluator.Tests.Schema.Basic.BasicEntity>(b);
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
                        if (bIndex == 64 && bIndexCount >= 128 && cte0BHashInitialKeys <= bIndexCount && cte0BHashInitialKeys < 8192 && cte0BHash.Count - cte0BHashInitialKeys == 64)
                        {
                            cte0BHash.EnsureCapacity((int)System.Math.Min(8192L, (long)bIndexCount + cte0BHashInitialKeys));
                        }

                        string key = b.Country;
                        if (key == null)
                            continue;
                        {
                            ref var matches = ref System.Runtime.InteropServices.CollectionsMarshal.GetValueRefOrAddDefault(cte0BHash, key, out var matchesExists);
                            if (!matchesExists)
                            {
                                matches = new HashJoinBucket<Musoq.Evaluator.Tests.Schema.Basic.BasicEntity>(b);
                            }
                            else
                            {
                                matches.Add(b);
                            }
                        }
                    }
                }

                var cte0 = new List<Cte0Row0>();
                var cte0DistinctKeys = new HashSet<string>();
                foreach (var aChunk in cte0_aRows)
                {
                    if (aChunk is global::Musoq.Schema.DataSources.RowChunk<Musoq.Evaluator.Tests.Schema.Basic.BasicEntity> aChunkView)
                    {
                        if (aChunkView.Source is Musoq.Evaluator.Tests.Schema.Basic.BasicEntity[] aChunkViewArray)
                        {
                            int aChunkViewOffset = aChunkView.Offset;
                            for (int aIndex = 0, aIndexCount = aChunkView.Count; aIndex < aIndexCount; ++aIndex)
                            {
                                if ((aIndex & 1023) == 0)
                                {
                                    token.ThrowIfCancellationRequested();
                                }

                                var a = aChunkViewArray[aChunkViewOffset + aIndex];
                                string key = a.Country;
                                if (key != null && cte0BHash.TryGetValue(key, out var cte0BHashMatches))
                                {
                                    foreach (var b in cte0BHashMatches)
                                    {
                                        token.ThrowIfCancellationRequested();
                                        string country = a.Country;
                                        if ((bool)cte0DistinctKeys.Add(country))
                                        {
                                            cte0.Add(new Cte0Row0(country));
                                        }
                                    }
                                }
                            }

                            continue;
                        }

                        if (aChunkView.Source is List<Musoq.Evaluator.Tests.Schema.Basic.BasicEntity> aChunkViewList)
                        {
                            int aChunkViewOffset = aChunkView.Offset;
                            for (int aIndex = 0, aIndexCount = aChunkView.Count; aIndex < aIndexCount; ++aIndex)
                            {
                                if ((aIndex & 1023) == 0)
                                {
                                    token.ThrowIfCancellationRequested();
                                }

                                var a = aChunkViewList[aChunkViewOffset + aIndex];
                                string key = a.Country;
                                if (key != null && cte0BHash.TryGetValue(key, out var cte0BHashMatches))
                                {
                                    foreach (var b in cte0BHashMatches)
                                    {
                                        token.ThrowIfCancellationRequested();
                                        string country = a.Country;
                                        if ((bool)cte0DistinctKeys.Add(country))
                                        {
                                            cte0.Add(new Cte0Row0(country));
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
                        string key = a.Country;
                        if (key != null && cte0BHash.TryGetValue(key, out var cte0BHashMatches))
                        {
                            foreach (var b in cte0BHashMatches)
                            {
                                token.ThrowIfCancellationRequested();
                                string country = a.Country;
                                if ((bool)cte0DistinctKeys.Add(country))
                                {
                                    cte0.Add(new Cte0Row0(country));
                                }
                            }
                        }
                    }
                }

                return cte0;
            }
            finally
            {
                OnPhaseChanged("compiled:cte0", QueryPhase.End);
            }
        }

        private sealed class Cte0Row0
        {
            public Cte0Row0(string __value0)
            {
                Country = __value0;
            }

            public string Country { get; }
        }

        private sealed class CteRowResults
        {
            public List<Cte0Row0> Slot0;
        }

        private sealed class ResultRow0 : Row
        {
            public ResultRow0(string __value0)
            {
                Country = __value0;
            }

            public override int Count => 1;
            public string Country { get; }

            public override T GetValue<T>(int columnIndex) => columnIndex switch
            {
                0 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, string>(this.Country),
                _ => throw new ArgumentOutOfRangeException(nameof(columnIndex))
            };
            public override void VisitColumns<TVisitor>(ref TVisitor visitor)
            {
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(0, this.Country, ref visitor);
            }
        }
    }
}
