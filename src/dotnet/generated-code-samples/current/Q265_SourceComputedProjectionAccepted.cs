// === Parsed Query ===
/*
select r.Id::long * 2 as Value from #computedtest.rows() r
*/

// === Logical Plan ===
/*
MultiStatement
  Project [(r.Id::Int64 * 2) as Value]
    SchemaScan [#computedtest.rows() as r]
*/

// === Physical Plan ===
/*
PhysicalMultiStatement
  PhysicalProject [r.__computed0 as Value]
    PhysicalSchemaScan [#computedtest.rows() as r] [query-row:ReadonlyStruct;lifetime=ScanLocal;shape=07896FBAFF5294B64E5BE7A05B23E528181DB2C3BEB9E23CB7B008C7F56E9FF1]
*/

// === Execution Plan ===
/*
ExecutionPlan [compiled]
  Shapes
    Generated [QueryRow_07896FBAFF52_S]
      __computed0: long? <- field Field0
    Generated [ResultRow0]
      Value: long? <- field Value

  Body
    PhaseBoundary [Begin]
    PhaseBoundary [From]
    SourceScan [r: QueryRow_07896FBAFF52_S] -> rRows [query-row:ReadonlyStruct;lifetime=ScanLocal;shape=07896FBAFF5294B64E5BE7A05B23E528181DB2C3BEB9E23CB7B008C7F56E9FF1]
    BeginResult [result: ResultRow0 from ResultRow0]
    PhaseBoundary [Select]
    ChunkedForEach [r in rRows]
      EmitRow [result <- ResultRow0(Value: r.__computed0)]
    CompleteResult [result: ResultRow0 <- ResultRow0]
*/

// === Generated C# ===

// === SyntaxTree:  ===
namespace GeneratedSample_Q265_SourceComputedProjectionAccepted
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
            new Column("Value", typeof(long?), 0)
        };
        private static readonly QueryRowShape __queryRowShape_07896FBAFF52 = new QueryRowShape(new QueryRowField[] { QueryRowField.ForComputedProjection(0, new SourceComputedProjection("__computed0", new SourceScalarBinary(SourceScalarBinaryOperator.Multiply, new SourceScalarCast(new SourceScalarColumn("Id", typeof(int)), typeof(long?)), new SourceScalarLiteral((int)2, typeof(int)), typeof(long?)), typeof(long?))) });
        private static readonly IReadOnlyCollection<ISchemaColumn> __schemaColumns_compiled_r_0 = Array.AsReadOnly(new ISchemaColumn[] { });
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
                var __rSchema = provider.GetSchema("#computedtest");
                var __rSchemaQueryRows = __rSchema as Musoq.Schema.IQueryScopedRowSourceSchema ?? throw new InvalidOperationException("Source '#computedtest.rows' advertised QueryScopedRows but its runtime schema does not implement IQueryScopedRowSourceSchema (shape 07896FBAFF5294B64E5BE7A05B23E528181DB2C3BEB9E23CB7B008C7F56E9FF1).");
                var rRowsSource = QuerySourceInvocation<QueryRow_07896FBAFF52_S, QueryRowMaterializer_07896FBAFF52_S>.Open(__rSchemaQueryRows, "rows", new QueryScopedRowSourceRequest(new SourceExecutionContext("r:1", sourceExecutionPlans["r:1"], token, __schemaColumns_compiled_r_0, sourceRuntimeSettingsBySourceContextId["r:1"], logger, OnDataSourceProgress) { WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["r:1"].Identity) }, __queryRowShape_07896FBAFF52), global::Musoq.Schema.SourceArguments.Empty);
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
                        yield return new ResultRow0(r.Field0);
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
                var __rSchema = provider.GetSchema("#computedtest");
                var __rSchemaQueryRows = __rSchema as Musoq.Schema.IQueryScopedRowSourceSchema ?? throw new InvalidOperationException("Source '#computedtest.rows' advertised QueryScopedRows but its runtime schema does not implement IQueryScopedRowSourceSchema (shape 07896FBAFF5294B64E5BE7A05B23E528181DB2C3BEB9E23CB7B008C7F56E9FF1).");
                var rRowsSource = QuerySourceInvocation<QueryRow_07896FBAFF52_S, QueryRowMaterializer_07896FBAFF52_S>.Open(__rSchemaQueryRows, "rows", new QueryScopedRowSourceRequest(new SourceExecutionContext("r:1", sourceExecutionPlans["r:1"], token, __schemaColumns_compiled_r_0, sourceRuntimeSettingsBySourceContextId["r:1"], logger, OnDataSourceProgress) { WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["r:1"].Identity) }, __queryRowShape_07896FBAFF52), global::Musoq.Schema.SourceArguments.Empty);
                var rRows = __musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<QueryRow_07896FBAFF52_S>(rRowsSource.Chunks, __musoqProgressContext, "r:1") : rRowsSource.Chunks;
                OnPhaseChanged("compiled", QueryPhase.Select);
                foreach (var rChunk in rRows)
                {
                    var rChunkView = rChunk as global::Musoq.Schema.DataSources.RowChunk<QueryRow_07896FBAFF52_S>;
                    var rChunkStorage = rChunkView is null ? rChunk : rChunkView.Source;
                    var rChunkOffset = rChunkView is null ? 0 : rChunkView.Offset;
                    var rChunkArray = rChunkStorage as QueryRow_07896FBAFF52_S[];
                    for (int rIndex = 0, rIndexCount = rChunk.Count; rIndex < rIndexCount; ++rIndex)
                    {
                        if ((rIndex & 1023) == 0)
                        {
                            token.ThrowIfCancellationRequested();
                        }

                        var r = (rChunkArray != null ? rChunkArray[rChunkOffset + rIndex] : rChunkStorage[rChunkOffset + rIndex]);
                        yield return new ResultRow0(r.Field0);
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

        private readonly struct QueryRowMaterializer_07896FBAFF52_S : IQueryRowMaterializer<QueryRow_07896FBAFF52_S>
        {
            public static QueryRow_07896FBAFF52_S Materialize<TReader>(scoped ref TReader reader)
                where TReader : IQuerySourceFieldReader, allows ref struct => new QueryRow_07896FBAFF52_S(reader.Read<long?>(0));
        }

        private readonly struct QueryRow_07896FBAFF52_S
        {
            public QueryRow_07896FBAFF52_S(long? Field0)
            {
                this.Field0 = Field0;
            }

            public long? Field0 { get; }
        }

        private sealed class ResultRow0 : Row
        {
            public ResultRow0(long? __value0)
            {
                Value = __value0;
            }

            public override int Count => 1;
            public long? Value { get; }

            public override T GetValue<T>(int columnIndex) => columnIndex switch
            {
                0 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, long?>(this.Value),
                _ => throw new ArgumentOutOfRangeException(nameof(columnIndex))
            };
            public override void VisitColumns<TVisitor>(ref TVisitor visitor)
            {
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(0, this.Value, ref visitor);
            }
        }
    }
}
