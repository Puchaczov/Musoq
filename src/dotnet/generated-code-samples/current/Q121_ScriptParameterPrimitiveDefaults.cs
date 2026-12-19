// === Parsed Query ===
/*
param(
                  flag: bool = true,
                  code: char = 'x',
                  limit: int? = null,
                  id: guid = '2ffcf6fa-3369-4300-946a-bb131a037985',
                  created: datetime = '2024-01-02T03:04:05.0000000Z')
              select $flag, $code, $limit, $id, $created
              from #A.entities()
*/

// === Logical Plan ===
/*
MultiStatement
  Project [$flag as $flag, $code as $code, $limit as $limit, $id as $id, $created as $created]
    SchemaScan [#A.entities() as ko3iko]
*/

// === Physical Plan ===
/*
PhysicalMultiStatement
  PhysicalProject [$flag as $flag, $code as $code, $limit as $limit, $id as $id, $created as $created]
    PhysicalSchemaScan [#A.entities() as ko3iko]
*/

// === Execution Plan ===
/*
ExecutionPlan [compiled]
  Shapes
    SourceEntity [ko3iko: BasicEntity]
      Name: string <- property Name
      City: string <- property City
      Country: string <- property Country
      Population: decimal <- property Population
      Self: BasicEntity <- property Self
      Money: decimal <- property Money
      Month: string <- property Month
      Time: DateTime <- property Time
      Id: int <- property Id
      NullableValue: int? <- property NullableValue
      Array: int[] <- property Array
      Other: BasicEntity <- property Other
      Dictionary: Dictionary<string, string> <- property Dictionary
      Children: BasicEntity[] <- property Children
    Generated [ResultRow0]
      $flag: bool <- field _flag
      $code: char <- field _code
      $limit: int? <- field _limit
      $id: Guid <- field _id
      $created: DateTime <- field _created

  Body
    PhaseBoundary [Begin]
    PhaseBoundary [From]
    SourceScan [ko3iko: BasicEntity] -> ko3ikoRows
    CreateShapeRows [result: ResultRow0 from ResultRow0]
    PhaseBoundary [Select]
    ChunkedForEach [ko3iko in ko3ikoRows]
      AppendShape [result <- ResultRow0($flag: $flag, $code: $code, $limit: $limit, $id: $id, $created: $created)]
    ReturnRows [result: ResultRow0 <- ResultRow0]
*/

// === Generated C# ===

// === SyntaxTree:  ===
namespace GeneratedSample_Q121_ScriptParameterPrimitiveDefaults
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
            new Column("$flag", typeof(bool), 0),
            new Column("$code", typeof(char), 1),
            new Column("$limit", typeof(int?), 2),
            new Column("$id", typeof(Guid), 3),
            new Column("$created", typeof(DateTime), 4)
        };
        private static readonly IReadOnlyCollection<ISchemaColumn> __schemaColumns_compiled_ko3iko_0 = Array.AsReadOnly(new ISchemaColumn[] { new Column("Name", typeof(string), 0), new Column("City", typeof(string), 1), new Column("Country", typeof(string), 2), new Column("Population", typeof(decimal), 3), new Column("Self", typeof(Musoq.Evaluator.Tests.Schema.Basic.BasicEntity), 4), new Column("Money", typeof(decimal), 5), new Column("Month", typeof(string), 6), new Column("Time", typeof(DateTime), 7), new Column("Id", typeof(int), 8), new Column("NullableValue", typeof(int?), 9), new Column("Array", typeof(int[]), 10), new Column("Other", typeof(Musoq.Evaluator.Tests.Schema.Basic.BasicEntity), 11), new Column("Dictionary", typeof(Dictionary<string, string>), 12), new Column("Children", typeof(Musoq.Evaluator.Tests.Schema.Basic.BasicEntity[]), 13) });
        public ILogger Logger { get; set; }
        public IReadOnlyList<ScriptParameterContract> ParameterContracts { get; } = new ScriptParameterContract[]
        {
            new ScriptParameterContract("flag", "bool", "bool", typeof(bool), false, false, null, null, true, ScriptParameterDefaultKind.Literal, true),
            new ScriptParameterContract("code", "char", "char", typeof(char), false, false, null, null, true, ScriptParameterDefaultKind.Literal, 'x'),
            new ScriptParameterContract("limit", "int?", "int?", typeof(int?), true, false, null, null, true, ScriptParameterDefaultKind.Null, null),
            new ScriptParameterContract("id", "guid", "guid", typeof(Guid), false, false, null, null, true, ScriptParameterDefaultKind.Literal, new Guid("2ffcf6fa-3369-4300-946a-bb131a037985")),
            new ScriptParameterContract("created", "datetime", "datetime", typeof(DateTime), false, false, null, null, true, ScriptParameterDefaultKind.Literal, new DateTime(638397614450000000L, DateTimeKind.Utc))
        };
        public IReadOnlyList<ScriptParameterDefinition> ParameterDefinitions { get; } = new ScriptParameterDefinition[]
        {
            new ScriptParameterDefinition(new ScriptParameterContract("flag", "bool", "bool", typeof(bool), false, false, null, null, true, ScriptParameterDefaultKind.Literal, true)),
            new ScriptParameterDefinition(new ScriptParameterContract("code", "char", "char", typeof(char), false, false, null, null, true, ScriptParameterDefaultKind.Literal, 'x')),
            new ScriptParameterDefinition(new ScriptParameterContract("limit", "int?", "int?", typeof(int?), true, false, null, null, true, ScriptParameterDefaultKind.Null, null)),
            new ScriptParameterDefinition(new ScriptParameterContract("id", "guid", "guid", typeof(Guid), false, false, null, null, true, ScriptParameterDefaultKind.Literal, new Guid("2ffcf6fa-3369-4300-946a-bb131a037985"))),
            new ScriptParameterDefinition(new ScriptParameterContract("created", "datetime", "datetime", typeof(DateTime), false, false, null, null, true, ScriptParameterDefaultKind.Literal, new DateTime(638397614450000000L, DateTimeKind.Utc)))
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
            return ComputeRows_compiled_0(queryContext.Provider!, queryContext.SourceRuntimeSettingsBySourceContextId, queryContext.SourceExecutionPlans, queryContext.Logger!, queryContext);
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
            QueryProgressEventHandler OnQueryProgress = queryContext.QueryProgress;
            var __musoqExecutionState = ExecutionState.Capture(queryContext.TypedParameters);
            var paramFlag = ScriptParameterBinder.GetOptional<bool>(__musoqExecutionState, "flag", true);
            var paramCode = ScriptParameterBinder.GetOptional<char>(__musoqExecutionState, "code", 'x');
            var paramLimit = ScriptParameterBinder.GetOptionalNullable<int>(__musoqExecutionState, "limit", default(int?));
            var paramId = ScriptParameterBinder.GetOptional<Guid>(__musoqExecutionState, "id", new Guid("2ffcf6fa-3369-4300-946a-bb131a037985"));
            var paramCreated = ScriptParameterBinder.GetOptional<DateTime>(__musoqExecutionState, "created", new DateTime(638397614450000000L, DateTimeKind.Utc));
            ScriptParameterBinder.ValidateNoUnknownParameters(__musoqExecutionState, new string[] { "flag", "code", "limit", "id", "created" });
            try
            {
                OnPhaseChanged("compiled", QueryPhase.Begin);
                OnPhaseChanged("compiled", QueryPhase.From);
                var __ko3ikoSchema = provider.GetSchema("#A");
                var ko3ikoRowsSource = SourceInvocation<Musoq.Evaluator.Tests.Schema.Basic.BasicEntity>.Open(__ko3ikoSchema, "entities", new SourceExecutionContext("ko3iko:1", sourceExecutionPlans["ko3iko:1"], token, __schemaColumns_compiled_ko3iko_0, sourceRuntimeSettingsBySourceContextId["ko3iko:1"], logger, OnDataSourceProgress) { WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["ko3iko:1"].Identity) }, global::Musoq.Schema.SourceArguments.Empty);
                var ko3ikoRows = QueryProgressRuntime.ReadChunksAsync(ko3ikoRowsSource, queryContext, "ko3iko:1");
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
                        yield return new ResultRow0(paramFlag, paramCode, paramLimit, paramId, paramCreated);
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

        private IEnumerable<ResultRow0> ComputeRows_compiled_0(ISchemaProvider provider, IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> sourceRuntimeSettingsBySourceContextId, IReadOnlyDictionary<string, SourceExecutionPlan> sourceExecutionPlans, ILogger logger, QueryRunContext queryContext)
        {
            var token = queryContext.CancellationToken;
            var __musoqProgressContext = queryContext.QueryProgress == null ? null : queryContext;
            Action<string, QueryPhase> OnPhaseChanged = queryContext.NotifyPhaseChanged;
            DataSourceEventHandler OnDataSourceProgress = queryContext.NotifyDataSourceProgress;
            QueryProgressEventHandler OnQueryProgress = queryContext.QueryProgress;
            var __musoqExecutionState = ExecutionState.Capture(queryContext.TypedParameters);
            var paramFlag = ScriptParameterBinder.GetOptional<bool>(__musoqExecutionState, "flag", true);
            var paramCode = ScriptParameterBinder.GetOptional<char>(__musoqExecutionState, "code", 'x');
            var paramLimit = ScriptParameterBinder.GetOptionalNullable<int>(__musoqExecutionState, "limit", default(int?));
            var paramId = ScriptParameterBinder.GetOptional<Guid>(__musoqExecutionState, "id", new Guid("2ffcf6fa-3369-4300-946a-bb131a037985"));
            var paramCreated = ScriptParameterBinder.GetOptional<DateTime>(__musoqExecutionState, "created", new DateTime(638397614450000000L, DateTimeKind.Utc));
            ScriptParameterBinder.ValidateNoUnknownParameters(__musoqExecutionState, new string[] { "flag", "code", "limit", "id", "created" });
            OnPhaseChanged("compiled", QueryPhase.Begin);
            OnPhaseChanged("compiled", QueryPhase.From);
            var __ko3ikoSchema = provider.GetSchema("#A");
            var ko3ikoRowsSource = SourceInvocation<Musoq.Evaluator.Tests.Schema.Basic.BasicEntity>.Open(__ko3ikoSchema, "entities", new SourceExecutionContext("ko3iko:1", sourceExecutionPlans["ko3iko:1"], token, __schemaColumns_compiled_ko3iko_0, sourceRuntimeSettingsBySourceContextId["ko3iko:1"], logger, OnDataSourceProgress) { WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["ko3iko:1"].Identity) }, global::Musoq.Schema.SourceArguments.Empty);
            var ko3ikoRows = __musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Evaluator.Tests.Schema.Basic.BasicEntity>(ko3ikoRowsSource.Chunks, __musoqProgressContext, "ko3iko:1") : ko3ikoRowsSource.Chunks;
            var __musoqTableSourceRows = ko3ikoRows;
            OnPhaseChanged("compiled", QueryPhase.Select);
            return new QueryEnumerable<ResultRow0>((_) => TableProjectionRows.ProjectRowsSerial<Musoq.Evaluator.Tests.Schema.Basic.BasicEntity, ResultRow0>(__musoqTableSourceRows, (ko3iko) => new ResultRow0(paramFlag, paramCode, paramLimit, paramId, paramCreated), token), token, onCompleted: () =>
            {
                try
                {
                    __musoqProgressContext?.CompleteQueryProgress();
                }
                finally
                {
                    OnPhaseChanged("compiled", QueryPhase.End);
                }
            }, onException: (Exception _) =>
            {
                try
                {
                    __musoqProgressContext?.CompleteQueryProgress();
                }
                finally
                {
                    OnPhaseChanged("compiled", QueryPhase.End);
                }
            }, onDisposed: () =>
            {
                try
                {
                    __musoqProgressContext?.CompleteQueryProgress();
                }
                finally
                {
                    OnPhaseChanged("compiled", QueryPhase.End);
                }
            });
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        private void OnDataSourceProgress(object sender, DataSourceEventArgs e)
        {
            DataSourceProgress?.Invoke(this, e);
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        private void OnPhaseChanged(string queryId, QueryPhase phase)
        {
            PhaseChanged?.Invoke(this, new QueryPhaseEventArgs(queryId, phase));
        }

        private sealed class ResultRow0 : Row
        {
            public ResultRow0(bool __value0, char __value1, int? __value2, Guid __value3, DateTime __value4)
            {
                _flag = __value0;
                _code = __value1;
                _limit = __value2;
                _id = __value3;
                _created = __value4;
            }

            public override int Count => 5;
            public char _code { get; private set; }
            public DateTime _created { get; private set; }
            public bool _flag { get; private set; }
            public Guid _id { get; private set; }
            public int? _limit { get; private set; }

            public override void AssignValue<T>(int columnNumber, T value)
            {
                global::Musoq.Runtime.Tables.TypedColumnRead.Discard<T>(columnNumber switch
                {
                    0 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, bool>(this._flag = global::Musoq.Runtime.Tables.TypedColumnRead.Read<bool, T>(value)),
                    1 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, char>(this._code = global::Musoq.Runtime.Tables.TypedColumnRead.Read<char, T>(value)),
                    2 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int?>(this._limit = global::Musoq.Runtime.Tables.TypedColumnRead.Read<int?, T>(value)),
                    3 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, Guid>(this._id = global::Musoq.Runtime.Tables.TypedColumnRead.Read<Guid, T>(value)),
                    4 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, DateTime>(this._created = global::Musoq.Runtime.Tables.TypedColumnRead.Read<DateTime, T>(value)),
                    _ => throw new ArgumentOutOfRangeException(nameof(columnNumber))
                });
            }

            public override T GetValue<T>(int columnIndex) => columnIndex switch
            {
                0 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, bool>(this._flag),
                1 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, char>(this._code),
                2 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int?>(this._limit),
                3 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, Guid>(this._id),
                4 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, DateTime>(this._created),
                _ => throw new ArgumentOutOfRangeException(nameof(columnIndex))
            };
            public override bool HasColumn(string name) => name switch
            {
                "$flag" => true,
                "_flag" => true,
                "$code" => true,
                "_code" => true,
                "$limit" => true,
                "_limit" => true,
                "$id" => true,
                "_id" => true,
                "$created" => true,
                "_created" => true,
                _ => false

            };
            public override void VisitColumns<TVisitor>(ref TVisitor visitor)
            {
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(0, this._flag, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(1, this._code, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(2, this._limit, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(3, this._id, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(4, this._created, ref visitor);
            }
        }
    }
}
