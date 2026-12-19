// === Parsed Query ===
/*
select r.G0, r.G1, r.G2, r.G3, r.G4 from #queryrowsample.rows() r
*/

// === Logical Plan ===
/*
MultiStatement
  Project [r.G0 as G0, r.G1 as G1, r.G2 as G2, r.G3 as G3, r.G4 as G4]
    SchemaScan [#queryrowsample.rows() as r]
*/

// === Physical Plan ===
/*
PhysicalMultiStatement
  PhysicalProject [r.G0 as G0, r.G1 as G1, r.G2 as G2, r.G3 as G3, r.G4 as G4]
    PhysicalSchemaScan [#queryrowsample.rows() as r] [query-row:SealedClass;lifetime=ScanLocal;shape=6E1D0F850A2AD7C597621B1B88BC470C0060AD247292C3330E7444134969BE64]
*/

// === Execution Plan ===
/*
ExecutionPlan [compiled]
  Shapes
    Generated [QueryRow_6E1D0F850A2A_C]
      G0: Guid <- field Field0
      G1: Guid <- field Field1
      G2: Guid <- field Field2
      G3: Guid <- field Field3
      G4: Guid <- field Field4
    Generated [ResultRow0]
      G0: Guid <- field G0
      G1: Guid <- field G1
      G2: Guid <- field G2
      G3: Guid <- field G3
      G4: Guid <- field G4

  Body
    PhaseBoundary [Begin]
    PhaseBoundary [From]
    SourceScan [r: QueryRow_6E1D0F850A2A_C] -> rRows [query-row:SealedClass;lifetime=ScanLocal;shape=6E1D0F850A2AD7C597621B1B88BC470C0060AD247292C3330E7444134969BE64]
    CreateShapeRows [result: ResultRow0 from ResultRow0]
    PhaseBoundary [Select]
    ChunkedForEach [r in rRows]
      AppendShape [result <- ResultRow0(G0: r.G0, G1: r.G1, G2: r.G2, G3: r.G3, G4: r.G4)]
    ReturnRows [result: ResultRow0 <- ResultRow0]
*/

// === Generated C# ===

// === SyntaxTree:  ===
namespace GeneratedSample_Q238_QueryRowSealedClass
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
            new Column("G0", typeof(Guid), 0),
            new Column("G1", typeof(Guid), 1),
            new Column("G2", typeof(Guid), 2),
            new Column("G3", typeof(Guid), 3),
            new Column("G4", typeof(Guid), 4)
        };
        private static readonly QueryRowShape __queryRowShape_6E1D0F850A2A = new QueryRowShape(new QueryRowField[] { new QueryRowField(0, 0, "G0", typeof(Guid), false), new QueryRowField(1, 1, "G1", typeof(Guid), false), new QueryRowField(2, 2, "G2", typeof(Guid), false), new QueryRowField(3, 3, "G3", typeof(Guid), false), new QueryRowField(4, 4, "G4", typeof(Guid), false) });
        private static readonly IReadOnlyCollection<ISchemaColumn> __schemaColumns_compiled_r_0 = Array.AsReadOnly(new ISchemaColumn[] { new Column("G0", typeof(Guid), 0), new Column("G1", typeof(Guid), 1), new Column("G2", typeof(Guid), 2), new Column("G3", typeof(Guid), 3), new Column("G4", typeof(Guid), 4) });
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
            ScriptParameterBinder.ValidateNoUnknownParameters(__musoqExecutionState, Array.Empty<string>());
            try
            {
                OnPhaseChanged("compiled", QueryPhase.Begin);
                OnPhaseChanged("compiled", QueryPhase.From);
                var __rSchema = provider.GetSchema("#queryrowsample");
                var __rSchemaQueryRows = __rSchema as Musoq.Schema.IQueryScopedRowSourceSchema ?? throw new InvalidOperationException("Source '#queryrowsample.rows' advertised QueryScopedRows but its runtime schema does not implement IQueryScopedRowSourceSchema (shape 6E1D0F850A2AD7C597621B1B88BC470C0060AD247292C3330E7444134969BE64).");
                var rRowsSource = QuerySourceInvocation<QueryRow_6E1D0F850A2A_C, QueryRowMaterializer_6E1D0F850A2A_C>.Open(__rSchemaQueryRows, "rows", new QueryScopedRowSourceRequest(new SourceExecutionContext("r:1", sourceExecutionPlans["r:1"], token, __schemaColumns_compiled_r_0, sourceRuntimeSettingsBySourceContextId["r:1"], logger, OnDataSourceProgress) { WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["r:1"].Identity) }, __queryRowShape_6E1D0F850A2A), global::Musoq.Schema.SourceArguments.Empty);
                var rRows = QueryProgressRuntime.ReadChunksAsync(rRowsSource, queryContext, "r:1");
                OnPhaseChanged("compiled", QueryPhase.Select);
                await foreach (var rChunk in rRows.ConfigureAwait(false))
                {
                    for (int rIndex = 0, rIndexCount = rChunk.Count; rIndex < rIndexCount; ++rIndex)
                    {
                        if ((rIndex & 1023) == 0)
                        {
                            token.ThrowIfCancellationRequested();
                        }

                        var r = rChunk[rIndex];
                        yield return new ResultRow0(r.Field0, r.Field1, r.Field2, r.Field3, r.Field4);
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
            ScriptParameterBinder.ValidateNoUnknownParameters(__musoqExecutionState, Array.Empty<string>());
            OnPhaseChanged("compiled", QueryPhase.Begin);
            OnPhaseChanged("compiled", QueryPhase.From);
            var __rSchema = provider.GetSchema("#queryrowsample");
            var __rSchemaQueryRows = __rSchema as Musoq.Schema.IQueryScopedRowSourceSchema ?? throw new InvalidOperationException("Source '#queryrowsample.rows' advertised QueryScopedRows but its runtime schema does not implement IQueryScopedRowSourceSchema (shape 6E1D0F850A2AD7C597621B1B88BC470C0060AD247292C3330E7444134969BE64).");
            var rRowsSource = QuerySourceInvocation<QueryRow_6E1D0F850A2A_C, QueryRowMaterializer_6E1D0F850A2A_C>.Open(__rSchemaQueryRows, "rows", new QueryScopedRowSourceRequest(new SourceExecutionContext("r:1", sourceExecutionPlans["r:1"], token, __schemaColumns_compiled_r_0, sourceRuntimeSettingsBySourceContextId["r:1"], logger, OnDataSourceProgress) { WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["r:1"].Identity) }, __queryRowShape_6E1D0F850A2A), global::Musoq.Schema.SourceArguments.Empty);
            var rRows = __musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<QueryRow_6E1D0F850A2A_C>(rRowsSource.Chunks, __musoqProgressContext, "r:1") : rRowsSource.Chunks;
            var __musoqTableSourceRows = rRows;
            OnPhaseChanged("compiled", QueryPhase.Select);
            return new QueryEnumerable<ResultRow0>((_) => TableProjectionRows.ProjectRowsSerial<QueryRow_6E1D0F850A2A_C, ResultRow0>(__musoqTableSourceRows, (r) => new ResultRow0(r.Field0, r.Field1, r.Field2, r.Field3, r.Field4), token), token, onCompleted: () =>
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

        private readonly struct QueryRowMaterializer_6E1D0F850A2A_C : IQueryRowMaterializer<QueryRow_6E1D0F850A2A_C>
        {
            public static QueryRow_6E1D0F850A2A_C Materialize<TReader>(scoped ref TReader reader)
                where TReader : IQuerySourceFieldReader, allows ref struct => new QueryRow_6E1D0F850A2A_C(reader.Read<Guid>(0), reader.Read<Guid>(1), reader.Read<Guid>(2), reader.Read<Guid>(3), reader.Read<Guid>(4));
        }

        private sealed class QueryRow_6E1D0F850A2A_C
        {
            public QueryRow_6E1D0F850A2A_C(Guid __value0, Guid __value1, Guid __value2, Guid __value3, Guid __value4)
            {
                Field0 = __value0;
                Field1 = __value1;
                Field2 = __value2;
                Field3 = __value3;
                Field4 = __value4;
            }

            public Guid Field0 { get; }
            public Guid Field1 { get; }
            public Guid Field2 { get; }
            public Guid Field3 { get; }
            public Guid Field4 { get; }
        }

        private sealed class ResultRow0 : Row
        {
            public ResultRow0(Guid __value0, Guid __value1, Guid __value2, Guid __value3, Guid __value4)
            {
                G0 = __value0;
                G1 = __value1;
                G2 = __value2;
                G3 = __value3;
                G4 = __value4;
            }

            public override int Count => 5;
            public Guid G0 { get; private set; }
            public Guid G1 { get; private set; }
            public Guid G2 { get; private set; }
            public Guid G3 { get; private set; }
            public Guid G4 { get; private set; }

            public override void AssignValue<T>(int columnNumber, T value)
            {
                global::Musoq.Runtime.Tables.TypedColumnRead.Discard<T>(columnNumber switch
                {
                    0 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, Guid>(this.G0 = global::Musoq.Runtime.Tables.TypedColumnRead.Read<Guid, T>(value)),
                    1 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, Guid>(this.G1 = global::Musoq.Runtime.Tables.TypedColumnRead.Read<Guid, T>(value)),
                    2 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, Guid>(this.G2 = global::Musoq.Runtime.Tables.TypedColumnRead.Read<Guid, T>(value)),
                    3 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, Guid>(this.G3 = global::Musoq.Runtime.Tables.TypedColumnRead.Read<Guid, T>(value)),
                    4 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, Guid>(this.G4 = global::Musoq.Runtime.Tables.TypedColumnRead.Read<Guid, T>(value)),
                    _ => throw new ArgumentOutOfRangeException(nameof(columnNumber))});
            }

            public override T GetValue<T>(int columnIndex) => columnIndex switch
            {
                0 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, Guid>(this.G0),
                1 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, Guid>(this.G1),
                2 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, Guid>(this.G2),
                3 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, Guid>(this.G3),
                4 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, Guid>(this.G4),
                _ => throw new ArgumentOutOfRangeException(nameof(columnIndex))};
            public override bool HasColumn(string name) => name switch
            {
                "G0" => true,
                "G1" => true,
                "G2" => true,
                "G3" => true,
                "G4" => true,
                _ => false
            };
            public override void VisitColumns<TVisitor>(ref TVisitor visitor)
            {
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(0, this.G0, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(1, this.G1, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(2, this.G2, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(3, this.G3, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(4, this.G4, ref visitor);
            }
        }
    }
}
