// === Parsed Query ===
/*
select Count(Name), Sum(Population), Min(Population), Max(Population) from #A.entities()
*/

// === Logical Plan ===
/*
MultiStatement
  Project [1 as 1, AggRef(ko3iko.Max(ko3iko.Population)) as ko3iko.Max(ko3iko.Population), AggRef(ko3iko.Min(ko3iko.Population)) as ko3iko.Min(ko3iko.Population), AggRef(ko3iko.Sum(ko3iko.Population)) as ko3iko.Sum(ko3iko.Population), AggRef(ko3iko.Count(ko3iko.Name)) as ko3iko.Count(ko3iko.Name)]
    Aggregate [keys: 1] [aggs: Max(Population), Min(Population), Sum(Population), Count(Name)]
      SchemaScan [#A.entities() as ko3iko]
  Project [ko3iko.Count(ko3iko.Name) as Count(Name), ko3iko.Sum(ko3iko.Population) as Sum(Population), ko3iko.Min(ko3iko.Population) as Min(Population), ko3iko.Max(ko3iko.Population) as Max(Population)]
    CteRef [ko3ikoScore as ko3ikoScore]
*/

// === Physical Plan ===
/*
PhysicalMultiStatement
  PhysicalProject [AggRef(ko3iko.Max(ko3iko.Population)) as ko3iko.Max(ko3iko.Population), AggRef(ko3iko.Min(ko3iko.Population)) as ko3iko.Min(ko3iko.Population), AggRef(ko3iko.Sum(ko3iko.Population)) as ko3iko.Sum(ko3iko.Population), AggRef(ko3iko.Count(ko3iko.Name)) as ko3iko.Count(ko3iko.Name)]
    PhysicalSingleKeyAggregate [key: 1 (Int16)] [aggs: Max(Population), Min(Population), Sum(Population), Count(Name)]
      PhysicalSchemaScan [#A.entities() as ko3iko]
  PhysicalProject [ko3iko.Count(ko3iko.Name) as Count(Name), ko3iko.Sum(ko3iko.Population) as Sum(Population), ko3iko.Min(ko3iko.Population) as Min(Population), ko3iko.Max(ko3iko.Population) as Max(Population)]
    PhysicalCteRef [ko3ikoScore as ko3ikoScore]
*/

// === Execution Plan ===
/*
ExecutionPlan [compiled]
  Shapes
    SourceEntity [ko3iko: BasicEntity]
      Name: string <- property Name
      Population: decimal <- property Population
    AggregateGroup [ResultAggregateGroup; keys: 0; typed aggs: 4]
    Generated [ResultRow0]
      Count(Name): long <- field Count_Name_
      Sum(Population): decimal? <- field Sum_Population_
      Min(Population): decimal? <- field Min_Population_
      Max(Population): decimal? <- field Max_Population_

  Body
    PhaseBoundary [Begin]
    PhaseBoundary [From]
    SourceScan [ko3iko: BasicEntity] -> ko3ikoRows
    BeginResult [result: ResultRow0 from ResultRow0]
    CreateAggregateContext [rootGroup, group, groupsToFinalize; typed: ResultAggregateGroup]
    PartitionedAggregate [ordered, provider False, maxDegree 24]
    ChunkedForEach [ko3iko in ko3ikoRows]
      EnsureAggregateGroup [group; typed: ResultAggregateGroup]
      Let [population: decimal = ko3iko.Population]
      TypedAggregateSet [Set(group.__agg0, population)]
      Let [population1: decimal = ko3iko.Population]
      TypedAggregateSet [Set(group.__agg1, population1)]
      Let [population2: decimal = ko3iko.Population]
      TypedAggregateSet [Set(group.__agg2, population2)]
      Let [name: string = ko3iko.Name]
      TypedAggregateSet [Set(group.__agg3, name)]
    EnsureShapeCapacity [result <- groupsToFinalize.Count]
    PhaseBoundary [Select]
    ForEach [finalGroup in groupsToFinalize]
      EmitRow [result <- ResultRow0(Count(Name): ko3iko.Count(ko3iko.Name), Sum(Population): ko3iko.Sum(ko3iko.Population), Min(Population): ko3iko.Min(ko3iko.Population), Max(Population): ko3iko.Max(ko3iko.Population))]
    CompleteResult [result: ResultRow0 <- ResultRow0]
*/

// === Generated C# ===

// === SyntaxTree:  ===
namespace GeneratedSample_Q24_AggregateNoGroupBy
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
            new Column("Count(Name)", typeof(long), 0),
            new Column("Sum(Population)", typeof(decimal?), 1),
            new Column("Min(Population)", typeof(decimal?), 2),
            new Column("Max(Population)", typeof(decimal?), 3)
        };
        private static readonly IReadOnlyCollection<ISchemaColumn> __schemaColumns_compiled_ko3iko_0 = Array.AsReadOnly(new ISchemaColumn[] { new Column("Name", typeof(string), 0), new Column("Population", typeof(decimal), 1) });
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
                ScriptParameterBinder.ValidateNoParameters(queryContext.TypedParameters);
                OnPhaseChanged("compiled", QueryPhase.Begin);
                OnPhaseChanged("compiled", QueryPhase.From);
                var __ko3ikoSchema = provider.GetSchema("#A");
                var ko3ikoRowsSource = SourceInvocation<Musoq.Evaluator.Tests.Schema.Basic.BasicEntity>.Open(__ko3ikoSchema, "entities", new SourceExecutionContext("ko3iko:1", sourceExecutionPlans["ko3iko:1"], token, __schemaColumns_compiled_ko3iko_0, sourceRuntimeSettingsBySourceContextId["ko3iko:1"], logger, OnDataSourceProgress) { WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["ko3iko:1"].Identity) }, global::Musoq.Schema.SourceArguments.Empty);
                var ko3ikoRows = __musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Evaluator.Tests.Schema.Basic.BasicEntity>(ko3ikoRowsSource.Chunks, __musoqProgressContext, "ko3iko:1") : ko3ikoRowsSource.Chunks;
                var groupsToFinalize = new List<ResultAggregateGroup>();
                ResultAggregateGroup group = new ResultAggregateGroup();
                groupsToFinalize.Add(group);
                if (!global::Musoq.Runtime.PartitionedAggregate<Musoq.Evaluator.Tests.Schema.Basic.BasicEntity, int, ResultAggregateGroup>.TryRun(ko3ikoRowsSource, ko3ikoRows, __musoqProgressContext, token, "ko3iko:1", 24, false, true, 768L, null, groupsToFinalize, new PartitionOperations0()))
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
                                    if (group == null)
                                    {
                                        group = new ResultAggregateGroup();
                                        groupsToFinalize.Add(group);
                                    }

                                    decimal population = ko3iko.Population;
                                    {
                                        var __agg0Input = (decimal?)population;
                                        if (__agg0Input.HasValue)
                                        {
                                            var __agg0Current = __agg0Input.GetValueOrDefault();
                                            if (!group.__agg0.HasValue || __agg0Current > group.__agg0.Value)
                                            {
                                                group.__agg0.Value = __agg0Current;
                                            }

                                            group.__agg0.HasValue = true;
                                        }
                                    }

                                    decimal population1 = ko3iko.Population;
                                    {
                                        var __agg1Input = (decimal?)population1;
                                        if (__agg1Input.HasValue)
                                        {
                                            var __agg1Current = __agg1Input.GetValueOrDefault();
                                            if (!group.__agg1.HasValue || __agg1Current < group.__agg1.Value)
                                            {
                                                group.__agg1.Value = __agg1Current;
                                            }

                                            group.__agg1.HasValue = true;
                                        }
                                    }

                                    decimal population2 = ko3iko.Population;
                                    {
                                        var __agg2Input = (decimal?)population2;
                                        if (__agg2Input.HasValue)
                                        {
                                            var __agg2Current = __agg2Input.GetValueOrDefault();
                                            group.__agg2.Value = group.__agg2.HasValue ? checked(group.__agg2.Value + __agg2Current) : __agg2Current;
                                            group.__agg2.HasValue = true;
                                        }
                                    }

                                    string name = ko3iko.Name;
                                    if ((string)name != null)
                                    {
                                        group.__agg3.Count = checked(group.__agg3.Count + 1L);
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
                                    if (group == null)
                                    {
                                        group = new ResultAggregateGroup();
                                        groupsToFinalize.Add(group);
                                    }

                                    decimal population = ko3iko.Population;
                                    {
                                        var __agg0Input = (decimal?)population;
                                        if (__agg0Input.HasValue)
                                        {
                                            var __agg0Current = __agg0Input.GetValueOrDefault();
                                            if (!group.__agg0.HasValue || __agg0Current > group.__agg0.Value)
                                            {
                                                group.__agg0.Value = __agg0Current;
                                            }

                                            group.__agg0.HasValue = true;
                                        }
                                    }

                                    decimal population1 = ko3iko.Population;
                                    {
                                        var __agg1Input = (decimal?)population1;
                                        if (__agg1Input.HasValue)
                                        {
                                            var __agg1Current = __agg1Input.GetValueOrDefault();
                                            if (!group.__agg1.HasValue || __agg1Current < group.__agg1.Value)
                                            {
                                                group.__agg1.Value = __agg1Current;
                                            }

                                            group.__agg1.HasValue = true;
                                        }
                                    }

                                    decimal population2 = ko3iko.Population;
                                    {
                                        var __agg2Input = (decimal?)population2;
                                        if (__agg2Input.HasValue)
                                        {
                                            var __agg2Current = __agg2Input.GetValueOrDefault();
                                            group.__agg2.Value = group.__agg2.HasValue ? checked(group.__agg2.Value + __agg2Current) : __agg2Current;
                                            group.__agg2.HasValue = true;
                                        }
                                    }

                                    string name = ko3iko.Name;
                                    if ((string)name != null)
                                    {
                                        group.__agg3.Count = checked(group.__agg3.Count + 1L);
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
                            if (group == null)
                            {
                                group = new ResultAggregateGroup();
                                groupsToFinalize.Add(group);
                            }

                            decimal population = ko3iko.Population;
                            {
                                var __agg0Input = (decimal?)population;
                                if (__agg0Input.HasValue)
                                {
                                    var __agg0Current = __agg0Input.GetValueOrDefault();
                                    if (!group.__agg0.HasValue || __agg0Current > group.__agg0.Value)
                                    {
                                        group.__agg0.Value = __agg0Current;
                                    }

                                    group.__agg0.HasValue = true;
                                }
                            }

                            decimal population1 = ko3iko.Population;
                            {
                                var __agg1Input = (decimal?)population1;
                                if (__agg1Input.HasValue)
                                {
                                    var __agg1Current = __agg1Input.GetValueOrDefault();
                                    if (!group.__agg1.HasValue || __agg1Current < group.__agg1.Value)
                                    {
                                        group.__agg1.Value = __agg1Current;
                                    }

                                    group.__agg1.HasValue = true;
                                }
                            }

                            decimal population2 = ko3iko.Population;
                            {
                                var __agg2Input = (decimal?)population2;
                                if (__agg2Input.HasValue)
                                {
                                    var __agg2Current = __agg2Input.GetValueOrDefault();
                                    group.__agg2.Value = group.__agg2.HasValue ? checked(group.__agg2.Value + __agg2Current) : __agg2Current;
                                    group.__agg2.HasValue = true;
                                }
                            }

                            string name = ko3iko.Name;
                            if ((string)name != null)
                            {
                                group.__agg3.Count = checked(group.__agg3.Count + 1L);
                            }
                        }
                    }
                }

                OnPhaseChanged("compiled", QueryPhase.Select);
                foreach (var finalGroup in groupsToFinalize)
                {
                    token.ThrowIfCancellationRequested();
                    yield return new ResultRow0(finalGroup.__agg3.Count, finalGroup.__agg2.HasValue ? (decimal?)finalGroup.__agg2.Value : null, finalGroup.__agg1.HasValue ? (decimal?)finalGroup.__agg1.Value : null, finalGroup.__agg0.HasValue ? (decimal?)finalGroup.__agg0.Value : null);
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

        private readonly struct PartitionOperations0 : global::Musoq.Runtime.IPartitionedAggregateOperations<Musoq.Evaluator.Tests.Schema.Basic.BasicEntity, int, ResultAggregateGroup>
        {
            public int ReadKey(scoped in Musoq.Evaluator.Tests.Schema.Basic.BasicEntity ko3iko) => 0;
            public ResultAggregateGroup Create(int __key) => new ResultAggregateGroup();
            public bool Accumulate(scoped in Musoq.Evaluator.Tests.Schema.Basic.BasicEntity ko3iko, ResultAggregateGroup group, ref global::Musoq.Runtime.DecimalAggregationBounds __bounds)
            {
                decimal population = ko3iko.Population;
                {
                    var __agg0Input = (decimal?)population;
                    if (__agg0Input.HasValue)
                    {
                        var __agg0Current = __agg0Input.GetValueOrDefault();
                        if (!group.__agg0.HasValue || __agg0Current > group.__agg0.Value)
                        {
                            group.__agg0.Value = __agg0Current;
                        }

                        group.__agg0.HasValue = true;
                    }
                }

                decimal population1 = ko3iko.Population;
                {
                    var __agg1Input = (decimal?)population1;
                    if (__agg1Input.HasValue)
                    {
                        var __agg1Current = __agg1Input.GetValueOrDefault();
                        if (!group.__agg1.HasValue || __agg1Current < group.__agg1.Value)
                        {
                            group.__agg1.Value = __agg1Current;
                        }

                        group.__agg1.HasValue = true;
                    }
                }

                decimal population2 = ko3iko.Population;
                if (!__bounds.TryInclude(population2))
                    return false;
                {
                    var __agg2Input = (decimal?)population2;
                    if (__agg2Input.HasValue)
                    {
                        var __agg2Current = __agg2Input.GetValueOrDefault();
                        group.__agg2.Value = group.__agg2.HasValue ? checked(group.__agg2.Value + __agg2Current) : __agg2Current;
                        group.__agg2.HasValue = true;
                    }
                }

                string name = ko3iko.Name;
                if ((string)name != null)
                {
                    group.__agg3.Count = checked(group.__agg3.Count + 1L);
                }

                return true;
            }

            public void Merge(ResultAggregateGroup __target, ResultAggregateGroup __partial) => __target.MergeFrom(__partial);
        }

        private sealed class ResultAggregateGroup
        {
            public Musoq.Plugins.MaxAggregateKernel<decimal>.State __agg0;
            public Musoq.Plugins.MinAggregateKernel<decimal>.State __agg1;
            public Musoq.Plugins.SumAggregateKernel<decimal>.State __agg2;
            public Musoq.Plugins.CountReferenceAggregateKernel<string>.State __agg3;
            public ResultAggregateGroup()
            {
                Musoq.Plugins.MaxAggregateKernel<decimal>.Reset(ref this.__agg0);
                Musoq.Plugins.MinAggregateKernel<decimal>.Reset(ref this.__agg1);
                Musoq.Plugins.SumAggregateKernel<decimal>.Reset(ref this.__agg2);
                Musoq.Plugins.CountReferenceAggregateKernel<string>.Reset(ref this.__agg3);
            }

            public void MergeFrom(ResultAggregateGroup source)
            {
                Musoq.Plugins.MaxAggregateKernel<decimal>.Merge(ref this.__agg0, in source.__agg0);
                Musoq.Plugins.MinAggregateKernel<decimal>.Merge(ref this.__agg1, in source.__agg1);
                Musoq.Plugins.SumAggregateKernel<decimal>.Merge(ref this.__agg2, in source.__agg2);
                Musoq.Plugins.CountReferenceAggregateKernel<string>.Merge(ref this.__agg3, in source.__agg3);
            }
        }

        private sealed class ResultRow0 : Row
        {
            public ResultRow0(long __value0, decimal? __value1, decimal? __value2, decimal? __value3)
            {
                Count_Name_ = __value0;
                Sum_Population_ = __value1;
                Min_Population_ = __value2;
                Max_Population_ = __value3;
            }

            public override int Count => 4;
            public long Count_Name_ { get; }
            public decimal? Max_Population_ { get; }
            public decimal? Min_Population_ { get; }
            public decimal? Sum_Population_ { get; }

            public override T GetValue<T>(int columnIndex) => columnIndex switch
            {
                0 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, long>(this.Count_Name_),
                1 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, decimal?>(this.Sum_Population_),
                2 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, decimal?>(this.Min_Population_),
                3 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, decimal?>(this.Max_Population_),
                _ => throw new ArgumentOutOfRangeException(nameof(columnIndex))
            };
            public override void VisitColumns<TVisitor>(ref TVisitor visitor)
            {
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(0, this.Count_Name_, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(1, this.Sum_Population_, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(2, this.Min_Population_, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(3, this.Max_Population_, ref visitor);
            }
        }
    }
}
