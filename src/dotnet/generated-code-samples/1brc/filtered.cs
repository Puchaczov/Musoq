// === Parsed Query ===
/*
table Shapeweather { City: string, Temperature: decimal };
couple separatedvalues.semicolon with table Shapeweather as Readweather;
select City, min(Temperature) as LowTemp, avg(Temperature) as MeanTemp, max(Temperature) as HighTemp, count(*) as NumObs from Readweather('/cache/datasets/1brc-v1-medium-42-ea8263b1230c44f25e00e9943ecbeee9a622d64e59fbe441a67a9894c725e06f/weather', true, 0) where Temperature > 0 group by City order by City
*/

// === Logical Plan ===
/*
MultiStatement
  Project [ko3iko.City as ko3iko.City, AggRef(ko3iko.count(*)) as ko3iko.count(*), AggRef(ko3iko.max(ko3iko.Temperature)) as ko3iko.max(ko3iko.Temperature), AggRef(ko3iko.avg(ko3iko.Temperature)) as ko3iko.avg(ko3iko.Temperature), AggRef(ko3iko.min(ko3iko.Temperature)) as ko3iko.min(ko3iko.Temperature)]
    Aggregate [keys: City] [aggs: count(*), max(Temperature), avg(Temperature), min(Temperature)]
      Filter [(ko3iko.Temperature > 0)]
        SchemaScan [#separatedvalues.semicolon('/cache/datasets/1brc-v1-medium-42-ea8263b1230c44f25e00e9943ecbeee9a622d64e59fbe441a67a9894c725e06f/weather', TRUE, 0) as ko3iko]
  Sort [ko3iko.City]
    Project [ko3iko.City as City, ko3iko.min(ko3iko.Temperature) as LowTemp, ko3iko.avg(ko3iko.Temperature) as MeanTemp, ko3iko.max(ko3iko.Temperature) as HighTemp, ko3iko.count(*) as NumObs]
      CteRef [ko3ikoScore as ko3ikoScore]
*/

// === Physical Plan ===
/*
PhysicalMultiStatement
  PhysicalProject [ko3iko.City as ko3iko.City, AggRef(ko3iko.count(*)) as ko3iko.count(*), AggRef(ko3iko.max(ko3iko.Temperature)) as ko3iko.max(ko3iko.Temperature), AggRef(ko3iko.avg(ko3iko.Temperature)) as ko3iko.avg(ko3iko.Temperature), AggRef(ko3iko.min(ko3iko.Temperature)) as ko3iko.min(ko3iko.Temperature)]
    PhysicalSingleKeyAggregate [key: City (String)] [aggs: count(*), max(Temperature), avg(Temperature), min(Temperature)]
      PhysicalSchemaScan [#separatedvalues.semicolon('/cache/datasets/1brc-v1-medium-42-ea8263b1230c44f25e00e9943ecbeee9a622d64e59fbe441a67a9894c725e06f/weather', TRUE, 0) as ko3iko] [candidates: (ko3iko.Temperature > 0)] [query-row:ReadonlyStruct;lifetime=ScanLocal;shape=648F1CD84F248CFCB4FF7EF861437F330AE64345CDB2447A0EA15EB913513FB4]
  PhysicalSort [ko3iko.City]
    PhysicalProject [ko3iko.City as City, ko3iko.min(ko3iko.Temperature) as LowTemp, ko3iko.avg(ko3iko.Temperature) as MeanTemp, ko3iko.max(ko3iko.Temperature) as HighTemp, ko3iko.count(*) as NumObs]
      PhysicalCteRef [ko3ikoScore as ko3ikoScore]
    Source [ko3iko:1] ko3iko | offered: (ko3iko.Temperature > 0) | accepted: (ko3iko.Temperature > 0)
*/

// === Planning ===
/*
Planning
  Properties
    Source [ko3iko:1] ko3iko -> ##separatedvalues.semicolon
      required: City, Temperature
      usage: City <- group by (High)
      usage: City <- order by (High)
      usage: City <- projection (High)
      usage: Temperature <- aggregate set argument (High)
      usage: Temperature <- where (High)
      candidates: (ko3iko.Temperature > 0)
      predicate where: ko3iko.Temperature > 0
      predicate reason: Identified 1 source-local predicate candidate(s). (High)
      projection: none
      shape: High (All known source columns are required.)
      interaction shape: ExternallyProvidedType (High) - Source types were provided externally.
      interaction columns: ProjectedColumns [City, Temperature] - Query-row projection is exact with 2 planned column(s).
      interaction predicate: SourcePredicateCandidate - Identified 1 source-local predicate candidate(s).
      interaction source request: orderBy=0, skip=null, take=null - Source plan request is empty.
      interaction arguments: ConstantArguments - Source arguments do not reference source columns.
      source plan requested: columns=[City, Temperature], orderBy=0, skip=null, take=null, predicate=yes
      source capability projection: requested=2, accepted=2, residual=0 -> Accepted
      source capability predicate: requested=yes, accepted=yes, residual=none -> Accepted
      source capability ordering: requested=0, accepted=0, residual=0 -> NotRequested
      source capability slicing: requested=skip=null, take=null, accepted=skip=null, take=null, residual=skip=null, take=null -> NotRequested
      source plan accepted: columns=[City, Temperature], orderBy=0, skip=null, take=null, predicate=yes
      source plan residual: orderBy=0, skip=null, take=null, predicate=none
      source plan cardinality: Unknown, exact=null, lower=null, upper=null, confidence=0, reason=No complete current discovery count.
      source capability cardinality: Unknown confidence=0 usableForHashBuild=no reason=No complete current discovery count.
      source plan diagnostic [DescribeSource]: Info - Separated-values schema resolution mode=Declared; inspectedRows=0; inspectedBytes=196,608; elapsedMs=<omitted>; exactCardinality=False; dialect=separator=59;quote=34;escape=Double;whitespace=Preserve;blank=Skip;comment=;null=;culture=invariant;endings=LfCrLf;record=268435456;buffer=268435456; columns=2.
      source plan diagnostic [TryPlanSource]: Info - Separated-values schema resolution mode=Declared; inspectedRows=0; inspectedBytes=196,608; elapsedMs=<omitted>; exactCardinality=False; dialect=separator=59;quote=34;escape=Double;whitespace=Preserve;blank=Skip;comment=;null=;culture=invariant;endings=LfCrLf;record=268435456;buffer=268435456; columns=2.
    RequiredColumnMappings
      mapping: ko3iko:1 alias: ko3iko required: City, Temperature retained: City, Temperature blocked: none origins: ko3iko.City->City, ko3iko.Temperature->Temperature (High) - Required columns have stable source-output mappings for alias ko3iko.
    RequiredColumnBoundaryFacts
      boundary: aggregate:0 Aggregate required: 6:agg:v2;3:AVG;6:ko3iko;0:;3:all;1:1;35:Musoq.Parser.Nodes.AccessColumnNode;127:System.Nullable`1[[System.Decimal, System.Private.CoreLib, Version=10.0.0.0, Culture=neutral, PublicKeyToken=7cec85d7bea7798e]];6:ko3iko;11:Temperature;0:;9:no-filter;, 6:agg:v2;3:MAX;6:ko3iko;0:;3:all;1:1;35:Musoq.Parser.Nodes.AccessColumnNode;127:System.Nullable`1[[System.Decimal, System.Private.CoreLib, Version=10.0.0.0, Culture=neutral, PublicKeyToken=7cec85d7bea7798e]];6:ko3iko;11:Temperature;0:;9:no-filter;, 6:agg:v2;3:MIN;6:ko3iko;0:;3:all;1:1;35:Musoq.Parser.Nodes.AccessColumnNode;127:System.Nullable`1[[System.Decimal, System.Private.CoreLib, Version=10.0.0.0, Culture=neutral, PublicKeyToken=7cec85d7bea7798e]];6:ko3iko;11:Temperature;0:;9:no-filter;, 6:agg:v2;5:COUNT;6:ko3iko;0:;3:all;1:1;33:Musoq.Parser.Nodes.AllColumnsNode;15:System.Object[];0:;9:no-filter;, City, ko3iko.City retained: ko3iko.City blocked: none origins: ko3iko.City->City (Medium) - Aggregate required-column boundary facts were mapped for runtime-v2 projection planning.
    SourceBoundaries
      none
    SourceBoundaryStrategies
      none
    BoundaryRowShapes
      row-shape: aggregate:0 Aggregate input: ko3iko.City, ko3iko.Temperature after: 6:agg:v2;3:AVG;6:ko3iko;0:;3:all;1:1;35:Musoq.Parser.Nodes.AccessColumnNode;127:System.Nullable`1[[System.Decimal, System.Private.CoreLib, Version=10.0.0.0, Culture=neutral, PublicKeyToken=7cec85d7bea7798e]];6:ko3iko;11:Temperature;0:;9:no-filter;, 6:agg:v2;3:MAX;6:ko3iko;0:;3:all;1:1;35:Musoq.Parser.Nodes.AccessColumnNode;127:System.Nullable`1[[System.Decimal, System.Private.CoreLib, Version=10.0.0.0, Culture=neutral, PublicKeyToken=7cec85d7bea7798e]];6:ko3iko;11:Temperature;0:;9:no-filter;, 6:agg:v2;3:MIN;6:ko3iko;0:;3:all;1:1;35:Musoq.Parser.Nodes.AccessColumnNode;127:System.Nullable`1[[System.Decimal, System.Private.CoreLib, Version=10.0.0.0, Culture=neutral, PublicKeyToken=7cec85d7bea7798e]];6:ko3iko;11:Temperature;0:;9:no-filter;, 6:agg:v2;5:COUNT;6:ko3iko;0:;3:all;1:1;33:Musoq.Parser.Nodes.AllColumnsNode;15:System.Object[];0:;9:no-filter;, City, ko3iko.City semantic: 6:agg:v2;3:AVG;6:ko3iko;0:;3:all;1:1;35:Musoq.Parser.Nodes.AccessColumnNode;127:System.Nullable`1[[System.Decimal, System.Private.CoreLib, Version=10.0.0.0, Culture=neutral, PublicKeyToken=7cec85d7bea7798e]];6:ko3iko;11:Temperature;0:;9:no-filter;, 6:agg:v2;3:MAX;6:ko3iko;0:;3:all;1:1;35:Musoq.Parser.Nodes.AccessColumnNode;127:System.Nullable`1[[System.Decimal, System.Private.CoreLib, Version=10.0.0.0, Culture=neutral, PublicKeyToken=7cec85d7bea7798e]];6:ko3iko;11:Temperature;0:;9:no-filter;, 6:agg:v2;3:MIN;6:ko3iko;0:;3:all;1:1;35:Musoq.Parser.Nodes.AccessColumnNode;127:System.Nullable`1[[System.Decimal, System.Private.CoreLib, Version=10.0.0.0, Culture=neutral, PublicKeyToken=7cec85d7bea7798e]];6:ko3iko;11:Temperature;0:;9:no-filter;, 6:agg:v2;5:COUNT;6:ko3iko;0:;3:all;1:1;33:Musoq.Parser.Nodes.AllColumnsNode;15:System.Object[];0:;9:no-filter;, City, ko3iko.City retained: ko3iko.City boundary-only: ko3iko.Temperature candidates: ko3iko.Temperature blocked: none droppable-later: ko3iko.Temperature (Medium) - Aggregate boundary separates input columns from aggregate output columns; no physical pruning was applied.
      row-shape: sort:0 Sort input: City, HighTemp, LowTemp, MeanTemp, NumObs after: City, HighTemp, LowTemp, MeanTemp, NumObs semantic: City, HighTemp, LowTemp, MeanTemp, NumObs retained: City, HighTemp, LowTemp, MeanTemp, NumObs boundary-only: none candidates: none blocked: none droppable-later: none (Low) - Sort boundary uses ordering columns but keeps the current row shape unchanged; no physical pruning was applied.
    RowWidthPruning
      pruning: aggregate:0 Aggregate -> Applied candidates: ko3iko.Temperature pruned: ko3iko.Temperature retained: 6:agg:v2;3:AVG;6:ko3iko;0:;3:all;1:1;35:Musoq.Parser.Nodes.AccessColumnNode;127:System.Nullable`1[[System.Decimal, System.Private.CoreLib, Version=10.0.0.0, Culture=neutral, PublicKeyToken=7cec85d7bea7798e]];6:ko3iko;11:Temperature;0:;9:no-filter;, 6:agg:v2;3:MAX;6:ko3iko;0:;3:all;1:1;35:Musoq.Parser.Nodes.AccessColumnNode;127:System.Nullable`1[[System.Decimal, System.Private.CoreLib, Version=10.0.0.0, Culture=neutral, PublicKeyToken=7cec85d7bea7798e]];6:ko3iko;11:Temperature;0:;9:no-filter;, 6:agg:v2;3:MIN;6:ko3iko;0:;3:all;1:1;35:Musoq.Parser.Nodes.AccessColumnNode;127:System.Nullable`1[[System.Decimal, System.Private.CoreLib, Version=10.0.0.0, Culture=neutral, PublicKeyToken=7cec85d7bea7798e]];6:ko3iko;11:Temperature;0:;9:no-filter;, 6:agg:v2;5:COUNT;6:ko3iko;0:;3:all;1:1;33:Musoq.Parser.Nodes.AllColumnsNode;15:System.Object[];0:;9:no-filter;, City, ko3iko.City (Medium) - Aggregate row-width pruning drops aggregate input-only columns after finalization.
    CardinalityFacts
      none
    PredicatePlacements
      placement: Where -> SourcePushdown (High) aliases: ko3iko predicate: (ko3iko.Temperature > 0) facts: owners=ko3iko.Temperature group=Where:conjunct:0:ko3iko deterministic=yes nulls=NullSensitive blocked=none - Predicate is source-local and has a planner-owned source pushdown plan.
    PredicateMovements
      none
    Source [ko3iko:1] ko3iko | offered: (ko3iko.Temperature > 0) | accepted: (ko3iko.Temperature > 0)
  Decisions
    AggregateStrategy [AggregateStrategySelection] aggregate -> SingleKey (High): One resolved group key exists.
    BoundaryRowShape [BoundaryRowShapePlan] aggregate:0 -> PhysicalRewriteCandidate (Medium): Aggregate boundary separates input columns from aggregate output columns; no physical pruning was applied.
    BoundaryRowShape [BoundaryRowShapePlan] sort:0 -> NoOpportunity (Low): Sort boundary uses ordering columns but keeps the current row shape unchanged; no physical pruning was applied.
    Materialization [AggregateBoundary] PhysicalSingleKeyAggregateNode -> Required (High): Aggregate planning materializes group state before final projection.
    Materialization [OrderingBoundary] PhysicalSortNode -> Required (High): Sort materializes rows before applying 1 order key(s).
    ParallelEligibility [ParallelFilterProject] PhysicalProjectNode -> Skipped (High): Post-operations are present, so filter/project remains serial before ordered or paged materialization.
    ParallelEligibility [ParallelSingleKeyAggregate] PhysicalSingleKeyAggregateNode -> Skipped (High): Source 'ko3iko' does not explicitly permit ConcurrentRowProcessing.
    ParallelEligibility [PartitionedAggregate] PhysicalSingleKeyAggregateNode -> Enabled (High): The source can supply ordered typed partitions.
    PhysicalPlanning [PlannerBoundary] logical-plan -> Planned (High): Physical planning is routed through QueryPlanner.
    PlanProperties [DeriveProperties] logical-plan -> Derived (High): Derived properties for 1 source scan(s).
    PredicatePlacement [PredicatePlacementPlan] Where:0 -> SourcePushdown (High): Predicate is source-local and has a planner-owned source pushdown plan.
    PredicatePushdown [SourcePredicatePlan] ko3iko:1 -> Candidate (High): Identified 1 source-local predicate candidate(s).
    ProjectionPruning [SourceProjection] ko3iko:1 -> Skipped (High): All known source columns are required.
    RequiredColumns [RequiredColumnBoundary] aggregate:0 -> Mapped (Medium): Aggregate required-column boundary facts were mapped for runtime-v2 projection planning.
    RequiredColumns [RequiredColumnMapping] ko3iko:1 -> Mapped (High): Required columns have stable source-output mappings for alias ko3iko.
    RequiredColumns [RequiredColumnUsage] ko3iko:1 -> Derived (High): Derived 5 required column usage(s) for alias ko3iko.
    RowWidthPruning [RowWidthPruningPlan] aggregate:0 -> Applied (Medium): Aggregate row-width pruning drops aggregate input-only columns after finalization.
    SourceInteraction [SourceInteractionPlan] ko3iko:1 -> ExternallyProvidedType/ProjectedColumns/SourcePredicateCandidate/ConstantArguments (High): Source types were provided externally. Query-row projection is exact with 2 planned column(s). Identified 1 source-local predicate candidate(s). Source plan request is empty. Source arguments do not reference source columns.
    SourcePlanning [SourcePlan] ko3iko:1 -> PartiallyAccepted (Medium): Requested columns=2, predicate=yes, orderBy=0, skip=null, take=null; accepted columns=2, predicate=yes, orderBy=0, skip=null, take=null; residual predicate=none, orderBy=0, skip=null, take=null.
    SourcePlanning [SourceTransfer] ko3iko:1 -> Selected (High): query-scoped rows selected with readonly struct carrier; lifetime=ScanLocal; shape=648F1CD84F248CFCB4FF7EF861437F330AE64345CDB2447A0EA15EB913513FB4; estimated payload=16 bytes; Aggregation replaces the source carrier before any retaining boundary.
    SourcePlanning [SourceTransferUsage] ko3iko:1 -> ColumnValuesOnly (High): Alias 'ko3iko' is used through column values only. Aggregation replaces the source carrier before any retaining boundary.
*/

// === Execution Plan ===
/*
ExecutionPlan [compiled]
  Shapes
    Generated [QueryRow_648F1CD84F24_S]
      City: string <- field Field0
      Temperature: decimal? <- field Field1
    AggregateGroup [ResultAggregateGroup; keys: 1; typed aggs: 4]
    Generated [ResultRow0]
      City: string <- field City
      LowTemp: decimal? <- field LowTemp
      MeanTemp: decimal? <- field MeanTemp
      HighTemp: decimal? <- field HighTemp
      NumObs: long <- field NumObs

  Body
    PhaseBoundary [Begin]
    PhaseBoundary [From]
    SourceScan [ko3iko: QueryRow_648F1CD84F24_S] -> ko3ikoRows [query-row:ReadonlyStruct;lifetime=ScanLocal;shape=648F1CD84F248CFCB4FF7EF861437F330AE64345CDB2447A0EA15EB913513FB4]
    CreateShapeRows [result: ResultShape0 from ResultRow0]
    PhaseBoundary [GroupBy]
    CreateSingleKeyAggregateContext [groups: string -> ResultAggregateGroup]
    PhaseBoundary [Where]
    PhaseBoundary [Select]
    PartitionedAggregate [ordered, provider True, maxDegree 24]
    ReusablePartialGroups
    SharedDecimalInput [Temperature]
    ChunkedForEach [ko3iko in ko3ikoRows]
      GetOrAddSingleKeyAggregateGroup [group = groups[ko3iko.City] by City; typed: ResultAggregateGroup]
      TypedAggregateSet [Set(group.__agg0)]
      Let [temperature: decimal? = ko3iko.Temperature]
      TypedAggregateSet [Set(group.__agg1, temperature)]
      Let [temperature1: decimal? = ko3iko.Temperature]
      TypedAggregateSet [Set(group.__agg2, temperature1)]
      Let [temperature2: decimal? = ko3iko.Temperature]
      TypedAggregateSet [Set(group.__agg3, temperature2)]
    EnsureShapeCapacity [result <- groupsToFinalize.Count]
    ForEach [finalGroup in groupsToFinalize]
      AppendShape [result <- ResultShape0(City: finalGroup.City, LowTemp: ko3iko.min(ko3iko.Temperature), MeanTemp: ko3iko.avg(ko3iko.Temperature), HighTemp: ko3iko.max(ko3iko.Temperature), NumObs: ko3iko.count(*))]
    SortOwnedBuffer [result by City ASC, stable sequence __musoqSequence] (adaptive)
    CompleteResult [resultSorted: ResultShape0 from owned buffer result]
*/

// === Generated C# ===
namespace Weather_filtered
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
            new Column("LowTemp", typeof(decimal?), 1),
            new Column("MeanTemp", typeof(decimal?), 2),
            new Column("HighTemp", typeof(decimal?), 3),
            new Column("NumObs", typeof(long), 4)
        };
        private static readonly QueryRowShape __queryRowShape_648F1CD84F24 = new QueryRowShape(new QueryRowField[] { new QueryRowField(0, 0, "City", typeof(string), true), new QueryRowField(1, 1, "Temperature", typeof(decimal?), true) });
        private static readonly IReadOnlyCollection<ISchemaColumn> __schemaColumns_compiled_ko3iko_0 = Array.AsReadOnly(new ISchemaColumn[] { new Column("City", typeof(string), 0), new Column("Temperature", typeof(decimal?), 1) });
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
                var __ko3ikoSchema = provider.GetSchema("#separatedvalues");
                var __ko3ikoSchemaQueryRows = __ko3ikoSchema as Musoq.Schema.IQueryScopedRowSourceSchema ?? throw new InvalidOperationException("Source '#separatedvalues.semicolon' advertised QueryScopedRows but its runtime schema does not implement IQueryScopedRowSourceSchema (shape 648F1CD84F248CFCB4FF7EF861437F330AE64345CDB2447A0EA15EB913513FB4).");
                var ko3ikoRowsSource = QuerySourceInvocation<QueryRow_648F1CD84F24_S, QueryRowMaterializer_648F1CD84F24_S>.Open(__ko3ikoSchemaQueryRows, "semicolon", new QueryScopedRowSourceRequest(new SourceExecutionContext("ko3iko:1", sourceExecutionPlans["ko3iko:1"], token, __schemaColumns_compiled_ko3iko_0, sourceRuntimeSettingsBySourceContextId["ko3iko:1"], logger, OnDataSourceProgress) { WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["ko3iko:1"].Identity) }, __queryRowShape_648F1CD84F24), global::Musoq.Schema.SourceArguments.Create((string)"/cache/datasets/1brc-v1-medium-42-ea8263b1230c44f25e00e9943ecbeee9a622d64e59fbe441a67a9894c725e06f/weather", global::Musoq.Schema.SourceArguments.Create((bool)true, global::Musoq.Schema.SourceArguments.Create((int)0, global::Musoq.Schema.SourceArguments.Empty))));
                var ko3ikoRows = __musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<QueryRow_648F1CD84F24_S>(ko3ikoRowsSource.Chunks, __musoqProgressContext, "ko3iko:1") : ko3ikoRowsSource.Chunks;
                var result = new List<ResultShape0>();
                OnPhaseChanged("compiled", QueryPhase.GroupBy);
                var groupsToFinalize = new List<ResultAggregateGroup>();
                var groups = new Dictionary<string, ResultAggregateGroup>();
                ResultAggregateGroup nullGroup = null;
                OnPhaseChanged("compiled", QueryPhase.Where);
                OnPhaseChanged("compiled", QueryPhase.Select);
                if (!global::Musoq.Runtime.PartitionedAggregate<QueryRow_648F1CD84F24_S, string, ResultAggregateGroup>.TryRun(ko3ikoRowsSource, ko3ikoRows, __musoqProgressContext, token, "ko3iko:1", 24, true, false, 1024L, static __key => 2L * (__key?.Length ?? 0), groupsToFinalize, new PartitionOperations0()))
                {
                    foreach (var ko3ikoChunk in ko3ikoRows)
                    {
                        if (ko3ikoChunk is global::Musoq.Schema.DataSources.RowChunk<QueryRow_648F1CD84F24_S> ko3ikoChunkView)
                        {
                            if (ko3ikoChunkView.Source is QueryRow_648F1CD84F24_S[] ko3ikoChunkViewArray)
                            {
                                int ko3ikoChunkViewOffset = ko3ikoChunkView.Offset;
                                for (int ko3ikoIndex = 0, ko3ikoIndexCount = ko3ikoChunkView.Count; ko3ikoIndex < ko3ikoIndexCount; ++ko3ikoIndex)
                                {
                                    if ((ko3ikoIndex & 1023) == 0)
                                    {
                                        token.ThrowIfCancellationRequested();
                                    }

                                    var ko3iko = ko3ikoChunkViewArray[ko3ikoChunkViewOffset + ko3ikoIndex];
                                    string groupKey = ko3iko.Field0;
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
                                    decimal? temperature = ko3iko.Field1;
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
                                        }
                                    }

                                    decimal? temperature1 = ko3iko.Field1;
                                    {
                                        var __agg2Input = (decimal?)temperature1;
                                        if (__agg2Input.HasValue)
                                        {
                                            var __agg2Current = __agg2Input.GetValueOrDefault();
                                            group.__agg2.Sum = group.__agg2.HasValue ? checked(group.__agg2.Sum + __agg2Current) : __agg2Current;
                                            group.__agg2.Count = checked(group.__agg2.Count + 1L);
                                            group.__agg2.HasValue = true;
                                        }
                                    }

                                    decimal? temperature2 = ko3iko.Field1;
                                    {
                                        var __agg3Input = (decimal?)temperature2;
                                        if (__agg3Input.HasValue)
                                        {
                                            var __agg3Current = __agg3Input.GetValueOrDefault();
                                            if (!group.__agg3.HasValue || __agg3Current < group.__agg3.Value)
                                            {
                                                group.__agg3.Value = __agg3Current;
                                            }

                                            group.__agg3.HasValue = true;
                                        }
                                    }
                                }

                                continue;
                            }

                            if (ko3ikoChunkView.Source is List<QueryRow_648F1CD84F24_S> ko3ikoChunkViewList)
                            {
                                int ko3ikoChunkViewOffset = ko3ikoChunkView.Offset;
                                for (int ko3ikoIndex = 0, ko3ikoIndexCount = ko3ikoChunkView.Count; ko3ikoIndex < ko3ikoIndexCount; ++ko3ikoIndex)
                                {
                                    if ((ko3ikoIndex & 1023) == 0)
                                    {
                                        token.ThrowIfCancellationRequested();
                                    }

                                    var ko3iko = ko3ikoChunkViewList[ko3ikoChunkViewOffset + ko3ikoIndex];
                                    string groupKey = ko3iko.Field0;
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
                                    decimal? temperature = ko3iko.Field1;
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
                                        }
                                    }

                                    decimal? temperature1 = ko3iko.Field1;
                                    {
                                        var __agg2Input = (decimal?)temperature1;
                                        if (__agg2Input.HasValue)
                                        {
                                            var __agg2Current = __agg2Input.GetValueOrDefault();
                                            group.__agg2.Sum = group.__agg2.HasValue ? checked(group.__agg2.Sum + __agg2Current) : __agg2Current;
                                            group.__agg2.Count = checked(group.__agg2.Count + 1L);
                                            group.__agg2.HasValue = true;
                                        }
                                    }

                                    decimal? temperature2 = ko3iko.Field1;
                                    {
                                        var __agg3Input = (decimal?)temperature2;
                                        if (__agg3Input.HasValue)
                                        {
                                            var __agg3Current = __agg3Input.GetValueOrDefault();
                                            if (!group.__agg3.HasValue || __agg3Current < group.__agg3.Value)
                                            {
                                                group.__agg3.Value = __agg3Current;
                                            }

                                            group.__agg3.HasValue = true;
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
                            string groupKey = ko3iko.Field0;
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
                            decimal? temperature = ko3iko.Field1;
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
                                }
                            }

                            decimal? temperature1 = ko3iko.Field1;
                            {
                                var __agg2Input = (decimal?)temperature1;
                                if (__agg2Input.HasValue)
                                {
                                    var __agg2Current = __agg2Input.GetValueOrDefault();
                                    group.__agg2.Sum = group.__agg2.HasValue ? checked(group.__agg2.Sum + __agg2Current) : __agg2Current;
                                    group.__agg2.Count = checked(group.__agg2.Count + 1L);
                                    group.__agg2.HasValue = true;
                                }
                            }

                            decimal? temperature2 = ko3iko.Field1;
                            {
                                var __agg3Input = (decimal?)temperature2;
                                if (__agg3Input.HasValue)
                                {
                                    var __agg3Current = __agg3Input.GetValueOrDefault();
                                    if (!group.__agg3.HasValue || __agg3Current < group.__agg3.Value)
                                    {
                                        group.__agg3.Value = __agg3Current;
                                    }

                                    group.__agg3.HasValue = true;
                                }
                            }
                        }
                    }
                }

                result.EnsureCapacity(groupsToFinalize.Count);
                foreach (var finalGroup in groupsToFinalize)
                {
                    token.ThrowIfCancellationRequested();
                    result.Add(new ResultShape0(finalGroup.__key0, finalGroup.__agg3.HasValue ? (decimal?)finalGroup.__agg3.Value : null, finalGroup.__agg2.HasValue ? (decimal?)finalGroup.__agg2.Sum / decimal.CreateChecked(finalGroup.__agg2.Count) : null, finalGroup.__agg1.HasValue ? (decimal?)finalGroup.__agg1.Value : null, finalGroup.__agg0.Count) { __musoqSequence = result.Count });
                }

                EvaluationHelper.SortRecordsIfUnordered(result, Comparer<ResultShape0>.Create((left, right) =>
                {
                    var comparison = StringComparer.Ordinal.Compare(left.City, right.City);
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

        private readonly struct PartitionOperations0 : global::Musoq.Runtime.IPartitionedAggregateOperations<QueryRow_648F1CD84F24_S, string, ResultAggregateGroup>, global::Musoq.Runtime.IReusablePartitionGroups<ResultAggregateGroup>
        {
            public void ResetPartial(ResultAggregateGroup __state)
            {
                Musoq.Plugins.CountAllAggregateKernel.Reset(ref __state.__agg0);
                Musoq.Plugins.MaxAggregateKernel<decimal>.Reset(ref __state.__agg1);
                Musoq.Plugins.AvgAggregateKernel<decimal>.Reset(ref __state.__agg2);
                Musoq.Plugins.MinAggregateKernel<decimal>.Reset(ref __state.__agg3);
            }

            public string ReadKey(scoped in QueryRow_648F1CD84F24_S ko3iko) => ko3iko.Field0;
            public ResultAggregateGroup Create(string __key) => new ResultAggregateGroup(__key);
            public bool Accumulate(scoped in QueryRow_648F1CD84F24_S ko3iko, ResultAggregateGroup group, ref global::Musoq.Runtime.DecimalAggregationBounds __bounds)
            {
                group.__agg0.Count = checked(group.__agg0.Count + 1L);
                {
                    var __agg1Input = (decimal?)ko3iko.Field1;
                    if (__agg1Input.HasValue)
                    {
                        var __agg1Current = __agg1Input.GetValueOrDefault();
                        if (!__bounds.TryInclude(__agg1Current))
                            return false;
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

                return true;
            }

            public void Merge(ResultAggregateGroup __target, ResultAggregateGroup __partial) => __target.MergeFrom(__partial);
        }

        private readonly struct QueryRowMaterializer_648F1CD84F24_S : IQueryRowMaterializer<QueryRow_648F1CD84F24_S>
        {
            public static QueryRow_648F1CD84F24_S Materialize<TReader>(scoped ref TReader reader)
                where TReader : IQuerySourceFieldReader, allows ref struct => new QueryRow_648F1CD84F24_S(reader.Read<string>(0), reader.Read<decimal?>(1));
        }

        private readonly struct QueryRow_648F1CD84F24_S
        {
            public QueryRow_648F1CD84F24_S(string Field0, decimal? Field1)
            {
                this.Field0 = Field0;
                this.Field1 = Field1;
            }

            public string Field0 { get; }
            public decimal? Field1 { get; }
        }

        private sealed class ResultAggregateGroup
        {
            public Musoq.Plugins.CountAllAggregateKernel.State __agg0;
            public Musoq.Plugins.MaxAggregateKernel<decimal>.State __agg1;
            public Musoq.Plugins.AvgAggregateKernel<decimal>.State __agg2;
            public Musoq.Plugins.MinAggregateKernel<decimal>.State __agg3;
            public readonly string __key0;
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
            public ResultShape0(string City, decimal? LowTemp, decimal? MeanTemp, decimal? HighTemp, long NumObs)
            {
                this.City = City;
                this.LowTemp = LowTemp;
                this.MeanTemp = MeanTemp;
                this.HighTemp = HighTemp;
                this.NumObs = NumObs;
            }

            public string City { get; }
            public override int Count => 5;
            public decimal? HighTemp { get; }
            public decimal? LowTemp { get; }
            public decimal? MeanTemp { get; }
            public long NumObs { get; }
            public int __musoqSequence { get; init; }

            public override T GetValue<T>(int columnIndex) => columnIndex switch
            {
                0 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, string>(this.City),
                1 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, decimal?>(this.LowTemp),
                2 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, decimal?>(this.MeanTemp),
                3 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, decimal?>(this.HighTemp),
                4 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, long>(this.NumObs),
                _ => throw new ArgumentOutOfRangeException(nameof(columnIndex))};
            public override void VisitColumns<TVisitor>(ref TVisitor visitor)
            {
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(0, this.City, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(1, this.LowTemp, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(2, this.MeanTemp, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(3, this.HighTemp, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(4, this.NumObs, ref visitor);
            }
        }
    }
}
