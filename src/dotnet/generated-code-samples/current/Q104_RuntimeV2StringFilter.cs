// === Parsed Query ===
/*
SELECT FirstName, LastName, Email
              FROM #test.entities()
              WHERE Contains(Email, 'gmail') AND StartsWith(FirstName, 'A')
*/

// === Logical Plan ===
/*
MultiStatement
  Project [ko3iko.FirstName as FirstName, ko3iko.LastName as LastName, ko3iko.Email as Email]
    Filter [((Contains(ko3iko.Email, 'gmail') = TRUE) AND (StartsWith(ko3iko.FirstName, 'A') = TRUE))]
      SchemaScan [#test.entities() as ko3iko]
*/

// === Physical Plan ===
/*
PhysicalMultiStatement
  PhysicalProject [ko3iko.FirstName as FirstName, ko3iko.LastName as LastName, ko3iko.Email as Email]
    PhysicalFilter [((Contains(ko3iko.Email, 'gmail') = TRUE) AND (StartsWith(ko3iko.FirstName, 'A') = TRUE))]
      PhysicalSchemaScan [#test.entities() as ko3iko] [candidates: Contains(ko3iko.Email, 'gmail'), StartsWith(ko3iko.FirstName, 'A')]
    Source [ko3iko:1] ko3iko | offered: none | accepted: none
    Source [ko3iko:1] ko3iko    Core filter: ((Contains(ko3iko.Email, 'gmail') = TRUE) AND (StartsWith(ko3iko.FirstName, 'A') = TRUE))
*/

// === Execution Plan ===
/*
ExecutionPlan [compiled]
  Shapes
    SourceEntity [ko3iko: RuntimeV2RegressionEntity]
      FirstName: string <- property FirstName
      LastName: string <- property LastName
      Email: string <- property Email
    Generated [ResultRow0]
      FirstName: string <- field FirstName
      LastName: string <- field LastName
      Email: string <- field Email

  Body
    PhaseBoundary [Begin]
    PhaseBoundary [From]
    SourceScan [ko3iko: RuntimeV2RegressionEntity] -> ko3ikoRows
    BeginResult [result: ResultShape0 from ResultRow0]
    PhaseBoundary [Where]
    PhaseBoundary [Select]
    ParallelFilterProjectLoop [ko3iko in ko3ikoRows where ((Contains(ko3iko.Email, 'gmail') = TRUE) AND (StartsWith(ko3iko.FirstName, 'A') = TRUE)); threshold 4096, maxDegree 24]
      ParallelProject
        Let [email: string = ko3iko.Email]
        Let [firstName: string = ko3iko.FirstName]
        If [((Contains(email, 'gmail') = TRUE) AND (StartsWith(firstName, 'A') = TRUE))]
          EmitRow [result <- ResultShape0(FirstName: firstName, LastName: ko3iko.LastName, Email: email)]
    CompleteResult [result: ResultRow0 <- ResultShape0]
*/

// === Generated C# ===

// === SyntaxTree:  ===
namespace GeneratedSample_Q104_RuntimeV2StringFilter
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
            new Column("FirstName", typeof(string), 0),
            new Column("LastName", typeof(string), 1),
            new Column("Email", typeof(string), 2)
        };
        private static readonly IReadOnlyCollection<ISchemaColumn> __schemaColumns_compiled_ko3iko_0 = Array.AsReadOnly(new ISchemaColumn[] { new Column("FirstName", typeof(string), 0), new Column("LastName", typeof(string), 1), new Column("Email", typeof(string), 2) });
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
            ScriptParameterBinder.ValidateNoParameters(queryContext.TypedParameters);
            try
            {
                OnPhaseChanged("compiled", QueryPhase.Begin);
                OnPhaseChanged("compiled", QueryPhase.From);
                var __ko3ikoSchema = provider.GetSchema("#test");
                var ko3ikoRowsSource = SourceInvocation<Musoq.Evaluator.Tests.Schema.RuntimeV2.RuntimeV2RegressionEntity>.Open(__ko3ikoSchema, "entities", new SourceExecutionContext("ko3iko:1", sourceExecutionPlans["ko3iko:1"], token, __schemaColumns_compiled_ko3iko_0, sourceRuntimeSettingsBySourceContextId["ko3iko:1"], logger, OnDataSourceProgress) { WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["ko3iko:1"].Identity) }, global::Musoq.Schema.SourceArguments.Empty);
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
                        string email = ko3iko.Email;
                        string firstName = ko3iko.FirstName;
                        if (((((bool?)((Operators.SqlCompare<bool?, bool>((email switch
                        {
                            var __musoqStringPredicate1Value => __musoqStringPredicate1Value is null || "gmail" is null ? (bool?)null : __musoqStringPredicate1Value.Contains("gmail", StringComparison.OrdinalIgnoreCase)
                        }), true, (bool? __sqlLeft, bool __sqlRight) => (__sqlLeft == __sqlRight))))) switch
                        {
                            false => (bool?)false,
                            true => (bool?)(Operators.SqlCompare<bool?, bool>((firstName switch
                            {
                                var __musoqStringPredicate2Value => __musoqStringPredicate2Value is null || "A" is null ? (bool?)null : __musoqStringPredicate2Value.StartsWith("A", StringComparison.OrdinalIgnoreCase)
                            }), true, (bool? __sqlLeft, bool __sqlRight) => (__sqlLeft == __sqlRight))),
                            _ => (bool?)(Operators.SqlCompare<bool?, bool>((firstName switch
                            {
                                var __musoqStringPredicate2Value => __musoqStringPredicate2Value is null || "A" is null ? (bool?)null : __musoqStringPredicate2Value.StartsWith("A", StringComparison.OrdinalIgnoreCase)
                            }), true, (bool? __sqlLeft, bool __sqlRight) => (__sqlLeft == __sqlRight))) & (bool?)null

                        })) == true)
                        {
                            yield return new ResultRow0(firstName, ko3iko.LastName, email);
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
            ScriptParameterBinder.ValidateNoParameters(queryContext.TypedParameters);
            try
            {
                OnPhaseChanged("compiled", QueryPhase.Begin);
                OnPhaseChanged("compiled", QueryPhase.From);
                var __ko3ikoSchema = provider.GetSchema("#test");
                var ko3ikoRowsSource = SourceInvocation<Musoq.Evaluator.Tests.Schema.RuntimeV2.RuntimeV2RegressionEntity>.Open(__ko3ikoSchema, "entities", new SourceExecutionContext("ko3iko:1", sourceExecutionPlans["ko3iko:1"], token, __schemaColumns_compiled_ko3iko_0, sourceRuntimeSettingsBySourceContextId["ko3iko:1"], logger, OnDataSourceProgress) { WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["ko3iko:1"].Identity) }, global::Musoq.Schema.SourceArguments.Empty);
                var ko3ikoRows = __musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Evaluator.Tests.Schema.RuntimeV2.RuntimeV2RegressionEntity>(ko3ikoRowsSource.Chunks, __musoqProgressContext, "ko3iko:1") : ko3ikoRowsSource.Chunks;
                var __musoqTableSourceRows = ko3ikoRows;
                OnPhaseChanged("compiled", QueryPhase.Where);
                OnPhaseChanged("compiled", QueryPhase.Select);
                foreach (var __musoqProjectedRow in EvaluationHelper.ProjectChunkedRowsParallel<Musoq.Evaluator.Tests.Schema.RuntimeV2.RuntimeV2RegressionEntity, ResultRow0>(__musoqTableSourceRows, 24, (ko3iko) => ((((bool?)((Operators.SqlCompare<bool?, bool>((ko3iko.Email switch
                {
                    var __musoqStringPredicate1Value => __musoqStringPredicate1Value is null || "gmail" is null ? (bool?)null : __musoqStringPredicate1Value.Contains("gmail", StringComparison.OrdinalIgnoreCase)
                }), true, (bool? __sqlLeft, bool __sqlRight) => (__sqlLeft == __sqlRight))))) switch
                {
                    false => (bool?)false,
                    true => (bool?)(Operators.SqlCompare<bool?, bool>((ko3iko.FirstName switch
                    {
                        var __musoqStringPredicate2Value => __musoqStringPredicate2Value is null || "A" is null ? (bool?)null : __musoqStringPredicate2Value.StartsWith("A", StringComparison.OrdinalIgnoreCase)
                    }), true, (bool? __sqlLeft, bool __sqlRight) => (__sqlLeft == __sqlRight))),
                    _ => (bool?)(Operators.SqlCompare<bool?, bool>((ko3iko.FirstName switch
                    {
                        var __musoqStringPredicate2Value => __musoqStringPredicate2Value is null || "A" is null ? (bool?)null : __musoqStringPredicate2Value.StartsWith("A", StringComparison.OrdinalIgnoreCase)
                    }), true, (bool? __sqlLeft, bool __sqlRight) => (__sqlLeft == __sqlRight))) & (bool?)null

                })) == true, (ko3iko) => new ResultRow0(ko3iko.FirstName, ko3iko.LastName, ko3iko.Email), token))
                {
                    yield return __musoqProjectedRow;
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
            public ResultRow0(string __value0, string __value1, string __value2)
            {
                FirstName = __value0;
                LastName = __value1;
                Email = __value2;
            }

            public override int Count => 3;
            public string Email { get; }
            public string FirstName { get; }
            public string LastName { get; }

            public override T GetValue<T>(int columnIndex) => columnIndex switch
            {
                0 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, string>(this.FirstName),
                1 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, string>(this.LastName),
                2 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, string>(this.Email),
                _ => throw new ArgumentOutOfRangeException(nameof(columnIndex))
            };
            public override void VisitColumns<TVisitor>(ref TVisitor visitor)
            {
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(0, this.FirstName, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(1, this.LastName, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(2, this.Email, ref visitor);
            }
        }

        private sealed class ResultShape0
        {
            public ResultShape0(string FirstName, string LastName, string Email)
            {
                this.FirstName = FirstName;
                this.LastName = LastName;
                this.Email = Email;
            }

            public string Email { get; }
            public string FirstName { get; }
            public string LastName { get; }
        }
    }
}
