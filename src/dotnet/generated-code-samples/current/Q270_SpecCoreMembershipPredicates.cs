// === Parsed Query ===
/*
param(names: string[]) select Name from #A.entities() where Name in ('Alice', 'Bob', 'Cara', 'Dora', 'Eve', 'Fay', 'Gina', 'Hana', 'Ivy', 'Jill', 'Kara', 'Liam', 'Mona', 'Nora', 'Owen', 'Pia', 'Quin', 'Rita', 'Sara', 'Tara') and Name not in $names and Name contains ('a')
*/

// === Logical Plan ===
/*
MultiStatement
  Project [ko3iko.Name as Name]
    Filter [((ko3iko.Name IN ('Alice', 'Bob', 'Cara', 'Dora', 'Eve', 'Fay', 'Gina', 'Hana', 'Ivy', 'Jill', 'Kara', 'Liam', 'Mona', 'Nora', 'Owen', 'Pia', 'Quin', 'Rita', 'Sara', 'Tara') AND NOT ko3iko.Name IN $names) AND ko3iko.Name IN ('a'))]
      SchemaScan [#A.entities() as ko3iko]
*/

// === Physical Plan ===
/*
PhysicalMultiStatement
  PhysicalProject [ko3iko.Name as Name]
    PhysicalFilter [((ko3iko.Name IN ('Alice', 'Bob', 'Cara', 'Dora', 'Eve', 'Fay', 'Gina', 'Hana', 'Ivy', 'Jill', 'Kara', 'Liam', 'Mona', 'Nora', 'Owen', 'Pia', 'Quin', 'Rita', 'Sara', 'Tara') AND NOT ko3iko.Name IN $names) AND ko3iko.Name IN ('a'))]
      PhysicalSchemaScan [#A.entities() as ko3iko] [candidates: ko3iko.Name IN ('Alice', 'Bob', 'Cara', 'Dora', 'Eve', 'Fay', 'Gina', 'Hana', 'Ivy', 'Jill', 'Kara', 'Liam', 'Mona', 'Nora', 'Owen', 'Pia', 'Quin', 'Rita', 'Sara', 'Tara'), NOT ko3iko.Name IN $names, ko3iko.Name IN ('a')]
    Source [ko3iko:1] ko3iko | offered: ko3iko.Name IN ('Alice', 'Bob', 'Cara', 'Dora', 'Eve', 'Fay', 'Gina', 'Hana', 'Ivy', 'Jill', 'Kara', 'Liam', 'Mona', 'Nora', 'Owen', 'Pia', 'Quin', 'Rita', 'Sara', 'Tara') | accepted: none
    Source [ko3iko:1] ko3iko    Core filter: ((ko3iko.Name IN ('Alice', 'Bob', 'Cara', 'Dora', 'Eve', 'Fay', 'Gina', 'Hana', 'Ivy', 'Jill', 'Kara', 'Liam', 'Mona', 'Nora', 'Owen', 'Pia', 'Quin', 'Rita', 'Sara', 'Tara') AND NOT ko3iko.Name IN $names) AND ko3iko.Name IN ('a'))
*/

// === Execution Plan ===
/*
ExecutionPlan [compiled]
  Shapes
    SourceEntity [ko3iko: BasicEntity]
      Name: string <- property Name
    Generated [ResultRow0]
      Name: string <- field Name

  Body
    PhaseBoundary [Begin]
    PhaseBoundary [From]
    SourceScan [ko3iko: BasicEntity] -> ko3ikoRows
    BeginResult [result: ResultRow0 from ResultRow0]
    PhaseBoundary [Where]
    PhaseBoundary [Select]
    ChunkedForEach [ko3iko in ko3ikoRows]
      Let [name: string = ko3iko.Name]
      If [((name IN ('Alice', 'Bob', 'Cara', 'Dora', 'Eve', 'Fay', 'Gina', 'Hana', 'Ivy', 'Jill', 'Kara', 'Liam', 'Mona', 'Nora', 'Owen', 'Pia', 'Quin', 'Rita', 'Sara', 'Tara') AND NOT name IN $names) AND name IN ('a'))]
        EmitRow [result <- ResultRow0(Name: name)]
    CompleteResult [result: ResultRow0 <- ResultRow0]
*/

// === Generated C# ===

// === SyntaxTree:  ===
namespace GeneratedSample_Q270_SpecCoreMembershipPredicates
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
            new Column("Name", typeof(string), 0)
        };
        private static readonly string[] __inSet_compiled_0 = new string[]
        {
            "a"
        };
        private static readonly IReadOnlyCollection<ISchemaColumn> __schemaColumns_compiled_ko3iko_0 = Array.AsReadOnly(new ISchemaColumn[] { new Column("Name", typeof(string), 0) });
        public ILogger Logger { get; set; }
        public IReadOnlyList<ScriptParameterContract> ParameterContracts { get; } = new ScriptParameterContract[]
        {
            new ScriptParameterContract("names", "string[]", "string[]", typeof(string[]), false, true, typeof(string), "string", false, ScriptParameterDefaultKind.None, null)
        };
        public IReadOnlyList<ScriptParameterDefinition> ParameterDefinitions { get; } = new ScriptParameterDefinition[]
        {
            new ScriptParameterDefinition(new ScriptParameterContract("names", "string[]", "string[]", typeof(string[]), false, true, typeof(string), "string", false, ScriptParameterDefaultKind.None, null))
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
            var paramNames = ScriptParameterBinder.GetRequiredCollection<string>(__musoqExecutionState, "names");
            ScriptParameterBinder.ValidateNoUnknownParameters(__musoqExecutionState, new string[] { "names" });
            ScriptParameterBinder.ValidateMembershipCollection(paramNames, "names");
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
                        string name = ko3iko.Name;
                        if (((((bool?)((((bool?)Musoq.Runtime.Operators.SqlIn(name, membershipValue => (membershipValue switch
                        {
                            "Alice" or "Bob" or "Cara" or "Dora" or "Eve" or "Fay" or "Gina" or "Hana" or "Ivy" or "Jill" or "Kara" or "Liam" or "Mona" or "Nora" or "Owen" or "Pia" or "Quin" or "Rita" or "Sara" or "Tara" => true,
                            _ => false

                        }), false)) switch
                        {
                            false => (bool?)false,
                            true => (bool?)(bool?)(!EvaluationHelper.CollectionParameterMembership<string>(name, paramNames)),
                            _ => (bool?)(bool?)(!EvaluationHelper.CollectionParameterMembership<string>(name, paramNames)) & (bool?)null

                        }))) switch
                        {
                            false => (bool?)false,
                            true => (bool?)(Array.IndexOf(__inSet_compiled_0, name) >= 0),
                            _ => (bool?)(Array.IndexOf(__inSet_compiled_0, name) >= 0) & (bool?)null

                        })) == true)
                        {
                            yield return new ResultRow0(name);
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
            var paramNames = ScriptParameterBinder.GetRequiredCollection<string>(__musoqExecutionState, "names");
            ScriptParameterBinder.ValidateNoUnknownParameters(__musoqExecutionState, new string[] { "names" });
            ScriptParameterBinder.ValidateMembershipCollection(paramNames, "names");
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
                        string name = ko3iko.Name;
                        if (((((bool?)((((bool?)Musoq.Runtime.Operators.SqlIn(name, membershipValue => (membershipValue switch
                        {
                            "Alice" or "Bob" or "Cara" or "Dora" or "Eve" or "Fay" or "Gina" or "Hana" or "Ivy" or "Jill" or "Kara" or "Liam" or "Mona" or "Nora" or "Owen" or "Pia" or "Quin" or "Rita" or "Sara" or "Tara" => true,
                            _ => false

                        }), false)) switch
                        {
                            false => (bool?)false,
                            true => (bool?)(bool?)(!EvaluationHelper.CollectionParameterMembership<string>(name, paramNames)),
                            _ => (bool?)(bool?)(!EvaluationHelper.CollectionParameterMembership<string>(name, paramNames)) & (bool?)null

                        }))) switch
                        {
                            false => (bool?)false,
                            true => (bool?)(Array.IndexOf(__inSet_compiled_0, name) >= 0),
                            _ => (bool?)(Array.IndexOf(__inSet_compiled_0, name) >= 0) & (bool?)null

                        })) == true)
                        {
                            yield return new ResultRow0(name);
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
            public ResultRow0(string __value0)
            {
                Name = __value0;
            }

            public override int Count => 1;
            public string Name { get; }

            public override T GetValue<T>(int columnIndex) => columnIndex switch
            {
                0 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, string>(this.Name),
                _ => throw new ArgumentOutOfRangeException(nameof(columnIndex))
            };
            public override void VisitColumns<TVisitor>(ref TVisitor visitor)
            {
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(0, this.Name, ref visitor);
            }
        }
    }
}
