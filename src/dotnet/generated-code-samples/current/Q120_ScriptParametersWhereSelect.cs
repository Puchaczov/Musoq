// === Parsed Query ===
/*
param(country: string, minPopulation: int = 100)
              select Name, Population, $country as RequestedCountry
              from #A.entities()
              where Country = $country and Population > $minPopulation
*/

// === Logical Plan ===
/*
MultiStatement
  Project [ko3iko.Name as Name, ko3iko.Population as Population, $country as RequestedCountry]
    Filter [((ko3iko.Country = $country) AND (ko3iko.Population > $minPopulation))]
      SchemaScan [#A.entities() as ko3iko]
*/

// === Physical Plan ===
/*
PhysicalMultiStatement
  PhysicalProject [ko3iko.Name as Name, ko3iko.Population as Population, $country as RequestedCountry]
    PhysicalFilter [((ko3iko.Country = $country) AND (ko3iko.Population > $minPopulation))]
      PhysicalSchemaScan [#A.entities() as ko3iko] [candidates: (ko3iko.Country = $country), (ko3iko.Population > $minPopulation)]
    Source [ko3iko:1] ko3iko | offered: none | accepted: none
    Source [ko3iko:1] ko3iko    Core filter: ((ko3iko.Country = $country) AND (ko3iko.Population > $minPopulation))
*/

// === Execution Plan ===
/*
ExecutionPlan [compiled]
  Shapes
    SourceEntity [ko3iko: BasicEntity]
      Name: string <- property Name
      Country: string <- property Country
      Population: decimal <- property Population
    Generated [ResultRow0]
      Name: string <- field Name
      Population: decimal <- field Population
      RequestedCountry: string <- field RequestedCountry

  Body
    PhaseBoundary [Begin]
    PhaseBoundary [From]
    SourceScan [ko3iko: BasicEntity] -> ko3ikoRows
    BeginResult [result: ResultRow0 from ResultRow0]
    PhaseBoundary [Where]
    PhaseBoundary [Select]
    ChunkedForEach [ko3iko in ko3ikoRows]
      Let [population: decimal = ko3iko.Population]
      If [((ko3iko.Country = $country) AND (population > $minPopulation))]
        EmitRow [result <- ResultRow0(Name: ko3iko.Name, Population: population, RequestedCountry: $country)]
    CompleteResult [result: ResultRow0 <- ResultRow0]
*/

// === Generated C# ===

// === SyntaxTree:  ===
namespace GeneratedSample_Q120_ScriptParametersWhereSelect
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

    public sealed class CompiledQuery : BaseOperations, IRowRunnable, IQueryProgressSource, IParameterizedRunnable, ITypedParameterizedRunnable, IAsyncStreamRunnable<IReadOnlyRow>
    {
        private static readonly Column[] __columns_compiled_result_1 = new Column[]
        {
            new Column("Name", typeof(string), 0),
            new Column("Population", typeof(decimal), 1),
            new Column("RequestedCountry", typeof(string), 2)
        };
        private static readonly IReadOnlyCollection<ISchemaColumn> __schemaColumns_compiled_ko3iko_0 = Array.AsReadOnly(new ISchemaColumn[] { new Column("Name", typeof(string), 0), new Column("Country", typeof(string), 1), new Column("Population", typeof(decimal), 2) });
        public ILogger Logger { get; set; }
        public IReadOnlyList<ScriptParameterContract> ParameterContracts { get; } = new ScriptParameterContract[]
        {
            new ScriptParameterContract("country", "string", "string", typeof(string), false, false, null, null, false, ScriptParameterDefaultKind.None, null),
            new ScriptParameterContract("minPopulation", "int", "int", typeof(int), false, false, null, null, true, ScriptParameterDefaultKind.Literal, 100)
        };
        public IReadOnlyList<ScriptParameterDefinition> ParameterDefinitions { get; } = new ScriptParameterDefinition[]
        {
            new ScriptParameterDefinition(new ScriptParameterContract("country", "string", "string", typeof(string), false, false, null, null, false, ScriptParameterDefaultKind.None, null)),
            new ScriptParameterDefinition(new ScriptParameterContract("minPopulation", "int", "int", typeof(int), false, false, null, null, true, ScriptParameterDefaultKind.Literal, 100))
        };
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

        public async IAsyncEnumerable<IReadOnlyRow> StreamAsync(QueryRunContext queryContext)
        {
            var provider = queryContext.Provider!;
            var sourceRuntimeSettingsBySourceContextId = queryContext.SourceRuntimeSettingsBySourceContextId;
            var sourceExecutionPlans = queryContext.SourceExecutionPlans;
            var logger = queryContext.Logger!;
            var token = queryContext.CancellationToken;
            var __musoqProgressContext = queryContext.QueryProgress == null ? null : queryContext;
            Action<string, QueryPhase> OnPhaseChanged = queryContext.NotifyPhaseChanged;
            DataSourceEventHandler OnDataSourceProgress = queryContext.NotifyDataSourceProgress;
            var __musoqExecutionState = ExecutionState.Capture(queryContext.TypedParameters);
            var paramCountry = ScriptParameterBinder.GetRequired<string>(__musoqExecutionState, "country");
            var paramMinPopulation = ScriptParameterBinder.GetOptional<int>(__musoqExecutionState, "minPopulation", 100);
            ScriptParameterBinder.ValidateNoUnknownParameters(__musoqExecutionState, new string[] { "country", "minPopulation" });
            try
            {
                OnPhaseChanged("compiled", QueryPhase.Begin);
                OnPhaseChanged("compiled", QueryPhase.From);
                var __ko3ikoSchema = provider.GetSchema("#A");
                var ko3ikoRowsSource = SourceInvocation<Musoq.Evaluator.Tests.Schema.Basic.BasicEntity>.Open(__ko3ikoSchema, "entities", new SourceExecutionContext("ko3iko:1", sourceExecutionPlans["ko3iko:1"], token, __schemaColumns_compiled_ko3iko_0, sourceRuntimeSettingsBySourceContextId["ko3iko:1"], logger, OnDataSourceProgress) { WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["ko3iko:1"].Identity) }, global::Musoq.Schema.SourceArguments.Empty);
                var ko3ikoRows = QueryProgressRuntime.ReadChunksAsync(ko3ikoRowsSource, queryContext, "ko3iko:1");
                OnPhaseChanged("compiled", QueryPhase.Where);
                OnPhaseChanged("compiled", QueryPhase.Select);
                await foreach (var ko3ikoChunk in ko3ikoRows.ConfigureAwait(false))
                {
                    for (int ko3ikoIndex = 0, ko3ikoIndexCount = ko3ikoChunk.Count; ko3ikoIndex < ko3ikoIndexCount; ++ko3ikoIndex)
                    {
                        if ((ko3ikoIndex & 1023) == 0)
                        {
                            token.ThrowIfCancellationRequested();
                        }

                        var ko3iko = ko3ikoChunk[ko3ikoIndex];
                        decimal population = ko3iko.Population;
                        if (((((bool?)(Operators.SqlCompare<string, string>(ko3iko.Country, paramCountry, (string __sqlLeft, string __sqlRight) => (__sqlLeft == __sqlRight)))) switch
                        {
                            false => (bool?)false,
                            true => (bool?)(population > paramMinPopulation),
                            _ => (bool?)(population > paramMinPopulation) & (bool?)null

                        })) == true)
                        {
                            yield return new ResultRow0(ko3iko.Name, population, paramCountry);
                        }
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

        private IEnumerable<ResultRow0> ComputeRows_compiled_0(QueryRunContext queryContext)
        {
            var provider = queryContext.Provider!;
            var sourceRuntimeSettingsBySourceContextId = queryContext.SourceRuntimeSettingsBySourceContextId;
            var sourceExecutionPlans = queryContext.SourceExecutionPlans;
            var logger = queryContext.Logger!;
            var token = queryContext.CancellationToken;
            var __musoqProgressContext = queryContext.QueryProgress == null ? null : queryContext;
            Action<string, QueryPhase> OnPhaseChanged = queryContext.NotifyPhaseChanged;
            DataSourceEventHandler OnDataSourceProgress = queryContext.NotifyDataSourceProgress;
            var __musoqExecutionState = ExecutionState.Capture(queryContext.TypedParameters);
            var paramCountry = ScriptParameterBinder.GetRequired<string>(__musoqExecutionState, "country");
            var paramMinPopulation = ScriptParameterBinder.GetOptional<int>(__musoqExecutionState, "minPopulation", 100);
            ScriptParameterBinder.ValidateNoUnknownParameters(__musoqExecutionState, new string[] { "country", "minPopulation" });
            try
            {
                OnPhaseChanged("compiled", QueryPhase.Begin);
                OnPhaseChanged("compiled", QueryPhase.From);
                var __ko3ikoSchema = provider.GetSchema("#A");
                var ko3ikoRowsSource = SourceInvocation<Musoq.Evaluator.Tests.Schema.Basic.BasicEntity>.Open(__ko3ikoSchema, "entities", new SourceExecutionContext("ko3iko:1", sourceExecutionPlans["ko3iko:1"], token, __schemaColumns_compiled_ko3iko_0, sourceRuntimeSettingsBySourceContextId["ko3iko:1"], logger, OnDataSourceProgress) { WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["ko3iko:1"].Identity) }, global::Musoq.Schema.SourceArguments.Empty);
                var ko3ikoRows = __musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Evaluator.Tests.Schema.Basic.BasicEntity>(ko3ikoRowsSource.Chunks, __musoqProgressContext, "ko3iko:1") : ko3ikoRowsSource.Chunks;
                OnPhaseChanged("compiled", QueryPhase.Where);
                OnPhaseChanged("compiled", QueryPhase.Select);
                foreach (var ko3ikoChunk in ko3ikoRows)
                {
                    var ko3ikoChunkView = ko3ikoChunk as global::Musoq.Schema.DataSources.RowChunk<Musoq.Evaluator.Tests.Schema.Basic.BasicEntity>;
                    var ko3ikoChunkStorage = ko3ikoChunkView is null ? ko3ikoChunk : ko3ikoChunkView.Source;
                    var ko3ikoChunkOffset = ko3ikoChunkView is null ? 0 : ko3ikoChunkView.Offset;
                    var ko3ikoChunkArray = ko3ikoChunkStorage as Musoq.Evaluator.Tests.Schema.Basic.BasicEntity[];
                    for (int ko3ikoIndex = 0, ko3ikoIndexCount = ko3ikoChunk.Count; ko3ikoIndex < ko3ikoIndexCount; ++ko3ikoIndex)
                    {
                        if ((ko3ikoIndex & 1023) == 0)
                        {
                            token.ThrowIfCancellationRequested();
                        }

                        var ko3iko = (ko3ikoChunkArray != null ? ko3ikoChunkArray[ko3ikoChunkOffset + ko3ikoIndex] : ko3ikoChunkStorage[ko3ikoChunkOffset + ko3ikoIndex]);
                        decimal population = ko3iko.Population;
                        if (((((bool?)(Operators.SqlCompare<string, string>(ko3iko.Country, paramCountry, (string __sqlLeft, string __sqlRight) => (__sqlLeft == __sqlRight)))) switch
                        {
                            false => (bool?)false,
                            true => (bool?)(population > paramMinPopulation),
                            _ => (bool?)(population > paramMinPopulation) & (bool?)null

                        })) == true)
                        {
                            yield return new ResultRow0(ko3iko.Name, population, paramCountry);
                        }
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

        private sealed class ResultRow0 : Row
        {
            public ResultRow0(string __value0, decimal __value1, string __value2)
            {
                Name = __value0;
                Population = __value1;
                RequestedCountry = __value2;
            }

            public override int Count => 3;
            public string Name { get; }
            public decimal Population { get; }
            public string RequestedCountry { get; }

            public override T GetValue<T>(int columnIndex) => columnIndex switch
            {
                0 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, string>(this.Name),
                1 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, decimal>(this.Population),
                2 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, string>(this.RequestedCountry),
                _ => throw new ArgumentOutOfRangeException(nameof(columnIndex))
            };
            public override void VisitColumns<TVisitor>(ref TVisitor visitor)
            {
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(0, this.Name, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(1, this.Population, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(2, this.RequestedCountry, ref visitor);
            }
        }
    }
}
