// === Parsed Query ===
/*
select r.GroupKey as Key, r.Bucket as Bucket, Sum(r.Amount) as Total from perf.rows() r group by r.GroupKey, r.Bucket
*/

// === Logical Plan ===
/*
MultiStatement
  Project [r.Bucket as r.Bucket, r.GroupKey as r.GroupKey, AggRef(r.Sum(r.Amount)) as r.Sum(r.Amount)]
    Aggregate [keys: r.GroupKey, r.Bucket] [aggs: Sum(Amount)]
      SchemaScan [#perf.rows() as r]
  Project [r.GroupKey as Key, r.Bucket as Bucket, r.Sum(r.Amount) as Total]
    CteRef [rScore as rScore]
*/

// === Physical Plan ===
/*
PhysicalMultiStatement
  PhysicalProject [r.Bucket as r.Bucket, r.GroupKey as r.GroupKey, AggRef(r.Sum(r.Amount)) as r.Sum(r.Amount)]
    PhysicalValueTupleAggregate [keys: r.GroupKey, r.Bucket] [aggs: Sum(Amount)]
      PhysicalSchemaScan [#perf.rows() as r]
  PhysicalProject [r.GroupKey as Key, r.Bucket as Bucket, r.Sum(r.Amount) as Total]
    PhysicalCteRef [rScore as rScore]
*/

// === Execution Plan ===
/*
ExecutionPlan [compiled]
  Shapes
    SourceEntity [r: PerformanceRow]
      Amount: decimal <- property Amount
      GroupKey: string <- property GroupKey
      Bucket: int <- property Bucket
    AggregateGroup [ResultAggregateGroup; keys: 2; typed aggs: 1]
    Generated [ResultRow0]
      Key: string <- field Key
      Bucket: int <- field Bucket
      Total: decimal? <- field Total

  Body
    PhaseBoundary [Begin]
    PhaseBoundary [From]
    SourceScan [r: PerformanceRow] -> rRows
    BeginResult [result: ResultRow0 from ResultRow0]
    PhaseBoundary [GroupBy]
    CreateValueTupleAggregateContext [groups: (string, int) -> ResultAggregateGroup]
    PartitionedAggregate [ordered, provider False, maxDegree 24]
    ReusablePartialGroups
    ChunkedForEach [r in rRows]
      GetOrAddValueTupleAggregateGroup [group = groups[(r.GroupKey, r.Bucket)] by r.GroupKey, r.Bucket; typed: ResultAggregateGroup]
      Let [amount: decimal = r.Amount]
      TypedAggregateSet [Set(group.__agg0, amount)]
    EnsureShapeCapacity [result <- groupsToFinalize.Count]
    PhaseBoundary [Select]
    ForEach [finalGroup in groupsToFinalize]
      EmitRow [result <- ResultRow0(Key: finalGroup.r.GroupKey, Bucket: finalGroup.r.Bucket, Total: r.Sum(r.Amount))]
    CompleteResult [result: ResultRow0 <- ResultRow0]
*/

// === Generated C# ===

// === SyntaxTree:  ===
namespace GeneratedSample_B14_CompositeGroups_BenchmarkStream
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
        private static readonly IReadOnlyCollection<ISchemaColumn> __schemaColumns_compiled_r_0 = Array.AsReadOnly(new ISchemaColumn[] { new Column("Amount", typeof(decimal), 0), new Column("GroupKey", typeof(string), 1), new Column("Bucket", typeof(int), 2) });
        private static readonly Column[] __columns_compiled_result_1 = new Column[]
        {
            new Column("Key", typeof(string), 0),
            new Column("Bucket", typeof(int), 1),
            new Column("Total", typeof(decimal?), 2)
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
                ScriptParameterBinder.ValidateNoParameters(queryContext.TypedParameters);
                OnPhaseChanged("compiled", QueryPhase.Begin);
                OnPhaseChanged("compiled", QueryPhase.From);
                var __rSchema = provider.GetSchema("#perf");
                var rRowsSource = SourceInvocation<Musoq.Benchmarks.Scenarios.PerformanceRow>.Open(__rSchema, "rows", new SourceExecutionContext("r:1", sourceExecutionPlans["r:1"], token, __schemaColumns_compiled_r_0, sourceRuntimeSettingsBySourceContextId["r:1"], logger, OnDataSourceProgress) { WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["r:1"].Identity) }, global::Musoq.Schema.SourceArguments.Empty);
                var rRows = __musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Benchmarks.Scenarios.PerformanceRow>(rRowsSource.Chunks, __musoqProgressContext, "r:1") : rRowsSource.Chunks;
                OnPhaseChanged("compiled", QueryPhase.GroupBy);
                var groupsToFinalize = new List<ResultAggregateGroup>();
                var groups = new Dictionary<(string, int), ResultAggregateGroup>();
                if (!global::Musoq.Runtime.PartitionedAggregate<Musoq.Benchmarks.Scenarios.PerformanceRow, (string, int), ResultAggregateGroup>.TryRun(rRowsSource, rRows, __musoqProgressContext, token, "r:1", 24, false, false, 1088L, static __key => 2L * (__key.Item1?.Length ?? 0), groupsToFinalize, new PartitionOperations0()))
                {
                    foreach (var rChunk in rRows)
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
                                    string groupKey0 = r.GroupKey;
                                    int groupKey1 = r.Bucket;
                                    ref var groupRef = ref System.Runtime.InteropServices.CollectionsMarshal.GetValueRefOrAddDefault(groups, (groupKey0, groupKey1), out var groupExists);
                                    if (!groupExists)
                                    {
                                        groupRef = new ResultAggregateGroup(groupKey0, groupKey1);
                                        groupsToFinalize.Add(groupRef);
                                    }

                                    ResultAggregateGroup group = groupRef;
                                    decimal amount = r.Amount;
                                    {
                                        var __agg0Input = (decimal?)amount;
                                        if (__agg0Input.HasValue)
                                        {
                                            var __agg0Current = __agg0Input.GetValueOrDefault();
                                            group.__agg0.Value = group.__agg0.HasValue ? checked(group.__agg0.Value + __agg0Current) : __agg0Current;
                                            group.__agg0.HasValue = true;
                                        }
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
                                    string groupKey0 = r.GroupKey;
                                    int groupKey1 = r.Bucket;
                                    ref var groupRef = ref System.Runtime.InteropServices.CollectionsMarshal.GetValueRefOrAddDefault(groups, (groupKey0, groupKey1), out var groupExists);
                                    if (!groupExists)
                                    {
                                        groupRef = new ResultAggregateGroup(groupKey0, groupKey1);
                                        groupsToFinalize.Add(groupRef);
                                    }

                                    ResultAggregateGroup group = groupRef;
                                    decimal amount = r.Amount;
                                    {
                                        var __agg0Input = (decimal?)amount;
                                        if (__agg0Input.HasValue)
                                        {
                                            var __agg0Current = __agg0Input.GetValueOrDefault();
                                            group.__agg0.Value = group.__agg0.HasValue ? checked(group.__agg0.Value + __agg0Current) : __agg0Current;
                                            group.__agg0.HasValue = true;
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
                            string groupKey0 = r.GroupKey;
                            int groupKey1 = r.Bucket;
                            ref var groupRef = ref System.Runtime.InteropServices.CollectionsMarshal.GetValueRefOrAddDefault(groups, (groupKey0, groupKey1), out var groupExists);
                            if (!groupExists)
                            {
                                groupRef = new ResultAggregateGroup(groupKey0, groupKey1);
                                groupsToFinalize.Add(groupRef);
                            }

                            ResultAggregateGroup group = groupRef;
                            decimal amount = r.Amount;
                            {
                                var __agg0Input = (decimal?)amount;
                                if (__agg0Input.HasValue)
                                {
                                    var __agg0Current = __agg0Input.GetValueOrDefault();
                                    group.__agg0.Value = group.__agg0.HasValue ? checked(group.__agg0.Value + __agg0Current) : __agg0Current;
                                    group.__agg0.HasValue = true;
                                }
                            }
                        }
                    }
                }

                OnPhaseChanged("compiled", QueryPhase.Select);
                foreach (var finalGroup in groupsToFinalize)
                {
                    token.ThrowIfCancellationRequested();
                    yield return new ResultRow0(finalGroup.__key0, finalGroup.__key1, (finalGroup.__agg0.HasValue ? (decimal?)finalGroup.__agg0.Value : null));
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

        private IEnumerable<ResultRow0> ComputeRows_compiled_0(QueryRunContext queryContext)
        {
            return ComputeShapeRows_compiled_0(queryContext);
        }

        private sealed class ResultAggregateGroup
        {
            public readonly string __key0;
            public readonly int __key1;
            public Musoq.Plugins.SumAggregateKernel<decimal>.State __agg0;
            public ResultAggregateGroup(string __key0, int __key1)
            {
                this.__key0 = __key0;
                this.__key1 = __key1;
                Musoq.Plugins.SumAggregateKernel<decimal>.Reset(ref this.__agg0);
            }

            public void MergeFrom(ResultAggregateGroup source)
            {
                Musoq.Plugins.SumAggregateKernel<decimal>.Merge(ref this.__agg0, in source.__agg0);
            }
        }

        private sealed class ResultRow0 : Row
        {
            public string Key { get; }
            public int Bucket { get; }
            public decimal? Total { get; }

            public ResultRow0(string __value0, int __value1, decimal? __value2)
            {
                Key = __value0;
                Bucket = __value1;
                Total = __value2;
            }

            public override int Count => 3;

            public override void VisitColumns<TVisitor>(ref TVisitor visitor)
            {
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(0, this.Key, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(1, this.Bucket, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(2, this.Total, ref visitor);
            }

            public override T GetValue<T>(int columnIndex) => columnIndex switch
            {
                0 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, string>(this.Key),
                1 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.Bucket),
                2 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, decimal?>(this.Total),
                _ => throw new ArgumentOutOfRangeException(nameof(columnIndex))};
        }

        private readonly struct PartitionOperations0 : global::Musoq.Runtime.IPartitionedAggregateOperations<Musoq.Benchmarks.Scenarios.PerformanceRow, (string, int), ResultAggregateGroup>, global::Musoq.Runtime.IReusablePartitionGroups<ResultAggregateGroup>
        {
            public void ResetPartial(ResultAggregateGroup __state)
            {
                Musoq.Plugins.SumAggregateKernel<decimal>.Reset(ref __state.__agg0);
            }

            public (string, int) ReadKey(scoped in Musoq.Benchmarks.Scenarios.PerformanceRow r) => (r.GroupKey, r.Bucket);
            public ResultAggregateGroup Create((string, int) __key) => new ResultAggregateGroup(__key.Item1, __key.Item2);
            public bool Accumulate(scoped in Musoq.Benchmarks.Scenarios.PerformanceRow r, ResultAggregateGroup group, ref global::Musoq.Runtime.DecimalAggregationBounds __bounds)
            {
                decimal amount = r.Amount;
                if (!__bounds.TryInclude(amount))
                    return false;
                {
                    var __agg0Input = (decimal?)amount;
                    if (__agg0Input.HasValue)
                    {
                        var __agg0Current = __agg0Input.GetValueOrDefault();
                        group.__agg0.Value = group.__agg0.HasValue ? checked(group.__agg0.Value + __agg0Current) : __agg0Current;
                        group.__agg0.HasValue = true;
                    }
                }

                return true;
            }

            public void Merge(ResultAggregateGroup __target, ResultAggregateGroup __partial) => __target.MergeFrom(__partial);
        }
    }
}
