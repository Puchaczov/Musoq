// === Parsed Query ===
/*
select o.Kind, o.Value, o.Count
from #inputs.overloaded(42.5) o
*/

// === Logical Plan ===
/*
MultiStatement
  Project [o.Kind as Kind, o.Value as Value, o.Count as Count]
    SchemaScan [#inputs.overloaded(42,5) as o]
*/

// === Physical Plan ===
/*
PhysicalMultiStatement
  PhysicalProject [o.Kind as Kind, o.Value as Value, o.Count as Count]
    PhysicalSchemaScan [#inputs.overloaded(42,5) as o]
*/

// === Execution Plan ===
/*
ExecutionPlan [compiled]
  Shapes
    SourceEntity [o: OverloadRow]
      Kind: string <- property Kind
      Value: int <- property Value
      Count: int <- property Count
    Generated [ResultRow0]
      Kind: string <- field Kind
      Value: int <- field Value
      Count: int <- field Count_

  Body
    PhaseBoundary [Begin]
    PhaseBoundary [From]
    SourceScan [o: OverloadRow] -> oRows
    BeginResult [result: ResultRow0 from ResultRow0]
    PhaseBoundary [Select]
    ChunkedForEach [o in oRows]
      EmitRow [result <- ResultRow0(Kind: o.Kind, Value: o.Value, Count: o.Count)]
    CompleteResult [result: ResultRow0 <- ResultRow0]
*/

// === Generated C# ===

// === SyntaxTree:  ===
namespace GeneratedSample_Q354_StructuredNumericOverload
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
            new Column("Kind", typeof(string), 0),
            new Column("Value", typeof(int), 1),
            new Column("Count", typeof(int), 2)
        };
        private static readonly IReadOnlyCollection<ISchemaColumn> __schemaColumns_compiled_o_0 = Array.AsReadOnly(new ISchemaColumn[] { new Column("Kind", typeof(string), 0), new Column("Value", typeof(int), 1), new Column("Count", typeof(int), 2) });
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
                var __oSchema = provider.GetSchema("#inputs");
                var oRowsSourceContext = new SourceExecutionContext("o:1", sourceExecutionPlans["o:1"], token, __schemaColumns_compiled_o_0, sourceRuntimeSettingsBySourceContextId["o:1"], logger, OnDataSourceProgress)
                {
                    WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["o:1"].Identity)
                };
                Musoq.Schema.DataSources.RowSource<Musoq.Examples.DataSources.StructuredInputs.OverloadRow> oRowsSource;
                try
                {
                    Musoq.Examples.DataSources.StructuredInputs.OverloadSource oRowsSourceInstance = new Musoq.Examples.DataSources.StructuredInputs.OverloadSource(__musoqCheckStructural_cd6a9f347ba8495b(42.5m, token), oRowsSourceContext);
                    oRowsSource = DataSourceLifecycle.OpenTypedRowSource<Musoq.Examples.DataSources.StructuredInputs.OverloadSource, Musoq.Examples.DataSources.StructuredInputs.OverloadRow>(__oSchema, "overloaded", oRowsSourceInstance, oRowsSourceContext, "#inputs", "o", "o:1");
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch (global::Musoq.Schema.Exceptions.DataSourceLifecycleException)
                {
                    throw;
                }
                catch (Exception exception)
                {
                    throw global::Musoq.Schema.Exceptions.DataSourceLifecycleException.ForOpen("#inputs", "overloaded", "o", "o:1", exception);
                }

                var oRows = QueryProgressRuntime.ReadChunksAsync(oRowsSource, queryContext, "o:1");
                OnPhaseChanged("compiled", QueryPhase.Select);
                await foreach (var oChunk in oRows.ConfigureAwait(false))
                {
                    for (int oIndex = 0, oIndexCount = oChunk.Count; oIndex < oIndexCount; ++oIndex)
                    {
                        if ((oIndex & 1023) == 0)
                        {
                            token.ThrowIfCancellationRequested();
                        }

                        var o = oChunk[oIndex];
                        yield return new ResultRow0(o.Kind, o.Value, o.Count);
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
                var __oSchema = provider.GetSchema("#inputs");
                var oRowsSourceContext = new SourceExecutionContext("o:1", sourceExecutionPlans["o:1"], token, __schemaColumns_compiled_o_0, sourceRuntimeSettingsBySourceContextId["o:1"], logger, OnDataSourceProgress)
                {
                    WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["o:1"].Identity)
                };
                Musoq.Schema.DataSources.RowSource<Musoq.Examples.DataSources.StructuredInputs.OverloadRow> oRowsSource;
                try
                {
                    Musoq.Examples.DataSources.StructuredInputs.OverloadSource oRowsSourceInstance = new Musoq.Examples.DataSources.StructuredInputs.OverloadSource(__musoqCheckStructural_cd6a9f347ba8495b(42.5m, token), oRowsSourceContext);
                    oRowsSource = DataSourceLifecycle.OpenTypedRowSource<Musoq.Examples.DataSources.StructuredInputs.OverloadSource, Musoq.Examples.DataSources.StructuredInputs.OverloadRow>(__oSchema, "overloaded", oRowsSourceInstance, oRowsSourceContext, "#inputs", "o", "o:1");
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch (global::Musoq.Schema.Exceptions.DataSourceLifecycleException)
                {
                    throw;
                }
                catch (Exception exception)
                {
                    throw global::Musoq.Schema.Exceptions.DataSourceLifecycleException.ForOpen("#inputs", "overloaded", "o", "o:1", exception);
                }

                var oRows = __musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Examples.DataSources.StructuredInputs.OverloadRow>(oRowsSource.Chunks, __musoqProgressContext, "o:1") : oRowsSource.Chunks;
                OnPhaseChanged("compiled", QueryPhase.Select);
                foreach (var oChunk in oRows)
                {
                    var oChunkView = oChunk as global::Musoq.Schema.DataSources.RowChunk<Musoq.Examples.DataSources.StructuredInputs.OverloadRow>;
                    var oChunkStorage = oChunkView is null ? oChunk : oChunkView.Source;
                    var oChunkOffset = oChunkView is null ? 0 : oChunkView.Offset;
                    var oChunkArray = oChunkStorage as Musoq.Examples.DataSources.StructuredInputs.OverloadRow[];
                    for (int oIndex = 0, oIndexCount = oChunk.Count; oIndex < oIndexCount; ++oIndex)
                    {
                        if ((oIndex & 1023) == 0)
                        {
                            token.ThrowIfCancellationRequested();
                        }

                        var o = (oChunkArray != null ? oChunkArray[oChunkOffset + oIndex] : oChunkStorage[oChunkOffset + oIndex]);
                        yield return new ResultRow0(o.Kind, o.Value, o.Count);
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

        private static decimal __musoqCheckStructural_cd6a9f347ba8495b(decimal value, System.Threading.CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            long __musoqStructuralNodes = 0L;
            long __musoqStructuralStrings = 0L;
            int __musoqStructuralMaxDepth = 0;
            __musoqStructuralNodes = checked(__musoqStructuralNodes + 1L);
            if (1 > __musoqStructuralMaxDepth)
                __musoqStructuralMaxDepth = 1;
            global::Musoq.Runtime.Helpers.StructuralInputLimitRuntime.ThrowIfExceeded("inline", "o.argument[0]", new global::Musoq.Schema.StructuralInputs.StructuralInputMetrics(__musoqStructuralMaxDepth, __musoqStructuralNodes, __musoqStructuralStrings), 32, 100000L, 67108864L, token, "o:1");
            return value;
        }

        private sealed class ResultRow0 : Row
        {
            public ResultRow0(string __value0, int __value1, int __value2)
            {
                Kind = __value0;
                Value = __value1;
                Count_ = __value2;
            }

            public override int Count => 3;
            public int Count_ { get; }
            public string Kind { get; }
            public int Value { get; }

            public override T GetValue<T>(int columnIndex) => columnIndex switch
            {
                0 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, string>(this.Kind),
                1 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.Value),
                2 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.Count_),
                _ => throw new ArgumentOutOfRangeException(nameof(columnIndex))
            };
            public override void VisitColumns<TVisitor>(ref TVisitor visitor)
            {
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(0, this.Kind, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(1, this.Value, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(2, this.Count_, ref visitor);
            }
        }
    }
}
