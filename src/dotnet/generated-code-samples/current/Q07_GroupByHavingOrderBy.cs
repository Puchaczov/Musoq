// === Parsed Query ===
/*
select City, Country, Sum(Population) from #A.entities() group by City, Country having Count(City) > 0 order by Sum(Population) desc
*/

// === Logical Plan ===
/*
MultiStatement
  Project [ko3iko.Country as ko3iko.Country, ko3iko.City as ko3iko.City, AggRef(ko3iko.Sum(ko3iko.Population)) as ko3iko.Sum(ko3iko.Population)]
    Having [(AggRef(ko3iko.Count(ko3iko.City)) > 0)]
      Aggregate [keys: City, Country] [aggs: Sum(Population), Count(City)]
        SchemaScan [#A.entities() as ko3iko]
  Sort [ko3iko.Sum(ko3iko.Population) DESC]
    Project [ko3iko.City as City, ko3iko.Country as Country, ko3iko.Sum(ko3iko.Population) as Sum(Population)]
      CteRef [ko3ikoScore as ko3ikoScore]
*/

// === Physical Plan ===
/*
PhysicalMultiStatement
  PhysicalProject [ko3iko.Country as ko3iko.Country, ko3iko.City as ko3iko.City, AggRef(ko3iko.Sum(ko3iko.Population)) as ko3iko.Sum(ko3iko.Population)]
    PhysicalHaving [(AggRef(ko3iko.Count(ko3iko.City)) > 0)]
      PhysicalValueTupleAggregate [keys: City, Country] [aggs: Sum(Population), Count(City)]
        PhysicalSchemaScan [#A.entities() as ko3iko]
  PhysicalSort [ko3iko.Sum(ko3iko.Population) DESC]
    PhysicalProject [ko3iko.City as City, ko3iko.Country as Country, ko3iko.Sum(ko3iko.Population) as Sum(Population)]
      PhysicalCteRef [ko3ikoScore as ko3ikoScore]
*/

// === Execution Plan ===
/*
ExecutionPlan [compiled]
  Shapes
    SourceEntity [ko3iko: BasicEntity]
      City: string <- property City
      Country: string <- property Country
      Population: decimal <- property Population
    AggregateGroup [ResultAggregateGroup; keys: 2; typed aggs: 2]
    Generated [ResultRow0]
      City: string <- field City
      Country: string <- field Country
      Sum(Population): decimal? <- field Sum_Population_

  Body
    PhaseBoundary [Begin]
    PhaseBoundary [From]
    SourceScan [ko3iko: BasicEntity] -> ko3ikoRows
    CreateShapeRows [result: ResultShape0 from ResultRow0]
    PhaseBoundary [GroupBy]
    CreateValueTupleAggregateContext [groups: (string, string) -> ResultAggregateGroup]
    PhaseBoundary [Select]
    PartitionedAggregate [ordered, provider False, maxDegree 24]
    ReusablePartialGroups
    ChunkedForEach [ko3iko in ko3ikoRows]
      GetOrAddValueTupleAggregateGroup [group = groups[(ko3iko.City, ko3iko.Country)] by City, Country; typed: ResultAggregateGroup]
      Let [population: decimal = ko3iko.Population]
      TypedAggregateSet [Set(group.__agg0, population)]
      Let [city: string = ko3iko.City]
      TypedAggregateSet [Set(group.__agg1, city)]
    EnsureShapeCapacity [result <- groupsToFinalize.Count]
    ForEach [finalGroup in groupsToFinalize]
      If [(ko3iko.Count(ko3iko.City) > 0)]
        AppendShape [result <- ResultShape0(City: finalGroup.City, Country: finalGroup.Country, Sum(Population): ko3iko.Sum(ko3iko.Population))]
    SortOwnedBuffer [result by Sum(Population) DESC, stable sequence __musoqSequence] (adaptive)
    CompleteResult [resultSorted: ResultShape0 from owned buffer result]
*/

// === Generated C# ===

// === SyntaxTree:  ===
namespace GeneratedSample_Q07_GroupByHavingOrderBy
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
            new Column("City", typeof(string), 0),
            new Column("Country", typeof(string), 1),
            new Column("Sum(Population)", typeof(decimal?), 2)
        };
        private static readonly IReadOnlyCollection<ISchemaColumn> __schemaColumns_compiled_ko3iko_0 = Array.AsReadOnly(new ISchemaColumn[] { new Column("City", typeof(string), 0), new Column("Country", typeof(string), 1), new Column("Population", typeof(decimal), 2) });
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
            return ComputeRows_compiled_0(queryContext);
        }

        private IEnumerable<ResultShape0> ComputeRows_compiled_0(QueryRunContext queryContext)
        {
            return ComputeShapeRows_compiled_0(queryContext);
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
                var __ko3ikoSchema = provider.GetSchema("#A");
                var ko3ikoRowsSource = SourceInvocation<Musoq.Evaluator.Tests.Schema.Basic.BasicEntity>.Open(__ko3ikoSchema, "entities", new SourceExecutionContext("ko3iko:1", sourceExecutionPlans["ko3iko:1"], token, __schemaColumns_compiled_ko3iko_0, sourceRuntimeSettingsBySourceContextId["ko3iko:1"], logger, OnDataSourceProgress) { WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["ko3iko:1"].Identity) }, global::Musoq.Schema.SourceArguments.Empty);
                var ko3ikoRows = __musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Evaluator.Tests.Schema.Basic.BasicEntity>(ko3ikoRowsSource.Chunks, __musoqProgressContext, "ko3iko:1") : ko3ikoRowsSource.Chunks;
                var result = new List<ResultShape0>();
                OnPhaseChanged("compiled", QueryPhase.GroupBy);
                var groupsToFinalize = new List<ResultAggregateGroup>();
                var groups = new Dictionary<(string, string), ResultAggregateGroup>();
                OnPhaseChanged("compiled", QueryPhase.Select);
                if (!global::Musoq.Runtime.PartitionedAggregate<Musoq.Evaluator.Tests.Schema.Basic.BasicEntity, (string, string), ResultAggregateGroup>.TryRun(ko3ikoRowsSource, ko3ikoRows, __musoqProgressContext, token, "ko3iko:1", 24, false, false, 1152L, static __key => 2L * (__key.Item1?.Length ?? 0) + 2L * (__key.Item2?.Length ?? 0), groupsToFinalize, new PartitionOperations0()))
                {
                    foreach (var ko3ikoChunk in ko3ikoRows)
                    {
                        if (ko3ikoChunk is global::Musoq.Schema.DataSources.RowChunk<Musoq.Evaluator.Tests.Schema.Basic.BasicEntity> ko3ikoChunkView)
                        {
                            if (ko3ikoChunkView.Source is Musoq.Evaluator.Tests.Schema.Basic.BasicEntity[] ko3ikoChunkViewArray)
                            {
                                int ko3ikoChunkViewOffset = ko3ikoChunkView.Offset;
                                for (int ko3ikoIndex = 0, ko3ikoIndexCount = ko3ikoChunkView.Count; ko3ikoIndex < ko3ikoIndexCount; ++ko3ikoIndex)
                                {
                                    if ((ko3ikoIndex & 1023) == 0)
                                    {
                                        token.ThrowIfCancellationRequested();
                                    }

                                    var ko3iko = ko3ikoChunkViewArray[ko3ikoChunkViewOffset + ko3ikoIndex];
                                    string groupKey0 = ko3iko.City;
                                    string groupKey1 = ko3iko.Country;
                                    ref var groupRef = ref System.Runtime.InteropServices.CollectionsMarshal.GetValueRefOrAddDefault(groups, (groupKey0, groupKey1), out var groupExists);
                                    if (!groupExists)
                                    {
                                        groupRef = new ResultAggregateGroup(groupKey0, groupKey1);
                                        groupsToFinalize.Add(groupRef);
                                    }

                                    ResultAggregateGroup group = groupRef;
                                    decimal population = ko3iko.Population;
                                    {
                                        var __agg0Input = (decimal?)population;
                                        if (__agg0Input.HasValue)
                                        {
                                            var __agg0Current = __agg0Input.GetValueOrDefault();
                                            group.__agg0.Value = group.__agg0.HasValue ? checked(group.__agg0.Value + __agg0Current) : __agg0Current;
                                            group.__agg0.HasValue = true;
                                        }
                                    }

                                    string city = ko3iko.City;
                                    if ((string)city != null)
                                    {
                                        group.__agg1.Count = checked(group.__agg1.Count + 1L);
                                    }
                                }

                                continue;
                            }

                            if (ko3ikoChunkView.Source is List<Musoq.Evaluator.Tests.Schema.Basic.BasicEntity> ko3ikoChunkViewList)
                            {
                                int ko3ikoChunkViewOffset = ko3ikoChunkView.Offset;
                                for (int ko3ikoIndex = 0, ko3ikoIndexCount = ko3ikoChunkView.Count; ko3ikoIndex < ko3ikoIndexCount; ++ko3ikoIndex)
                                {
                                    if ((ko3ikoIndex & 1023) == 0)
                                    {
                                        token.ThrowIfCancellationRequested();
                                    }

                                    var ko3iko = ko3ikoChunkViewList[ko3ikoChunkViewOffset + ko3ikoIndex];
                                    string groupKey0 = ko3iko.City;
                                    string groupKey1 = ko3iko.Country;
                                    ref var groupRef = ref System.Runtime.InteropServices.CollectionsMarshal.GetValueRefOrAddDefault(groups, (groupKey0, groupKey1), out var groupExists);
                                    if (!groupExists)
                                    {
                                        groupRef = new ResultAggregateGroup(groupKey0, groupKey1);
                                        groupsToFinalize.Add(groupRef);
                                    }

                                    ResultAggregateGroup group = groupRef;
                                    decimal population = ko3iko.Population;
                                    {
                                        var __agg0Input = (decimal?)population;
                                        if (__agg0Input.HasValue)
                                        {
                                            var __agg0Current = __agg0Input.GetValueOrDefault();
                                            group.__agg0.Value = group.__agg0.HasValue ? checked(group.__agg0.Value + __agg0Current) : __agg0Current;
                                            group.__agg0.HasValue = true;
                                        }
                                    }

                                    string city = ko3iko.City;
                                    if ((string)city != null)
                                    {
                                        group.__agg1.Count = checked(group.__agg1.Count + 1L);
                                    }
                                }

                                continue;
                            }
                        }

                        for (int ko3ikoIndex = 0, ko3ikoIndexCount = ko3ikoChunk.Count; ko3ikoIndex < ko3ikoIndexCount; ++ko3ikoIndex)
                        {
                            if ((ko3ikoIndex & 1023) == 0)
                            {
                                token.ThrowIfCancellationRequested();
                            }

                            var ko3iko = ko3ikoChunk[ko3ikoIndex];
                            string groupKey0 = ko3iko.City;
                            string groupKey1 = ko3iko.Country;
                            ref var groupRef = ref System.Runtime.InteropServices.CollectionsMarshal.GetValueRefOrAddDefault(groups, (groupKey0, groupKey1), out var groupExists);
                            if (!groupExists)
                            {
                                groupRef = new ResultAggregateGroup(groupKey0, groupKey1);
                                groupsToFinalize.Add(groupRef);
                            }

                            ResultAggregateGroup group = groupRef;
                            decimal population = ko3iko.Population;
                            {
                                var __agg0Input = (decimal?)population;
                                if (__agg0Input.HasValue)
                                {
                                    var __agg0Current = __agg0Input.GetValueOrDefault();
                                    group.__agg0.Value = group.__agg0.HasValue ? checked(group.__agg0.Value + __agg0Current) : __agg0Current;
                                    group.__agg0.HasValue = true;
                                }
                            }

                            string city = ko3iko.City;
                            if ((string)city != null)
                            {
                                group.__agg1.Count = checked(group.__agg1.Count + 1L);
                            }
                        }
                    }
                }

                result.EnsureCapacity(groupsToFinalize.Count);
                foreach (var finalGroup in groupsToFinalize)
                {
                    token.ThrowIfCancellationRequested();
                    if ((finalGroup.__agg1.Count > 0))
                    {
                        result.Add(new ResultShape0(finalGroup.__key0, finalGroup.__key1, finalGroup.__agg0.HasValue ? (decimal?)finalGroup.__agg0.Value : null) { __musoqSequence = result.Count });
                    }
                }

                EvaluationHelper.SortRecordsIfUnordered(result, Comparer<ResultShape0>.Create((left, right) =>
                {
                    var comparison = Nullable.Compare(left.Sum_Population_, right.Sum_Population_);
                    comparison = -comparison;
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

        private readonly struct PartitionOperations0 : global::Musoq.Runtime.IPartitionedAggregateOperations<Musoq.Evaluator.Tests.Schema.Basic.BasicEntity, (string, string), ResultAggregateGroup>, global::Musoq.Runtime.IReusablePartitionGroups<ResultAggregateGroup>
        {
            public void ResetPartial(ResultAggregateGroup __state)
            {
                Musoq.Plugins.SumAggregateKernel<decimal>.Reset(ref __state.__agg0);
                Musoq.Plugins.CountReferenceAggregateKernel<string>.Reset(ref __state.__agg1);
            }

            public (string, string) ReadKey(scoped in Musoq.Evaluator.Tests.Schema.Basic.BasicEntity ko3iko) => (ko3iko.City, ko3iko.Country);
            public ResultAggregateGroup Create((string, string) __key) => new ResultAggregateGroup(__key.Item1, __key.Item2);
            public bool Accumulate(scoped in Musoq.Evaluator.Tests.Schema.Basic.BasicEntity ko3iko, ResultAggregateGroup group, ref global::Musoq.Runtime.DecimalAggregationBounds __bounds)
            {
                decimal population = ko3iko.Population;
                if (!__bounds.TryInclude(population))
                    return false;
                {
                    var __agg0Input = (decimal?)population;
                    if (__agg0Input.HasValue)
                    {
                        var __agg0Current = __agg0Input.GetValueOrDefault();
                        group.__agg0.Value = group.__agg0.HasValue ? checked(group.__agg0.Value + __agg0Current) : __agg0Current;
                        group.__agg0.HasValue = true;
                    }
                }

                string city = ko3iko.City;
                if ((string)city != null)
                {
                    group.__agg1.Count = checked(group.__agg1.Count + 1L);
                }

                return true;
            }

            public void Merge(ResultAggregateGroup __target, ResultAggregateGroup __partial) => __target.MergeFrom(__partial);
        }

        private sealed class ResultAggregateGroup
        {
            public Musoq.Plugins.SumAggregateKernel<decimal>.State __agg0;
            public Musoq.Plugins.CountReferenceAggregateKernel<string>.State __agg1;
            public readonly string __key0;
            public readonly string __key1;
            public ResultAggregateGroup(string __key0, string __key1)
            {
                this.__key0 = __key0;
                this.__key1 = __key1;
                Musoq.Plugins.SumAggregateKernel<decimal>.Reset(ref this.__agg0);
                Musoq.Plugins.CountReferenceAggregateKernel<string>.Reset(ref this.__agg1);
            }

            public void MergeFrom(ResultAggregateGroup source)
            {
                Musoq.Plugins.SumAggregateKernel<decimal>.Merge(ref this.__agg0, in source.__agg0);
                Musoq.Plugins.CountReferenceAggregateKernel<string>.Merge(ref this.__agg1, in source.__agg1);
            }
        }

        private sealed class ResultShape0 : Row
        {
            public ResultShape0(string City, string Country, decimal? Sum_Population_)
            {
                this.City = City;
                this.Country = Country;
                this.Sum_Population_ = Sum_Population_;
            }

            public string City { get; }
            public override int Count => 3;
            public string Country { get; }
            public decimal? Sum_Population_ { get; }
            public int __musoqSequence { get; init; }

            public override T GetValue<T>(int columnIndex) => columnIndex switch
            {
                0 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, string>(this.City),
                1 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, string>(this.Country),
                2 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, decimal?>(this.Sum_Population_),
                _ => throw new ArgumentOutOfRangeException(nameof(columnIndex))
            };
            public override void VisitColumns<TVisitor>(ref TVisitor visitor)
            {
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(0, this.City, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(1, this.Country, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(2, this.Sum_Population_, ref visitor);
            }
        }
    }
}
