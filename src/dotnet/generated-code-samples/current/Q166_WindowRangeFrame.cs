// === Parsed Query ===
/*
select Name, Sum(Population) over (order by Population range between 100 preceding and current row) as RangePopulation from #A.entities()
*/

// === Logical Plan ===
/*
MultiStatement
  Project [ko3iko.Name as Name, WindowRef(0) as RangePopulation]
    Window [Sum(idx:0; order: ko3iko.Population; args: ko3iko.Population; frame: range between 100 preceding and current row)]
      SchemaScan [#A.entities() as ko3iko]
*/

// === Physical Plan ===
/*
PhysicalMultiStatement
  PhysicalProject [ko3iko.Name as Name, WindowRef(0) as RangePopulation]
    PhysicalWindow [Sum(idx:0; order: ko3iko.Population; args: ko3iko.Population; frame: range between 100 preceding and current row)]
      PhysicalMaterialize
        PhysicalSchemaScan [#A.entities() as ko3iko]
*/

// === Execution Plan ===
/*
ExecutionPlan [compiled]
  Shapes
    SourceEntity [ko3iko: BasicEntity]
      Name: string <- property Name
      Population: decimal <- property Population
    Generated [ResultRow0]
      Name: string <- field Name
      RangePopulation: decimal? <- field RangePopulation

  Body
    PhaseBoundary [Begin]
    PhaseBoundary [From]
    SourceScan [ko3iko: BasicEntity] -> ko3ikoRows
    MaterializeChunked [ko3ikoRows -> resultWindowRows]
    ComputeSumWindowKernel[BoundedRows] [resultSums <- resultWindowRows value ko3iko.Population order by ko3iko.Population ASC frame range between 100 preceding and current row] [reuse peer frame] [adaptive peer batch]
    BeginResult [result: ResultRow0 from ResultRow0]
    PhaseBoundary [Select]
    ForEachIndexed [windowIndex, ko3iko in resultWindowRows]
      EmitRow [result <- ResultRow0(Name: ko3iko.Name, RangePopulation: resultSums[windowIndex])]
    CompleteResult [result: ResultRow0 <- ResultRow0]
*/

// === Generated C# ===

// === SyntaxTree:  ===
namespace GeneratedSample_Q166_WindowRangeFrame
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
            new Column("Name", typeof(string), 0),
            new Column("RangePopulation", typeof(decimal?), 1)
        };
        private static readonly IReadOnlyCollection<ISchemaColumn> __schemaColumns_compiled_ko3iko_0 = Array.AsReadOnly(new ISchemaColumn[] { new Column("Name", typeof(string), 0), new Column("Population", typeof(decimal), 1) });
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

        private IEnumerable<ResultRow0> ComputeRows_compiled_0(QueryRunContext queryContext)
        {
            return ComputeShapeRows_compiled_0(queryContext);
        }

        private IEnumerable<ResultRow0> ComputeShapeRows_compiled_0(QueryRunContext queryContext)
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
                var __ko3ikoSchema = provider.GetSchema("#A");
                var ko3ikoRowsSource = SourceInvocation<Musoq.Evaluator.Tests.Schema.Basic.BasicEntity>.Open(__ko3ikoSchema, "entities", new SourceExecutionContext("ko3iko:1", sourceExecutionPlans["ko3iko:1"], token, __schemaColumns_compiled_ko3iko_0, sourceRuntimeSettingsBySourceContextId["ko3iko:1"], logger, OnDataSourceProgress) { WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["ko3iko:1"].Identity) }, global::Musoq.Schema.SourceArguments.Empty);
                var ko3ikoRows = __musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Evaluator.Tests.Schema.Basic.BasicEntity>(ko3ikoRowsSource.Chunks, __musoqProgressContext, "ko3iko:1") : ko3ikoRowsSource.Chunks;
                var resultWindowRows = EvaluationHelper.MaterializeChunkedRowsList(ko3ikoRows);
                var resultSumsOrderKeys = new WindowResultSumsOrderKeysKey[resultWindowRows.Count];
                var resultSumsRangeKeys = new decimal[resultWindowRows.Count];
                for (int windowIndex = 0; windowIndex < resultWindowRows.Count; ++windowIndex)
                {
                    Musoq.Evaluator.Tests.Schema.Basic.BasicEntity ko3iko = resultWindowRows[windowIndex];
                    resultSumsOrderKeys[windowIndex] = new WindowResultSumsOrderKeysKey(ko3iko.Population);
                    resultSumsRangeKeys[windowIndex] = (decimal)resultSumsOrderKeys[windowIndex].RawValues;
                }

                var resultSumsPartitions = WindowFunctionHelpers.ResolvePartitionSet(resultWindowRows.Count);
                WindowFunctionHelpers.SortStructPartitionSetInPlace(resultSumsPartitions, resultSumsOrderKeys, false);
                var resultSums = new decimal? [resultWindowRows.Count];
                var resultSumsBatchValues = new decimal? [resultWindowRows.Count];
                for (int resultSumsCaptureIndex = 0; resultSumsCaptureIndex < resultWindowRows.Count; ++resultSumsCaptureIndex)
                {
                    Musoq.Evaluator.Tests.Schema.Basic.BasicEntity ko3iko = resultWindowRows[resultSumsCaptureIndex];
                    resultSumsBatchValues[resultSumsCaptureIndex] = (decimal?)ko3iko.Population;
                }

                for (int resultSumsPartitionSetIndex = 0; resultSumsPartitionSetIndex < resultSumsPartitions.PartitionCount; ++resultSumsPartitionSetIndex)
                {
                    var resultSumsPartitionStart = resultSumsPartitions.GetStart(resultSumsPartitionSetIndex);
                    var resultSumsPartitionCount = resultSumsPartitions.GetLength(resultSumsPartitionSetIndex);
                    var resultSumsPartitionIndices = resultSumsPartitions.Indices;
                    Musoq.Plugins.SumAggregateKernel<decimal>.State resultSumsState = default(Musoq.Plugins.SumAggregateKernel<decimal>.State)!;
                    Musoq.Plugins.SumAggregateKernel<decimal>.Reset(ref resultSumsState);
                    {
                        int[] resultSumsBounds = null;
                        bool resultSumsEvaluated = false;
                        try
                        {
                            if (resultSumsPartitionCount >= 32 && resultSumsPartitionCount <= System.Array.MaxLength / 2 && resultSumsRangeKeys[resultSumsPartitionIndices[resultSumsPartitionStart]] != resultSumsRangeKeys[resultSumsPartitionIndices[resultSumsPartitionStart + resultSumsPartitionCount - 1]])
                            {
                                resultSumsBounds = System.Buffers.ArrayPool<int>.Shared.Rent(resultSumsPartitionCount * 2);
                                var resultSumsBatchStarts = new System.Span<int>(resultSumsBounds, 0, resultSumsPartitionCount);
                                var resultSumsBatchEnds = new System.Span<int>(resultSumsBounds, resultSumsPartitionCount, resultSumsPartitionCount);
                                for (int resultSumsBatchPosition = 0; resultSumsBatchPosition < resultSumsPartitionCount; ++resultSumsBatchPosition)
                                {
                                    if ((resultSumsBatchPosition & 1023) == 0)
                                        token.ThrowIfCancellationRequested();
                                    var resultSumsBatchRow = resultSumsPartitionIndices[resultSumsPartitionStart + resultSumsBatchPosition];
                                    if (resultSumsBatchPosition > 0 && resultSumsRangeKeys[resultSumsBatchRow] == resultSumsRangeKeys[resultSumsPartitionIndices[resultSumsPartitionStart + resultSumsBatchPosition - 1]])
                                    {
                                        resultSumsBatchStarts[resultSumsBatchPosition] = resultSumsBatchStarts[resultSumsBatchPosition - 1];
                                        resultSumsBatchEnds[resultSumsBatchPosition] = resultSumsBatchEnds[resultSumsBatchPosition - 1];
                                        continue;
                                    }

                                    resultSumsBatchStarts[resultSumsBatchPosition] = WindowFunctionHelpers.ResolveRangeFrameStart(resultSumsRangeKeys, resultSumsOrderKeys, resultSumsPartitionIndices, resultSumsPartitionStart, resultSumsPartitionCount, resultSumsBatchPosition, -100, false, true);
                                    resultSumsBatchEnds[resultSumsBatchPosition] = WindowFunctionHelpers.ResolveRangePeerFrameEnd(resultSumsOrderKeys, resultSumsPartitionIndices, resultSumsPartitionStart, resultSumsPartitionCount, resultSumsBatchPosition);
                                }

                                var resultSumsBatchContext = new Musoq.Plugins.WindowBatchContext<decimal?, decimal?>(resultSumsBatchValues, new System.ReadOnlySpan<int>(resultSumsPartitionIndices, resultSumsPartitionStart, resultSumsPartitionCount), resultSumsBatchStarts, resultSumsBatchEnds, resultSums, token);
                                resultSumsEvaluated = Musoq.Plugins.DecimalSumWindowBatch.TryEvaluate(in resultSumsBatchContext);
                            }

                            if (!resultSumsEvaluated)
                            {
                                for (int resultSumsPartitionIndex = 0; resultSumsPartitionIndex < resultSumsPartitionCount; ++resultSumsPartitionIndex)
                                {
                                    var resultSumsOutputIndex = resultSumsPartitionIndices[resultSumsPartitionStart + resultSumsPartitionIndex];
                                    if (resultSumsPartitionIndex > 0)
                                    {
                                        var resultSumsPreviousPeer = resultSumsPartitionIndices[resultSumsPartitionStart + resultSumsPartitionIndex - 1];
                                        if (resultSumsRangeKeys[resultSumsPreviousPeer] == resultSumsRangeKeys[resultSumsOutputIndex])
                                        {
                                            resultSums[resultSumsOutputIndex] = resultSums[resultSumsPreviousPeer];
                                            continue;
                                        }
                                    }

                                    var resultSumsFrameStart = resultSumsBounds != null ? resultSumsBounds[resultSumsPartitionIndex] : WindowFunctionHelpers.ResolveRangeFrameStart(resultSumsRangeKeys, resultSumsOrderKeys, resultSumsPartitionIndices, resultSumsPartitionStart, resultSumsPartitionCount, resultSumsPartitionIndex, -100, false, true);
                                    var resultSumsFrameEnd = resultSumsBounds != null ? resultSumsBounds[resultSumsPartitionCount + resultSumsPartitionIndex] : WindowFunctionHelpers.ResolveRangePeerFrameEnd(resultSumsOrderKeys, resultSumsPartitionIndices, resultSumsPartitionStart, resultSumsPartitionCount, resultSumsPartitionIndex);
                                    Musoq.Plugins.SumAggregateKernel<decimal>.Reset(ref resultSumsState);
                                    for (var resultSumsFrameIndex = Math.Max(0, resultSumsFrameStart); resultSumsFrameIndex <= resultSumsFrameEnd && resultSumsFrameIndex < resultSumsPartitionCount; resultSumsFrameIndex++)
                                    {
                                        var resultSumsCurrentIndex = resultSumsPartitionIndices[resultSumsPartitionStart + resultSumsFrameIndex];
                                        Musoq.Plugins.SumAggregateKernel<decimal>.Set(ref resultSumsState, (decimal?)resultSumsBatchValues[resultSumsCurrentIndex]);
                                    }

                                    resultSums[resultSumsOutputIndex] = Musoq.Plugins.SumAggregateKernel<decimal>.Get(in resultSumsState);
                                }
                            }
                        }
                        finally
                        {
                            if (resultSumsBounds != null)
                                System.Buffers.ArrayPool<int>.Shared.Return(resultSumsBounds);
                        }
                    }
                }

                OnPhaseChanged("compiled", QueryPhase.Select);
                for (int windowIndex = 0; windowIndex < resultWindowRows.Count; ++windowIndex)
                {
                    if ((windowIndex & 1023) == 0)
                    {
                        token.ThrowIfCancellationRequested();
                    }

                    Musoq.Evaluator.Tests.Schema.Basic.BasicEntity ko3iko = resultWindowRows[windowIndex];
                    yield return new ResultRow0(ko3iko.Name, (decimal?)resultSums[windowIndex]);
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
            public ResultRow0(string __value0, decimal? __value1)
            {
                Name = __value0;
                RangePopulation = __value1;
            }

            public override int Count => 2;
            public string Name { get; }
            public decimal? RangePopulation { get; }

            public override T GetValue<T>(int columnIndex) => columnIndex switch
            {
                0 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, string>(this.Name),
                1 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, decimal?>(this.RangePopulation),
                _ => throw new ArgumentOutOfRangeException(nameof(columnIndex))
            };
            public override void VisitColumns<TVisitor>(ref TVisitor visitor)
            {
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(0, this.Name, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(1, this.RangePopulation, ref visitor);
            }
        }

        private readonly struct WindowResultSumsOrderKeysKey : System.IEquatable<WindowResultSumsOrderKeysKey>, System.IComparable<WindowResultSumsOrderKeysKey>
        {
            private readonly decimal _value0;
            public WindowResultSumsOrderKeysKey(decimal value0)
            {
                _value0 = value0;
            }

            public decimal RawValues => _value0;

            public int CompareTo(WindowResultSumsOrderKeysKey other)
            {
                var comparison0 = CompareValue0(_value0, other._value0);
                if (comparison0 != 0)
                    return comparison0;
                return 0;
            }

            public bool Equals(WindowResultSumsOrderKeysKey other)
            {
                return System.Collections.Generic.EqualityComparer<decimal>.Default.Equals(_value0, other._value0);
            }

            public override bool Equals(object obj)
            {
                return obj is WindowResultSumsOrderKeysKey other && Equals(other);
            }

            public override int GetHashCode()
            {
                var hash = new System.HashCode();
                hash.Add(_value0);
                return hash.ToHashCode();
            }

            private static int CompareValue0(decimal left, decimal right)
            {
                var comparison = left.CompareTo(right);
                return comparison;
            }
        }
    }
}
