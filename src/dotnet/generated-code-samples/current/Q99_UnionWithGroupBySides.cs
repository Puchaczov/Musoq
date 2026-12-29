// === Parsed Query ===
/*
select City, Sum(Population) from #A.Entities() group by City union (City) select City, Sum(Population) from #A.Entities() group by City
*/

// === Logical Plan ===
/*
SetOp [Union]
  MultiStatement
    Project [ko3iko.City as ko3iko.City, AggRef(ko3iko.Sum(ko3iko.Population)) as ko3iko.Sum(ko3iko.Population)]
      Aggregate [keys: City] [aggs: Sum(Population)]
        SchemaScan [#A.Entities() as ko3iko]
    Project [ko3iko.City as City, ko3iko.Sum(ko3iko.Population) as Sum(Population)]
      CteRef [ko3ikoScore as ko3ikoScore]
  MultiStatement
    Project [vo04qt.City as vo04qt.City, AggRef(vo04qt.Sum(vo04qt.Population)) as vo04qt.Sum(vo04qt.Population)]
      Aggregate [keys: City] [aggs: Sum(Population)]
        SchemaScan [#A.Entities() as vo04qt]
    Project [vo04qt.City as City, vo04qt.Sum(vo04qt.Population) as Sum(Population)]
      CteRef [vo04qtScore as vo04qtScore]
*/

// === Physical Plan ===
/*
PhysicalSetOp [Union]
  PhysicalMultiStatement
    PhysicalProject [ko3iko.City as ko3iko.City, AggRef(ko3iko.Sum(ko3iko.Population)) as ko3iko.Sum(ko3iko.Population)]
      PhysicalSingleKeyAggregate [key: City (String)] [aggs: Sum(Population)]
        PhysicalSchemaScan [#A.Entities() as ko3iko]
    PhysicalProject [ko3iko.City as City, ko3iko.Sum(ko3iko.Population) as Sum(Population)]
      PhysicalCteRef [ko3ikoScore as ko3ikoScore]
  PhysicalMultiStatement
    PhysicalProject [vo04qt.City as vo04qt.City, AggRef(vo04qt.Sum(vo04qt.Population)) as vo04qt.Sum(vo04qt.Population)]
      PhysicalSingleKeyAggregate [key: City (String)] [aggs: Sum(Population)]
        PhysicalSchemaScan [#A.Entities() as vo04qt]
    PhysicalProject [vo04qt.City as City, vo04qt.Sum(vo04qt.Population) as Sum(Population)]
      PhysicalCteRef [vo04qtScore as vo04qtScore]
*/

// === Execution Plan ===
/*
ExecutionPlan [compiled]
  Shapes
    SourceEntity [ko3iko: BasicEntity]
      City: string <- property City
      Population: decimal <- property Population
    AggregateGroup [LeftAggregateGroup; keys: 1; typed aggs: 1]
    Generated [LeftRow0]
      City: string <- field City
      Sum(Population): decimal? <- field Sum_Population_
    SourceEntity [vo04qt: BasicEntity]
      City: string <- property City
      Population: decimal <- property Population
    AggregateGroup [RightAggregateGroup; keys: 1; typed aggs: 1]
    Generated [RightRow0]
      City: string <- field City
      Sum(Population): decimal? <- field Sum_Population_

  Body
    PhaseBoundary [Begin]
    PhaseBoundary [Begin:left]
    PhaseBoundary [From:left]
    PhaseBoundary [From]
    SourceScan [ko3iko: BasicEntity] -> left_ko3ikoRows
    CreateRowBuffer [left: List<LeftRow0>]
    PhaseBoundary [GroupBy:left]
    PhaseBoundary [GroupBy]
    CreateSingleKeyAggregateContext [leftGroups: string -> LeftAggregateGroup]
    PhaseBoundary [Select]
    PartitionedAggregate [ordered, provider False, maxDegree 24]
    ReusablePartialGroups
    ChunkedForEach [ko3iko in left_ko3ikoRows]
      GetOrAddSingleKeyAggregateGroup [leftGroup = leftGroups[ko3iko.City] by City; typed: LeftAggregateGroup]
      Let [population: decimal = ko3iko.Population]
      TypedAggregateSet [Set(leftGroup.__agg0, population)]
    EnsureRowBufferCapacity [left <- leftGroupsToFinalize.Count]
    PhaseBoundary [Select:left]
    ForEach [leftFinalGroup in leftGroupsToFinalize]
      AppendRowBuffer [left <- LeftRow0(City: leftFinalGroup.City, Sum(Population): ko3iko.Sum(ko3iko.Population))]
    PhaseBoundary [End:left]
    PhaseBoundary [Begin:right]
    PhaseBoundary [From:right]
    SourceScan [vo04qt: BasicEntity] -> right_vo04qtRows
    CreateRowBuffer [right: List<RightRow0>]
    PhaseBoundary [GroupBy:right]
    CreateSingleKeyAggregateContext [rightGroups: string -> RightAggregateGroup]
    PartitionedAggregate [ordered, provider False, maxDegree 24]
    ReusablePartialGroups
    ChunkedForEach [vo04qt in right_vo04qtRows]
      GetOrAddSingleKeyAggregateGroup [rightGroup = rightGroups[vo04qt.City] by City; typed: RightAggregateGroup]
      Let [population: decimal = vo04qt.Population]
      TypedAggregateSet [Set(rightGroup.__agg0, population)]
    EnsureRowBufferCapacity [right <- rightGroupsToFinalize.Count]
    PhaseBoundary [Select:right]
    ForEach [rightFinalGroup in rightGroupsToFinalize]
      AppendRowBuffer [right <- RightRow0(City: rightFinalGroup.City, Sum(Population): vo04qt.Sum(vo04qt.Population))]
    PhaseBoundary [End:right]
    SetOperation [result = left Union right, HashSet]
    CompleteResult [result: LeftRow0 <- LeftShape0]
*/

// === Generated C# ===

// === SyntaxTree:  ===
namespace GeneratedSample_Q99_UnionWithGroupBySides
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
        private static readonly Column[] __columns_compiled_left_1 = new Column[]
        {
            new Column("City", typeof(string), 0),
            new Column("Sum(Population)", typeof(decimal?), 1)
        };
        private static readonly IReadOnlyCollection<ISchemaColumn> __schemaColumns_compiled_ko3iko_0 = Array.AsReadOnly(new ISchemaColumn[] { new Column("City", typeof(string), 0), new Column("Population", typeof(decimal), 1) });
        public ILogger Logger { get; set; }
        public IReadOnlyList<ScriptParameterContract> ParameterContracts { get; } = Array.Empty<ScriptParameterContract>();
        public IReadOnlyList<ScriptParameterDefinition> ParameterDefinitions { get; } = Array.Empty<ScriptParameterDefinition>();
        public ISchemaProvider Provider { get; set; }
        public ResultColumns ResultColumns { get; } = new ResultColumns(__columns_compiled_left_1);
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

        private IEnumerable<LeftRow0> ComputeRows_compiled_0(QueryRunContext queryContext)
        {
            foreach (var __musoqShapeRow in ComputeShapeRows_compiled_0(queryContext))
            {
                yield return new LeftRow0(__musoqShapeRow.City, __musoqShapeRow.Sum_Population_);
            }
        }

        private IEnumerable<LeftShape0> ComputeShapeRows_compiled_0(QueryRunContext queryContext)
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
                OnPhaseChanged("compiled:left", QueryPhase.Begin);
                OnPhaseChanged("compiled:left", QueryPhase.From);
                OnPhaseChanged("compiled", QueryPhase.From);
                var __left_ko3ikoSchema = provider.GetSchema("#A");
                var left_ko3ikoRowsSource = SourceInvocation<Musoq.Evaluator.Tests.Schema.Basic.BasicEntity>.Open(__left_ko3ikoSchema, "Entities", new SourceExecutionContext("ko3iko:1", sourceExecutionPlans["ko3iko:1"], token, __schemaColumns_compiled_ko3iko_0, sourceRuntimeSettingsBySourceContextId["ko3iko:1"], logger, OnDataSourceProgress) { WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["ko3iko:1"].Identity) }, global::Musoq.Schema.SourceArguments.Empty);
                var left_ko3ikoRows = __musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Evaluator.Tests.Schema.Basic.BasicEntity>(left_ko3ikoRowsSource.Chunks, __musoqProgressContext, "ko3iko:1") : left_ko3ikoRowsSource.Chunks;
                var left = new List<LeftRow0>();
                OnPhaseChanged("compiled:left", QueryPhase.GroupBy);
                OnPhaseChanged("compiled", QueryPhase.GroupBy);
                var leftGroupsToFinalize = new List<AggregateGroup0>();
                var leftGroups = new Dictionary<string, AggregateGroup0>();
                AggregateGroup0 leftNullGroup = null;
                OnPhaseChanged("compiled", QueryPhase.Select);
                if (!global::Musoq.Runtime.PartitionedAggregate<Musoq.Evaluator.Tests.Schema.Basic.BasicEntity, string, AggregateGroup0>.TryRun(left_ko3ikoRowsSource, left_ko3ikoRows, __musoqProgressContext, token, "ko3iko:1", 24, false, false, 832L, static __key => 2L * (__key?.Length ?? 0), leftGroupsToFinalize, new PartitionOperations0()))
                {
                    foreach (var ko3ikoChunk in left_ko3ikoRows)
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
                                    string groupKey = ko3iko.City;
                                    AggregateGroup0 leftGroup = null;
                                    if (groupKey != null)
                                    {
                                        ref var leftGroupRef = ref System.Runtime.InteropServices.CollectionsMarshal.GetValueRefOrAddDefault(leftGroups, groupKey, out var leftGroupExists);
                                        if (!leftGroupExists)
                                        {
                                            leftGroupRef = new AggregateGroup0(groupKey);
                                            leftGroupsToFinalize.Add(leftGroupRef);
                                        }

                                        leftGroup = leftGroupRef;
                                    }
                                    else
                                    {
                                        if (leftNullGroup == null)
                                        {
                                            leftNullGroup = new AggregateGroup0(null);
                                            leftGroupsToFinalize.Add(leftNullGroup);
                                        }

                                        leftGroup = leftNullGroup;
                                    }

                                    decimal population = ko3iko.Population;
                                    {
                                        var __agg0Input = (decimal?)population;
                                        if (__agg0Input.HasValue)
                                        {
                                            var __agg0Current = __agg0Input.GetValueOrDefault();
                                            leftGroup.__agg0.Value = leftGroup.__agg0.HasValue ? checked(leftGroup.__agg0.Value + __agg0Current) : __agg0Current;
                                            leftGroup.__agg0.HasValue = true;
                                        }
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
                                    string groupKey = ko3iko.City;
                                    AggregateGroup0 leftGroup = null;
                                    if (groupKey != null)
                                    {
                                        ref var leftGroupRef = ref System.Runtime.InteropServices.CollectionsMarshal.GetValueRefOrAddDefault(leftGroups, groupKey, out var leftGroupExists);
                                        if (!leftGroupExists)
                                        {
                                            leftGroupRef = new AggregateGroup0(groupKey);
                                            leftGroupsToFinalize.Add(leftGroupRef);
                                        }

                                        leftGroup = leftGroupRef;
                                    }
                                    else
                                    {
                                        if (leftNullGroup == null)
                                        {
                                            leftNullGroup = new AggregateGroup0(null);
                                            leftGroupsToFinalize.Add(leftNullGroup);
                                        }

                                        leftGroup = leftNullGroup;
                                    }

                                    decimal population = ko3iko.Population;
                                    {
                                        var __agg0Input = (decimal?)population;
                                        if (__agg0Input.HasValue)
                                        {
                                            var __agg0Current = __agg0Input.GetValueOrDefault();
                                            leftGroup.__agg0.Value = leftGroup.__agg0.HasValue ? checked(leftGroup.__agg0.Value + __agg0Current) : __agg0Current;
                                            leftGroup.__agg0.HasValue = true;
                                        }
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
                            string groupKey = ko3iko.City;
                            AggregateGroup0 leftGroup = null;
                            if (groupKey != null)
                            {
                                ref var leftGroupRef = ref System.Runtime.InteropServices.CollectionsMarshal.GetValueRefOrAddDefault(leftGroups, groupKey, out var leftGroupExists);
                                if (!leftGroupExists)
                                {
                                    leftGroupRef = new AggregateGroup0(groupKey);
                                    leftGroupsToFinalize.Add(leftGroupRef);
                                }

                                leftGroup = leftGroupRef;
                            }
                            else
                            {
                                if (leftNullGroup == null)
                                {
                                    leftNullGroup = new AggregateGroup0(null);
                                    leftGroupsToFinalize.Add(leftNullGroup);
                                }

                                leftGroup = leftNullGroup;
                            }

                            decimal population = ko3iko.Population;
                            {
                                var __agg0Input = (decimal?)population;
                                if (__agg0Input.HasValue)
                                {
                                    var __agg0Current = __agg0Input.GetValueOrDefault();
                                    leftGroup.__agg0.Value = leftGroup.__agg0.HasValue ? checked(leftGroup.__agg0.Value + __agg0Current) : __agg0Current;
                                    leftGroup.__agg0.HasValue = true;
                                }
                            }
                        }
                    }
                }

                left.EnsureCapacity(leftGroupsToFinalize.Count);
                OnPhaseChanged("compiled:left", QueryPhase.Select);
                foreach (var leftFinalGroup in leftGroupsToFinalize)
                {
                    token.ThrowIfCancellationRequested();
                    left.Add(new LeftRow0(leftFinalGroup.__key0, leftFinalGroup.__agg0.HasValue ? (decimal?)leftFinalGroup.__agg0.Value : null));
                }

                OnPhaseChanged("compiled:left", QueryPhase.End);
                OnPhaseChanged("compiled:right", QueryPhase.Begin);
                OnPhaseChanged("compiled:right", QueryPhase.From);
                var __right_vo04qtSchema = provider.GetSchema("#A");
                var right_vo04qtRowsSource = SourceInvocation<Musoq.Evaluator.Tests.Schema.Basic.BasicEntity>.Open(__right_vo04qtSchema, "Entities", new SourceExecutionContext("vo04qt:2", sourceExecutionPlans["vo04qt:2"], token, __schemaColumns_compiled_ko3iko_0, sourceRuntimeSettingsBySourceContextId["vo04qt:2"], logger, OnDataSourceProgress) { WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["vo04qt:2"].Identity) }, global::Musoq.Schema.SourceArguments.Empty);
                var right_vo04qtRows = __musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Evaluator.Tests.Schema.Basic.BasicEntity>(right_vo04qtRowsSource.Chunks, __musoqProgressContext, "vo04qt:2") : right_vo04qtRowsSource.Chunks;
                var right = new List<RightRow0>();
                OnPhaseChanged("compiled:right", QueryPhase.GroupBy);
                var rightGroupsToFinalize = new List<AggregateGroup0>();
                var rightGroups = new Dictionary<string, AggregateGroup0>();
                AggregateGroup0 rightNullGroup = null;
                if (!global::Musoq.Runtime.PartitionedAggregate<Musoq.Evaluator.Tests.Schema.Basic.BasicEntity, string, AggregateGroup0>.TryRun(right_vo04qtRowsSource, right_vo04qtRows, __musoqProgressContext, token, "vo04qt:2", 24, false, false, 832L, static __key => 2L * (__key?.Length ?? 0), rightGroupsToFinalize, new PartitionOperations1()))
                {
                    foreach (var vo04qtChunk in right_vo04qtRows)
                    {
                        if (vo04qtChunk is global::Musoq.Schema.DataSources.RowChunk<Musoq.Evaluator.Tests.Schema.Basic.BasicEntity> vo04qtChunkView)
                        {
                            if (vo04qtChunkView.Source is Musoq.Evaluator.Tests.Schema.Basic.BasicEntity[] vo04qtChunkViewArray)
                            {
                                int vo04qtChunkViewOffset = vo04qtChunkView.Offset;
                                for (int vo04qtIndex = 0, vo04qtIndexCount = vo04qtChunkView.Count; vo04qtIndex < vo04qtIndexCount; ++vo04qtIndex)
                                {
                                    if ((vo04qtIndex & 1023) == 0)
                                    {
                                        token.ThrowIfCancellationRequested();
                                    }

                                    var vo04qt = vo04qtChunkViewArray[vo04qtChunkViewOffset + vo04qtIndex];
                                    string groupKey = vo04qt.City;
                                    AggregateGroup0 rightGroup = null;
                                    if (groupKey != null)
                                    {
                                        ref var rightGroupRef = ref System.Runtime.InteropServices.CollectionsMarshal.GetValueRefOrAddDefault(rightGroups, groupKey, out var rightGroupExists);
                                        if (!rightGroupExists)
                                        {
                                            rightGroupRef = new AggregateGroup0(groupKey);
                                            rightGroupsToFinalize.Add(rightGroupRef);
                                        }

                                        rightGroup = rightGroupRef;
                                    }
                                    else
                                    {
                                        if (rightNullGroup == null)
                                        {
                                            rightNullGroup = new AggregateGroup0(null);
                                            rightGroupsToFinalize.Add(rightNullGroup);
                                        }

                                        rightGroup = rightNullGroup;
                                    }

                                    decimal population = vo04qt.Population;
                                    {
                                        var __agg0Input = (decimal?)population;
                                        if (__agg0Input.HasValue)
                                        {
                                            var __agg0Current = __agg0Input.GetValueOrDefault();
                                            rightGroup.__agg0.Value = rightGroup.__agg0.HasValue ? checked(rightGroup.__agg0.Value + __agg0Current) : __agg0Current;
                                            rightGroup.__agg0.HasValue = true;
                                        }
                                    }
                                }

                                continue;
                            }

                            if (vo04qtChunkView.Source is List<Musoq.Evaluator.Tests.Schema.Basic.BasicEntity> vo04qtChunkViewList)
                            {
                                int vo04qtChunkViewOffset = vo04qtChunkView.Offset;
                                for (int vo04qtIndex = 0, vo04qtIndexCount = vo04qtChunkView.Count; vo04qtIndex < vo04qtIndexCount; ++vo04qtIndex)
                                {
                                    if ((vo04qtIndex & 1023) == 0)
                                    {
                                        token.ThrowIfCancellationRequested();
                                    }

                                    var vo04qt = vo04qtChunkViewList[vo04qtChunkViewOffset + vo04qtIndex];
                                    string groupKey = vo04qt.City;
                                    AggregateGroup0 rightGroup = null;
                                    if (groupKey != null)
                                    {
                                        ref var rightGroupRef = ref System.Runtime.InteropServices.CollectionsMarshal.GetValueRefOrAddDefault(rightGroups, groupKey, out var rightGroupExists);
                                        if (!rightGroupExists)
                                        {
                                            rightGroupRef = new AggregateGroup0(groupKey);
                                            rightGroupsToFinalize.Add(rightGroupRef);
                                        }

                                        rightGroup = rightGroupRef;
                                    }
                                    else
                                    {
                                        if (rightNullGroup == null)
                                        {
                                            rightNullGroup = new AggregateGroup0(null);
                                            rightGroupsToFinalize.Add(rightNullGroup);
                                        }

                                        rightGroup = rightNullGroup;
                                    }

                                    decimal population = vo04qt.Population;
                                    {
                                        var __agg0Input = (decimal?)population;
                                        if (__agg0Input.HasValue)
                                        {
                                            var __agg0Current = __agg0Input.GetValueOrDefault();
                                            rightGroup.__agg0.Value = rightGroup.__agg0.HasValue ? checked(rightGroup.__agg0.Value + __agg0Current) : __agg0Current;
                                            rightGroup.__agg0.HasValue = true;
                                        }
                                    }
                                }

                                continue;
                            }
                        }

                        for (int vo04qtIndex = 0, vo04qtIndexCount = vo04qtChunk.Count; vo04qtIndex < vo04qtIndexCount; ++vo04qtIndex)
                        {
                            if ((vo04qtIndex & 1023) == 0)
                            {
                                token.ThrowIfCancellationRequested();
                            }

                            var vo04qt = vo04qtChunk[vo04qtIndex];
                            string groupKey = vo04qt.City;
                            AggregateGroup0 rightGroup = null;
                            if (groupKey != null)
                            {
                                ref var rightGroupRef = ref System.Runtime.InteropServices.CollectionsMarshal.GetValueRefOrAddDefault(rightGroups, groupKey, out var rightGroupExists);
                                if (!rightGroupExists)
                                {
                                    rightGroupRef = new AggregateGroup0(groupKey);
                                    rightGroupsToFinalize.Add(rightGroupRef);
                                }

                                rightGroup = rightGroupRef;
                            }
                            else
                            {
                                if (rightNullGroup == null)
                                {
                                    rightNullGroup = new AggregateGroup0(null);
                                    rightGroupsToFinalize.Add(rightNullGroup);
                                }

                                rightGroup = rightNullGroup;
                            }

                            decimal population = vo04qt.Population;
                            {
                                var __agg0Input = (decimal?)population;
                                if (__agg0Input.HasValue)
                                {
                                    var __agg0Current = __agg0Input.GetValueOrDefault();
                                    rightGroup.__agg0.Value = rightGroup.__agg0.HasValue ? checked(rightGroup.__agg0.Value + __agg0Current) : __agg0Current;
                                    rightGroup.__agg0.HasValue = true;
                                }
                            }
                        }
                    }
                }

                right.EnsureCapacity(rightGroupsToFinalize.Count);
                OnPhaseChanged("compiled:right", QueryPhase.Select);
                foreach (var rightFinalGroup in rightGroupsToFinalize)
                {
                    token.ThrowIfCancellationRequested();
                    right.Add(new RightRow0(rightFinalGroup.__key0, rightFinalGroup.__agg0.HasValue ? (decimal?)rightFinalGroup.__agg0.Value : null));
                }

                OnPhaseChanged("compiled:right", QueryPhase.End);
                var resultKeys = new HashSet<string>(left.Count + right.Count);
                foreach (var resultLeftRow in left)
                {
                    if (resultKeys.Add((string)resultLeftRow.City))
                    {
                        yield return new LeftShape0((string)resultLeftRow.City, (decimal?)resultLeftRow.Sum_Population_);
                    }
                }

                foreach (var resultRightRow in right)
                {
                    if (resultKeys.Add((string)resultRightRow.City))
                    {
                        yield return new LeftShape0((string)resultRightRow.City, (decimal?)resultRightRow.Sum_Population_);
                    }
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

        private sealed class AggregateGroup0
        {
            public Musoq.Plugins.SumAggregateKernel<decimal>.State __agg0;
            public readonly string __key0;
            public AggregateGroup0(string __key0)
            {
                this.__key0 = __key0;
                Musoq.Plugins.SumAggregateKernel<decimal>.Reset(ref this.__agg0);
            }

            public void MergeFrom(AggregateGroup0 source)
            {
                Musoq.Plugins.SumAggregateKernel<decimal>.Merge(ref this.__agg0, in source.__agg0);
            }
        }

        private sealed class LeftRow0 : Row
        {
            public LeftRow0(string __value0, decimal? __value1)
            {
                City = __value0;
                Sum_Population_ = __value1;
            }

            public string City { get; }
            public override int Count => 2;
            public decimal? Sum_Population_ { get; }

            public override T GetValue<T>(int columnIndex) => columnIndex switch
            {
                0 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, string>(this.City),
                1 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, decimal?>(this.Sum_Population_),
                _ => throw new ArgumentOutOfRangeException(nameof(columnIndex))
            };
            public override void VisitColumns<TVisitor>(ref TVisitor visitor)
            {
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(0, this.City, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(1, this.Sum_Population_, ref visitor);
            }
        }

        private sealed class LeftShape0
        {
            public LeftShape0(string City, decimal? Sum_Population_)
            {
                this.City = City;
                this.Sum_Population_ = Sum_Population_;
            }

            public string City { get; }
            public decimal? Sum_Population_ { get; }
        }

        private readonly struct PartitionOperations0 : global::Musoq.Runtime.IPartitionedAggregateOperations<Musoq.Evaluator.Tests.Schema.Basic.BasicEntity, string, AggregateGroup0>, global::Musoq.Runtime.IReusablePartitionGroups<AggregateGroup0>
        {
            public void ResetPartial(AggregateGroup0 __state)
            {
                Musoq.Plugins.SumAggregateKernel<decimal>.Reset(ref __state.__agg0);
            }

            public string ReadKey(scoped in Musoq.Evaluator.Tests.Schema.Basic.BasicEntity ko3iko) => ko3iko.City;
            public AggregateGroup0 Create(string __key) => new AggregateGroup0(__key);
            public bool Accumulate(scoped in Musoq.Evaluator.Tests.Schema.Basic.BasicEntity ko3iko, AggregateGroup0 leftGroup, ref global::Musoq.Runtime.DecimalAggregationBounds __bounds)
            {
                decimal population = ko3iko.Population;
                if (!__bounds.TryInclude(population))
                    return false;
                {
                    var __agg0Input = (decimal?)population;
                    if (__agg0Input.HasValue)
                    {
                        var __agg0Current = __agg0Input.GetValueOrDefault();
                        leftGroup.__agg0.Value = leftGroup.__agg0.HasValue ? checked(leftGroup.__agg0.Value + __agg0Current) : __agg0Current;
                        leftGroup.__agg0.HasValue = true;
                    }
                }

                return true;
            }

            public void Merge(AggregateGroup0 __target, AggregateGroup0 __partial) => __target.MergeFrom(__partial);
        }

        private readonly struct PartitionOperations1 : global::Musoq.Runtime.IPartitionedAggregateOperations<Musoq.Evaluator.Tests.Schema.Basic.BasicEntity, string, AggregateGroup0>, global::Musoq.Runtime.IReusablePartitionGroups<AggregateGroup0>
        {
            public void ResetPartial(AggregateGroup0 __state)
            {
                Musoq.Plugins.SumAggregateKernel<decimal>.Reset(ref __state.__agg0);
            }

            public string ReadKey(scoped in Musoq.Evaluator.Tests.Schema.Basic.BasicEntity vo04qt) => vo04qt.City;
            public AggregateGroup0 Create(string __key) => new AggregateGroup0(__key);
            public bool Accumulate(scoped in Musoq.Evaluator.Tests.Schema.Basic.BasicEntity vo04qt, AggregateGroup0 rightGroup, ref global::Musoq.Runtime.DecimalAggregationBounds __bounds)
            {
                decimal population = vo04qt.Population;
                if (!__bounds.TryInclude(population))
                    return false;
                {
                    var __agg0Input = (decimal?)population;
                    if (__agg0Input.HasValue)
                    {
                        var __agg0Current = __agg0Input.GetValueOrDefault();
                        rightGroup.__agg0.Value = rightGroup.__agg0.HasValue ? checked(rightGroup.__agg0.Value + __agg0Current) : __agg0Current;
                        rightGroup.__agg0.HasValue = true;
                    }
                }

                return true;
            }

            public void Merge(AggregateGroup0 __target, AggregateGroup0 __partial) => __target.MergeFrom(__partial);
        }

        private sealed class RightRow0 : Row
        {
            public RightRow0(string __value0, decimal? __value1)
            {
                City = __value0;
                Sum_Population_ = __value1;
            }

            public string City { get; }
            public override int Count => 2;
            public decimal? Sum_Population_ { get; }

            public override T GetValue<T>(int columnIndex) => columnIndex switch
            {
                0 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, string>(this.City),
                1 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, decimal?>(this.Sum_Population_),
                _ => throw new ArgumentOutOfRangeException(nameof(columnIndex))
            };
            public override void VisitColumns<TVisitor>(ref TVisitor visitor)
            {
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(0, this.City, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(1, this.Sum_Population_, ref visitor);
            }
        }
    }
}
