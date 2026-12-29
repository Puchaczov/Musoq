// === Parsed Query ===
/*
select Station, Min(Temperature) as Low, Max(Temperature) as High from observations.rows() group by Station order by Station
*/

// === Logical Plan ===
/*
MultiStatement
  Project [ko3iko.Station as ko3iko.Station, AggRef(ko3iko.Max(ko3iko.Temperature)) as ko3iko.Max(ko3iko.Temperature), AggRef(ko3iko.Min(ko3iko.Temperature)) as ko3iko.Min(ko3iko.Temperature)]
    Aggregate [keys: Station] [aggs: Max(Temperature), Min(Temperature)]
      SchemaScan [#observations.rows() as ko3iko]
  Sort [ko3iko.Station]
    Project [ko3iko.Station as Station, ko3iko.Min(ko3iko.Temperature) as Low, ko3iko.Max(ko3iko.Temperature) as High]
      CteRef [ko3ikoScore as ko3ikoScore]
*/

// === Physical Plan ===
/*
PhysicalMultiStatement
  PhysicalProject [ko3iko.Station as ko3iko.Station, AggRef(ko3iko.Max(ko3iko.Temperature)) as ko3iko.Max(ko3iko.Temperature), AggRef(ko3iko.Min(ko3iko.Temperature)) as ko3iko.Min(ko3iko.Temperature)]
    PhysicalSingleKeyAggregate [key: Station (String)] [aggs: Max(Temperature), Min(Temperature)]
      PhysicalSchemaScan [#observations.rows() as ko3iko]
  PhysicalSort [ko3iko.Station]
    PhysicalProject [ko3iko.Station as Station, ko3iko.Min(ko3iko.Temperature) as Low, ko3iko.Max(ko3iko.Temperature) as High]
      PhysicalCteRef [ko3ikoScore as ko3ikoScore]
*/

// === Execution Plan ===
/*
ExecutionPlan [compiled]
  Shapes
    SourceEntity [ko3iko: StationReading<double>]
      Station: string <- property Station
      Temperature: double <- property Temperature
    AggregateGroup [ResultAggregateGroup; keys: 1; typed aggs: 2]
    Generated [ResultRow0]
      Station: string <- field Station
      Low: double? <- field Low
      High: double? <- field High

  Body
    PhaseBoundary [Begin]
    PhaseBoundary [From]
    SourceScan [ko3iko: StationReading<double>] -> ko3ikoRows
    CreateShapeRows [result: ResultShape0 from ResultRow0]
    PhaseBoundary [GroupBy]
    CreateSingleKeyAggregateContext [groups: string -> ResultAggregateGroup]
    PhaseBoundary [Select]
    ChunkedForEach [ko3iko in ko3ikoRows]
      GetOrAddSingleKeyAggregateGroup [group = groups[ko3iko.Station] by Station; typed: ResultAggregateGroup]
      Let [temperature: double = ko3iko.Temperature]
      TypedAggregateSet [Set(group.__agg0, temperature)]
      Let [temperature1: double = ko3iko.Temperature]
      TypedAggregateSet [Set(group.__agg1, temperature1)]
    EnsureShapeCapacity [result <- groupsToFinalize.Count]
    ForEach [finalGroup in groupsToFinalize]
      AppendShape [result <- ResultShape0(Station: finalGroup.Station, Low: ko3iko.Min(ko3iko.Temperature), High: ko3iko.Max(ko3iko.Temperature))]
    SortOwnedBuffer [result by Station ASC, stable sequence __musoqSequence] (adaptive)
    CompleteResult [resultSorted: ResultShape0 from owned buffer result]
*/

// === Generated C# ===

// === SyntaxTree:  ===
namespace Sample_EP_P1_A06_DoubleAllPartitions
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Microsoft.Extensions.Logging;
    using Musoq.Schema;
    using Musoq.Schema.Diagnostics;
    using Musoq.Schema.Optimization;
    using Musoq.Runtime;
    using Musoq.Runtime.Diagnostics;
    using Musoq.Runtime.Tables;
    using Musoq.Runtime.Helpers;
    using Musoq.Schema.DataSources;
    using System.Linq;

    public sealed class CompiledQuery : BaseOperations, IRowRunnable, IQueryProgressSource, IParameterizedRunnable, ITypedParameterizedRunnable, IProfiledRunnable
    {
        private static readonly IReadOnlyCollection<ISchemaColumn> __schemaColumns_compiled_ko3iko_0 = Array.AsReadOnly(new ISchemaColumn[] { new Column("Station", typeof(string), 0), new Column("Temperature", typeof(double), 1) });
        private static readonly Column[] __columns_compiled_result_1 = new Column[]
        {
            new Column("Station", typeof(string), 0),
            new Column("Low", typeof(double?), 1),
            new Column("High", typeof(double?), 2)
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
        public ResultColumns ProfileColumns => ResultColumns;

        public event QueryPhaseEventHandler PhaseChanged;
        public event DataSourceEventHandler DataSourceProgress;
        public event QueryProgressEventHandler QueryProgress;
        public IEnumerable<IReadOnlyRow> Stream(QueryRunContext queryContext)
        {
            return ComputeRows_compiled_0(queryContext);
        }

        public IEnumerable<Row> RunWithProfile(QueryRunContext queryContext, QueryProfileRecorder profileRecorder)
        {
            ArgumentNullException.ThrowIfNull(profileRecorder);
            return ComputeRows_compiled_0_Profiled(queryContext, profileRecorder);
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
                var ko3ikoRowsSource = SourceInvocation<Musoq.Benchmarks.Scenarios.StationReading<double>>.Open(__ko3ikoSchema, "rows", new SourceExecutionContext("ko3iko:1", sourceExecutionPlans["ko3iko:1"], token, __schemaColumns_compiled_ko3iko_0, sourceRuntimeSettingsBySourceContextId["ko3iko:1"], logger, OnDataSourceProgress) { WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["ko3iko:1"].Identity) }, global::Musoq.Schema.SourceArguments.Empty);
                var ko3ikoRows = __musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Benchmarks.Scenarios.StationReading<double>>(ko3ikoRowsSource.Chunks, __musoqProgressContext, "ko3iko:1") : ko3ikoRowsSource.Chunks;
                var result = new List<ResultShape0>();
                OnPhaseChanged("compiled", QueryPhase.GroupBy);
                var groupsToFinalize = new List<ResultAggregateGroup>();
                var groups = new Dictionary<string, ResultAggregateGroup>();
                ResultAggregateGroup nullGroup = null;
                OnPhaseChanged("compiled", QueryPhase.Select);
                foreach (var ko3ikoChunk in ko3ikoRows)
                {
                    if (ko3ikoChunk is global::Musoq.Schema.DataSources.RowChunk<Musoq.Benchmarks.Scenarios.StationReading<double>> ko3ikoChunkView)
                    {
                        if (ko3ikoChunkView.Source is Musoq.Benchmarks.Scenarios.StationReading<double>[] ko3ikoChunkViewArray)
                        {
                            int ko3ikoChunkViewOffset = ko3ikoChunkView.Offset;
                            for (int ko3ikoIndex = 0, ko3ikoIndexCount = ko3ikoChunkView.Count; ko3ikoIndex < ko3ikoIndexCount; ++ko3ikoIndex)
                            {
                                if ((ko3ikoIndex & 1023) == 0)
                                {
                                    token.ThrowIfCancellationRequested();
                                }

                                var ko3iko = ko3ikoChunkViewArray[ko3ikoChunkViewOffset + ko3ikoIndex];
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

                                double temperature = ko3iko.Temperature;
                                {
                                    var __agg0Input = (double?)temperature;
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

                                double temperature1 = ko3iko.Temperature;
                                {
                                    var __agg1Input = (double?)temperature1;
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
                            }

                            continue;
                        }

                        if (ko3ikoChunkView.Source is List<Musoq.Benchmarks.Scenarios.StationReading<double>> ko3ikoChunkViewList)
                        {
                            int ko3ikoChunkViewOffset = ko3ikoChunkView.Offset;
                            for (int ko3ikoIndex = 0, ko3ikoIndexCount = ko3ikoChunkView.Count; ko3ikoIndex < ko3ikoIndexCount; ++ko3ikoIndex)
                            {
                                if ((ko3ikoIndex & 1023) == 0)
                                {
                                    token.ThrowIfCancellationRequested();
                                }

                                var ko3iko = ko3ikoChunkViewList[ko3ikoChunkViewOffset + ko3ikoIndex];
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

                                double temperature = ko3iko.Temperature;
                                {
                                    var __agg0Input = (double?)temperature;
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

                                double temperature1 = ko3iko.Temperature;
                                {
                                    var __agg1Input = (double?)temperature1;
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

                        double temperature = ko3iko.Temperature;
                        {
                            var __agg0Input = (double?)temperature;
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

                        double temperature1 = ko3iko.Temperature;
                        {
                            var __agg1Input = (double?)temperature1;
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
                    }
                }

                result.EnsureCapacity(groupsToFinalize.Count);
                foreach (var finalGroup in groupsToFinalize)
                {
                    token.ThrowIfCancellationRequested();
                    result.Add(new ResultShape0(finalGroup.__key0, (finalGroup.__agg1.HasValue ? (double?)finalGroup.__agg1.Value : null), (finalGroup.__agg0.HasValue ? (double?)finalGroup.__agg0.Value : null)) { __musoqSequence = result.Count });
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

        private IEnumerable<ResultShape0> ComputeShapeRows_compiled_0_Profiled(QueryRunContext queryContext, QueryProfileRecorder profileRecorder)
        {
            var __profileScopeDepth = profileRecorder?.GetCurrentOperatorScopeDepth() ?? 0;
            try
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
                    var __op12Handle = profileRecorder?.GetOperatorHandle("op12", "PhaseBoundary") ?? OperatorProfileHandle.None;
                    var __op13Handle = profileRecorder?.GetOperatorHandle("op13", "PhaseBoundary") ?? OperatorProfileHandle.None;
                    var __op14Handle = profileRecorder?.GetOperatorHandle("op14", "SourceScan") ?? OperatorProfileHandle.None;
                    var __op15Handle = profileRecorder?.GetOperatorHandle("op15", "CreateShapeRows") ?? OperatorProfileHandle.None;
                    var __op16Handle = profileRecorder?.GetOperatorHandle("op16", "PhaseBoundary") ?? OperatorProfileHandle.None;
                    var __op17Handle = profileRecorder?.GetOperatorHandle("op17", "CreateSingleKeyAggregateContext") ?? OperatorProfileHandle.None;
                    var __op18Handle = profileRecorder?.GetOperatorHandle("op18", "PhaseBoundary") ?? OperatorProfileHandle.None;
                    var __op19Handle = profileRecorder?.GetOperatorHandle("op19", "ChunkedForEach") ?? OperatorProfileHandle.None;
                    var __op20Handle = profileRecorder?.GetOperatorHandle("op20", "GetOrAddSingleKeyAggregateGroup") ?? OperatorProfileHandle.None;
                    var __op22Handle = profileRecorder?.GetOperatorHandle("op22", "TypedAggregateSet") ?? OperatorProfileHandle.None;
                    var __op24Handle = profileRecorder?.GetOperatorHandle("op24", "TypedAggregateSet") ?? OperatorProfileHandle.None;
                    var __op25Handle = profileRecorder?.GetOperatorHandle("op25", "EnsureShapeCapacity") ?? OperatorProfileHandle.None;
                    var __op26Handle = profileRecorder?.GetOperatorHandle("op26", "ForEach") ?? OperatorProfileHandle.None;
                    var __op27Handle = profileRecorder?.GetOperatorHandle("op27", "AppendShape") ?? OperatorProfileHandle.None;
                    var __op28Handle = profileRecorder?.GetOperatorHandle("op28", "SortOwnedBuffer") ?? OperatorProfileHandle.None;
                    long __op20InputRows = 0L;
                    long __op20OutputRows = 0L;
                    long __op22OutputRows = 0L;
                    long __op24OutputRows = 0L;
                    long __op27OutputRows = 0L;
                    try
                    {
                        var __op12Scope = profileRecorder?.BeginOperatorValue(__op12Handle) ?? OperatorProfileValueScope.None;
                        OnPhaseChanged("compiled", QueryPhase.Begin);
                        __op12Scope.Dispose();
                        var __op13Scope = profileRecorder?.BeginOperatorValue(__op13Handle) ?? OperatorProfileValueScope.None;
                        OnPhaseChanged("compiled", QueryPhase.From);
                        __op13Scope.Dispose();
                        var __op14Scope = profileRecorder?.BeginOperatorValue(__op14Handle) ?? OperatorProfileValueScope.None;
                        var __ko3ikoSchema = provider.GetSchema("#observations");
                        var ko3ikoRowsProfile = profileRecorder?.CreateSourceRecorder("ko3iko");
                        var ko3ikoRowsSource = SourceInvocation<Musoq.Benchmarks.Scenarios.StationReading<double>>.Open(__ko3ikoSchema, "rows", new SourceExecutionContext("ko3iko:1", sourceExecutionPlans["ko3iko:1"], token, __schemaColumns_compiled_ko3iko_0, sourceRuntimeSettingsBySourceContextId["ko3iko:1"], logger, OnDataSourceProgress, ko3ikoRowsProfile == null ? SourceDiagnostics.None : ko3ikoRowsProfile.CreateDiagnostics()) { WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["ko3iko:1"].Identity) }, global::Musoq.Schema.SourceArguments.Empty);
                        var ko3ikoRows = ko3ikoRowsProfile == null ? __musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Benchmarks.Scenarios.StationReading<double>>(ko3ikoRowsSource.Chunks, __musoqProgressContext, "ko3iko:1") : ko3ikoRowsSource.Chunks : ProfiledChunkedEnumerable<Musoq.Benchmarks.Scenarios.StationReading<double>>.Create(__musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Benchmarks.Scenarios.StationReading<double>>(ko3ikoRowsSource.Chunks, __musoqProgressContext, "ko3iko:1") : ko3ikoRowsSource.Chunks, ko3ikoRowsProfile);
                        __op14Scope.Dispose();
                        var __op15Scope = profileRecorder?.BeginOperatorValue(__op15Handle) ?? OperatorProfileValueScope.None;
                        var result = new List<ResultShape0>();
                        __op15Scope.Dispose();
                        var __op16Scope = profileRecorder?.BeginOperatorValue(__op16Handle) ?? OperatorProfileValueScope.None;
                        OnPhaseChanged("compiled", QueryPhase.GroupBy);
                        __op16Scope.Dispose();
                        var __op17Scope = profileRecorder?.BeginOperatorValue(__op17Handle) ?? OperatorProfileValueScope.None;
                        var groupsToFinalize = new List<ResultAggregateGroup>();
                        var groups = new Dictionary<string, ResultAggregateGroup>();
                        ResultAggregateGroup nullGroup = null;
                        __op17Scope.Dispose();
                        var __op18Scope = profileRecorder?.BeginOperatorValue(__op18Handle) ?? OperatorProfileValueScope.None;
                        OnPhaseChanged("compiled", QueryPhase.Select);
                        __op18Scope.Dispose();
                        long __op19InputRows = 0L;
                        long __op19OutputRows = 0L;
                        var __op19Scope = profileRecorder?.BeginOperatorValue(__op19Handle) ?? OperatorProfileValueScope.None;
                        try
                        {
                            foreach (var ko3ikoChunk in ko3ikoRows)
                            {
                                if (ko3ikoChunk is global::Musoq.Schema.DataSources.RowChunk<Musoq.Benchmarks.Scenarios.StationReading<double>> ko3ikoChunkView)
                                {
                                    if (ko3ikoChunkView.Source is Musoq.Benchmarks.Scenarios.StationReading<double>[] ko3ikoChunkViewArray)
                                    {
                                        int ko3ikoChunkViewOffset = ko3ikoChunkView.Offset;
                                        for (int ko3ikoIndex = 0, ko3ikoIndexCount = ko3ikoChunkView.Count; ko3ikoIndex < ko3ikoIndexCount; ++ko3ikoIndex)
                                        {
                                            if ((ko3ikoIndex & 1023) == 0)
                                            {
                                                token.ThrowIfCancellationRequested();
                                            }

                                            var ko3iko = ko3ikoChunkViewArray[ko3ikoChunkViewOffset + ko3ikoIndex];
                                            __op19InputRows++;
                                            __op19OutputRows++;
                                            __op20InputRows += 1;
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

                                            __op20OutputRows += 1;
                                            double temperature = ko3iko.Temperature;
                                            {
                                                var __agg0Input = (double?)temperature;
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

                                            __op22OutputRows += 1;
                                            double temperature1 = ko3iko.Temperature;
                                            {
                                                var __agg1Input = (double?)temperature1;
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

                                            __op24OutputRows += 1;
                                        }

                                        continue;
                                    }

                                    if (ko3ikoChunkView.Source is List<Musoq.Benchmarks.Scenarios.StationReading<double>> ko3ikoChunkViewList)
                                    {
                                        int ko3ikoChunkViewOffset = ko3ikoChunkView.Offset;
                                        for (int ko3ikoIndex = 0, ko3ikoIndexCount = ko3ikoChunkView.Count; ko3ikoIndex < ko3ikoIndexCount; ++ko3ikoIndex)
                                        {
                                            if ((ko3ikoIndex & 1023) == 0)
                                            {
                                                token.ThrowIfCancellationRequested();
                                            }

                                            var ko3iko = ko3ikoChunkViewList[ko3ikoChunkViewOffset + ko3ikoIndex];
                                            __op19InputRows++;
                                            __op19OutputRows++;
                                            __op20InputRows += 1;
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

                                            __op20OutputRows += 1;
                                            double temperature = ko3iko.Temperature;
                                            {
                                                var __agg0Input = (double?)temperature;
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

                                            __op22OutputRows += 1;
                                            double temperature1 = ko3iko.Temperature;
                                            {
                                                var __agg1Input = (double?)temperature1;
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

                                            __op24OutputRows += 1;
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
                                    __op19InputRows++;
                                    __op19OutputRows++;
                                    __op20InputRows += 1;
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

                                    __op20OutputRows += 1;
                                    double temperature = ko3iko.Temperature;
                                    {
                                        var __agg0Input = (double?)temperature;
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

                                    __op22OutputRows += 1;
                                    double temperature1 = ko3iko.Temperature;
                                    {
                                        var __agg1Input = (double?)temperature1;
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

                                    __op24OutputRows += 1;
                                }
                            }
                        }
                        finally
                        {
                            __op19Scope.AddInputRows(__op19InputRows);
                            __op19Scope.AddOutputRows(__op19OutputRows);
                            __op19Scope.Dispose();
                        }

                        var __op25Scope = profileRecorder?.BeginOperatorValue(__op25Handle) ?? OperatorProfileValueScope.None;
                        try
                        {
                            result.EnsureCapacity(groupsToFinalize.Count);
                        }
                        finally
                        {
                            __op25Scope.Dispose();
                        }

                        long __op26InputRows = 0L;
                        long __op26OutputRows = 0L;
                        var __op26Scope = profileRecorder?.BeginOperatorValue(__op26Handle) ?? OperatorProfileValueScope.None;
                        try
                        {
                            foreach (var finalGroup in groupsToFinalize)
                            {
                                token.ThrowIfCancellationRequested();
                                __op26InputRows++;
                                __op26OutputRows++;
                                result.Add(new ResultShape0(finalGroup.__key0, (finalGroup.__agg1.HasValue ? (double?)finalGroup.__agg1.Value : null), (finalGroup.__agg0.HasValue ? (double?)finalGroup.__agg0.Value : null)) { __musoqSequence = result.Count });
                                __op27OutputRows += 1;
                            }
                        }
                        finally
                        {
                            __op26Scope.AddInputRows(__op26InputRows);
                            __op26Scope.AddOutputRows(__op26OutputRows);
                            __op26Scope.Dispose();
                        }

                        var __op28Scope = profileRecorder?.BeginOperatorValue(__op28Handle) ?? OperatorProfileValueScope.None;
                        __op28Scope.AddInputRows(result.Count);
                        EvaluationHelper.SortRecordsIfUnordered(result, Comparer<ResultShape0>.Create((left, right) =>
                        {
                            var comparison = StringComparer.Ordinal.Compare(left.Station, right.Station);
                            if (comparison != 0)
                                return comparison;
                            return left.__musoqSequence.CompareTo(right.__musoqSequence);
                        }));
                        __op28Scope.AddOutputRows(result.Count);
                        __op28Scope.Dispose();
                        return result;
                    }
                    finally
                    {
                        if (__op20InputRows > 0L)
                            profileRecorder?.AddOperatorInputRows(__op20Handle, __op20InputRows);
                        if (__op20OutputRows > 0L)
                            profileRecorder?.AddOperatorOutputRows(__op20Handle, __op20OutputRows);
                        if (__op22OutputRows > 0L)
                            profileRecorder?.AddOperatorOutputRows(__op22Handle, __op22OutputRows);
                        if (__op24OutputRows > 0L)
                            profileRecorder?.AddOperatorOutputRows(__op24Handle, __op24OutputRows);
                        if (__op27OutputRows > 0L)
                            profileRecorder?.AddOperatorOutputRows(__op27Handle, __op27OutputRows);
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
            catch (Exception __profileException)when (profileRecorder != null && profileRecorder.RecordActiveOperatorException(__profileException, __profileScopeDepth))
            {
                profileRecorder.DisposeActiveOperatorScopes(__profileScopeDepth);
                throw;
            }
        }

        private IEnumerable<ResultShape0> ComputeRows_compiled_0_Profiled(QueryRunContext queryContext, QueryProfileRecorder profileRecorder)
        {
            return ComputeShapeRows_compiled_0_Profiled(queryContext, profileRecorder);
        }

        private IEnumerable<ResultShape0> ComputeRows_compiled_0(QueryRunContext queryContext)
        {
            return ComputeShapeRows_compiled_0(queryContext);
        }

        private sealed class ResultAggregateGroup
        {
            public readonly string __key0;
            public Musoq.Plugins.MaxAggregateKernel<double>.State __agg0;
            public Musoq.Plugins.MinAggregateKernel<double>.State __agg1;
            public ResultAggregateGroup(string __key0)
            {
                this.__key0 = __key0;
                Musoq.Plugins.MaxAggregateKernel<double>.Reset(ref this.__agg0);
                Musoq.Plugins.MinAggregateKernel<double>.Reset(ref this.__agg1);
            }

            public void MergeFrom(ResultAggregateGroup source)
            {
                Musoq.Plugins.MaxAggregateKernel<double>.Merge(ref this.__agg0, in source.__agg0);
                Musoq.Plugins.MinAggregateKernel<double>.Merge(ref this.__agg1, in source.__agg1);
            }
        }

        private sealed class ResultShape0 : Row
        {
            public ResultShape0(string Station, double? Low, double? High)
            {
                this.Station = Station;
                this.Low = Low;
                this.High = High;
            }

            public string Station { get; }
            public double? Low { get; }
            public double? High { get; }
            public override int Count => 3;

            public override void VisitColumns<TVisitor>(ref TVisitor visitor)
            {
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(0, this.Station, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(1, this.Low, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(2, this.High, ref visitor);
            }

            public override T GetValue<T>(int columnIndex) => columnIndex switch
            {
                0 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, string>(this.Station),
                1 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, double?>(this.Low),
                2 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, double?>(this.High),
                _ => throw new ArgumentOutOfRangeException(nameof(columnIndex))};
            public int __musoqSequence { get; init; }
        }
    }
}
