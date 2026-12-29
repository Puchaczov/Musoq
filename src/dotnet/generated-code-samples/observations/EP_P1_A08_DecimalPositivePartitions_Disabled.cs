// === Parsed Query ===
/*
select Station, Min(Temperature) as Low, Avg(Temperature) as MeanValue, Max(Temperature) as High, Count(*) as Samples from observations.rows() where Temperature > 0 group by Station order by Station
*/

// === Logical Plan ===
/*
MultiStatement
  Project [ko3iko.Station as ko3iko.Station, AggRef(ko3iko.Count(*)) as ko3iko.Count(*), AggRef(ko3iko.Max(ko3iko.Temperature)) as ko3iko.Max(ko3iko.Temperature), AggRef(ko3iko.Avg(ko3iko.Temperature)) as ko3iko.Avg(ko3iko.Temperature), AggRef(ko3iko.Min(ko3iko.Temperature)) as ko3iko.Min(ko3iko.Temperature)]
    Aggregate [keys: Station] [aggs: Count(*), Max(Temperature), Avg(Temperature), Min(Temperature)]
      Filter [(ko3iko.Temperature > 0)]
        SchemaScan [#observations.rows() as ko3iko]
  Sort [ko3iko.Station]
    Project [ko3iko.Station as Station, ko3iko.Min(ko3iko.Temperature) as Low, ko3iko.Avg(ko3iko.Temperature) as MeanValue, ko3iko.Max(ko3iko.Temperature) as High, ko3iko.Count(*) as Samples]
      CteRef [ko3ikoScore as ko3ikoScore]
*/

// === Physical Plan ===
/*
PhysicalMultiStatement
  PhysicalProject [ko3iko.Station as ko3iko.Station, AggRef(ko3iko.Count(*)) as ko3iko.Count(*), AggRef(ko3iko.Max(ko3iko.Temperature)) as ko3iko.Max(ko3iko.Temperature), AggRef(ko3iko.Avg(ko3iko.Temperature)) as ko3iko.Avg(ko3iko.Temperature), AggRef(ko3iko.Min(ko3iko.Temperature)) as ko3iko.Min(ko3iko.Temperature)]
    PhysicalSingleKeyAggregate [key: Station (String)] [aggs: Count(*), Max(Temperature), Avg(Temperature), Min(Temperature)]
      PhysicalFilter [(ko3iko.Temperature > 0)]
        PhysicalSchemaScan [#observations.rows() as ko3iko] [candidates: (ko3iko.Temperature > 0)]
  PhysicalSort [ko3iko.Station]
    PhysicalProject [ko3iko.Station as Station, ko3iko.Min(ko3iko.Temperature) as Low, ko3iko.Avg(ko3iko.Temperature) as MeanValue, ko3iko.Max(ko3iko.Temperature) as High, ko3iko.Count(*) as Samples]
      PhysicalCteRef [ko3ikoScore as ko3ikoScore]
*/

// === Execution Plan ===
/*
ExecutionPlan [compiled]
  Shapes
    SourceEntity [ko3iko: StationReading<decimal>]
      Station: string <- property Station
      Temperature: decimal <- property Temperature
    AggregateGroup [ResultAggregateGroup; keys: 1; typed aggs: 4]
    Generated [ResultRow0]
      Station: string <- field Station
      Low: decimal? <- field Low
      MeanValue: decimal? <- field MeanValue
      High: decimal? <- field High
      Samples: long <- field Samples

  Body
    PhaseBoundary [Begin]
    PhaseBoundary [From]
    SourceScan [ko3iko: StationReading<decimal>] -> ko3ikoRows
    CreateShapeRows [result: ResultShape0 from ResultRow0]
    PhaseBoundary [GroupBy]
    CreateSingleKeyAggregateContext [groups: string -> ResultAggregateGroup]
    PhaseBoundary [Where]
    PhaseBoundary [Select]
    ChunkedForEach [ko3iko in ko3ikoRows]
      Let [temperature: decimal = ko3iko.Temperature]
      If [(temperature > 0)]
        GetOrAddSingleKeyAggregateGroup [group = groups[ko3iko.Station] by Station; typed: ResultAggregateGroup]
        TypedAggregateSet [Set(group.__agg0)]
        TypedAggregateSet [Set(group.__agg1, temperature)]
        TypedAggregateSet [Set(group.__agg2, temperature)]
        TypedAggregateSet [Set(group.__agg3, temperature)]
    EnsureShapeCapacity [result <- groupsToFinalize.Count]
    ForEach [finalGroup in groupsToFinalize]
      AppendShape [result <- ResultShape0(Station: finalGroup.Station, Low: ko3iko.Min(ko3iko.Temperature), MeanValue: ko3iko.Avg(ko3iko.Temperature), High: ko3iko.Max(ko3iko.Temperature), Samples: ko3iko.Count(*))]
    SortOwnedBuffer [result by Station ASC, stable sequence __musoqSequence] (adaptive)
    CompleteResult [resultSorted: ResultShape0 from owned buffer result]
*/

// === Generated C# ===

// === SyntaxTree:  ===
namespace Sample_EP_P1_A08_DecimalPositivePartitions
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
        private static readonly IReadOnlyCollection<ISchemaColumn> __schemaColumns_compiled_ko3iko_0 = Array.AsReadOnly(new ISchemaColumn[] { new Column("Station", typeof(string), 0), new Column("Temperature", typeof(decimal), 1) });
        private static readonly Column[] __columns_compiled_result_1 = new Column[]
        {
            new Column("Station", typeof(string), 0),
            new Column("Low", typeof(decimal?), 1),
            new Column("MeanValue", typeof(decimal?), 2),
            new Column("High", typeof(decimal?), 3),
            new Column("Samples", typeof(long), 4)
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
                var __ko3ikoSchema = provider.GetSchema("#observations");
                var ko3ikoRowsSource = SourceInvocation<Musoq.Benchmarks.Scenarios.StationReading<decimal>>.Open(__ko3ikoSchema, "rows", new SourceExecutionContext("ko3iko:1", sourceExecutionPlans["ko3iko:1"], token, __schemaColumns_compiled_ko3iko_0, sourceRuntimeSettingsBySourceContextId["ko3iko:1"], logger, OnDataSourceProgress) { WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["ko3iko:1"].Identity) }, global::Musoq.Schema.SourceArguments.Empty);
                var ko3ikoRows = __musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Benchmarks.Scenarios.StationReading<decimal>>(ko3ikoRowsSource.Chunks, __musoqProgressContext, "ko3iko:1") : ko3ikoRowsSource.Chunks;
                var result = new List<ResultShape0>();
                OnPhaseChanged("compiled", QueryPhase.GroupBy);
                var groupsToFinalize = new List<ResultAggregateGroup>();
                var groups = new Dictionary<string, ResultAggregateGroup>();
                ResultAggregateGroup nullGroup = null;
                OnPhaseChanged("compiled", QueryPhase.Where);
                OnPhaseChanged("compiled", QueryPhase.Select);
                foreach (var ko3ikoChunk in ko3ikoRows)
                {
                    if (ko3ikoChunk is global::Musoq.Schema.DataSources.RowChunk<Musoq.Benchmarks.Scenarios.StationReading<decimal>> ko3ikoChunkView)
                    {
                        if (ko3ikoChunkView.Source is Musoq.Benchmarks.Scenarios.StationReading<decimal>[] ko3ikoChunkViewArray)
                        {
                            int ko3ikoChunkViewOffset = ko3ikoChunkView.Offset;
                            for (int ko3ikoIndex = 0, ko3ikoIndexCount = ko3ikoChunkView.Count; ko3ikoIndex < ko3ikoIndexCount; ++ko3ikoIndex)
                            {
                                if ((ko3ikoIndex & 1023) == 0)
                                {
                                    token.ThrowIfCancellationRequested();
                                }

                                var ko3iko = ko3ikoChunkViewArray[ko3ikoChunkViewOffset + ko3ikoIndex];
                                decimal temperature = ko3iko.Temperature;
                                if ((temperature > 0))
                                {
                                    UpdateGroupsAggregates(groupsToFinalize, groups, ref nullGroup, temperature, ko3iko);
                                }
                            }

                            continue;
                        }

                        if (ko3ikoChunkView.Source is List<Musoq.Benchmarks.Scenarios.StationReading<decimal>> ko3ikoChunkViewList)
                        {
                            int ko3ikoChunkViewOffset = ko3ikoChunkView.Offset;
                            for (int ko3ikoIndex = 0, ko3ikoIndexCount = ko3ikoChunkView.Count; ko3ikoIndex < ko3ikoIndexCount; ++ko3ikoIndex)
                            {
                                if ((ko3ikoIndex & 1023) == 0)
                                {
                                    token.ThrowIfCancellationRequested();
                                }

                                var ko3iko = ko3ikoChunkViewList[ko3ikoChunkViewOffset + ko3ikoIndex];
                                decimal temperature = ko3iko.Temperature;
                                if ((temperature > 0))
                                {
                                    UpdateGroupsAggregates(groupsToFinalize, groups, ref nullGroup, temperature, ko3iko);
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
                        decimal temperature = ko3iko.Temperature;
                        if ((temperature > 0))
                        {
                            UpdateGroupsAggregates(groupsToFinalize, groups, ref nullGroup, temperature, ko3iko);
                        }
                    }
                }

                result.EnsureCapacity(groupsToFinalize.Count);
                foreach (var finalGroup in groupsToFinalize)
                {
                    token.ThrowIfCancellationRequested();
                    result.Add(new ResultShape0(finalGroup.__key0, (finalGroup.__agg3.HasValue ? (decimal?)finalGroup.__agg3.Value : null), (finalGroup.__agg2.HasValue ? (decimal?)finalGroup.__agg2.Sum / decimal.CreateChecked(finalGroup.__agg2.Count) : null), (finalGroup.__agg1.HasValue ? (decimal?)finalGroup.__agg1.Value : null), finalGroup.__agg0.Count) { __musoqSequence = result.Count });
                }

                EvaluationHelper.SortRecordsIfUnordered(result, Comparer<ResultShape0>.Create((left, right) =>
                {
                    var comparison = StringComparer.Ordinal.Compare(left.Station, right.Station);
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

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        private static void UpdateGroupsAggregates(List<ResultAggregateGroup> groupsToFinalize, Dictionary<string, ResultAggregateGroup> groups, ref ResultAggregateGroup nullGroup, decimal temperature, Musoq.Benchmarks.Scenarios.StationReading<decimal> ko3iko)
        {
            string groupKey = ko3iko.Station;
            ResultAggregateGroup group = null;
            if (groupKey != null)
            {
                ref var groupRef = ref System.Runtime.InteropServices.CollectionsMarshal.GetValueRefOrAddDefault(groups, groupKey, out var groupExists);
                if (!groupExists)
                {
                    groupRef = new ResultAggregateGroup(groupKey);
                    groupsToFinalize.Add(groupRef);
                }

                group = groupRef;
            }
            else
            {
                if (nullGroup == null)
                {
                    nullGroup = new ResultAggregateGroup(null);
                    groupsToFinalize.Add(nullGroup);
                }

                group = nullGroup;
            }

            group.__agg0.Count = checked(group.__agg0.Count + 1L);
            {
                var __agg1Input = (decimal?)temperature;
                if (__agg1Input.HasValue)
                {
                    var __agg1Current = __agg1Input.GetValueOrDefault();
                    if (!group.__agg1.HasValue || __agg1Current > group.__agg1.Value)
                    {
                        group.__agg1.Value = __agg1Current;
                    }

                    group.__agg1.HasValue = true;
                    group.__agg2.Sum = group.__agg2.HasValue ? checked(group.__agg2.Sum + __agg1Current) : __agg1Current;
                    group.__agg2.Count = checked(group.__agg2.Count + 1L);
                    group.__agg2.HasValue = true;
                    if (!group.__agg3.HasValue || __agg1Current < group.__agg3.Value)
                    {
                        group.__agg3.Value = __agg1Current;
                    }

                    group.__agg3.HasValue = true;
                }
            }
        }

        private sealed class ResultAggregateGroup
        {
            public readonly string __key0;
            public Musoq.Plugins.CountAllAggregateKernel.State __agg0;
            public Musoq.Plugins.MaxAggregateKernel<decimal>.State __agg1;
            public Musoq.Plugins.AvgAggregateKernel<decimal>.State __agg2;
            public Musoq.Plugins.MinAggregateKernel<decimal>.State __agg3;
            public ResultAggregateGroup(string __key0)
            {
                this.__key0 = __key0;
                Musoq.Plugins.CountAllAggregateKernel.Reset(ref this.__agg0);
                Musoq.Plugins.MaxAggregateKernel<decimal>.Reset(ref this.__agg1);
                Musoq.Plugins.AvgAggregateKernel<decimal>.Reset(ref this.__agg2);
                Musoq.Plugins.MinAggregateKernel<decimal>.Reset(ref this.__agg3);
            }

            public void MergeFrom(ResultAggregateGroup source)
            {
                Musoq.Plugins.CountAllAggregateKernel.Merge(ref this.__agg0, in source.__agg0);
                Musoq.Plugins.MaxAggregateKernel<decimal>.Merge(ref this.__agg1, in source.__agg1);
                Musoq.Plugins.AvgAggregateKernel<decimal>.Merge(ref this.__agg2, in source.__agg2);
                Musoq.Plugins.MinAggregateKernel<decimal>.Merge(ref this.__agg3, in source.__agg3);
            }
        }

        private sealed class ResultShape0 : Row
        {
            public ResultShape0(string Station, decimal? Low, decimal? MeanValue, decimal? High, long Samples)
            {
                this.Station = Station;
                this.Low = Low;
                this.MeanValue = MeanValue;
                this.High = High;
                this.Samples = Samples;
            }

            public string Station { get; }
            public decimal? Low { get; }
            public decimal? MeanValue { get; }
            public decimal? High { get; }
            public long Samples { get; }
            public override int Count => 5;

            public override void VisitColumns<TVisitor>(ref TVisitor visitor)
            {
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(0, this.Station, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(1, this.Low, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(2, this.MeanValue, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(3, this.High, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(4, this.Samples, ref visitor);
            }

            public override T GetValue<T>(int columnIndex) => columnIndex switch
            {
                0 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, string>(this.Station),
                1 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, decimal?>(this.Low),
                2 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, decimal?>(this.MeanValue),
                3 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, decimal?>(this.High),
                4 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, long>(this.Samples),
                _ => throw new ArgumentOutOfRangeException(nameof(columnIndex))};
            public int __musoqSequence { get; init; }
        }
    }
}
