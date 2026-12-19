// === Parsed Query ===
/*
select Partition, Position, FirstLabel(Value) over (partition by Partition order by Position, Label rows between unbounded preceding and current row) as Label from #schema.first() order by Partition, Position, Label
*/

// === Logical Plan ===
/*
MultiStatement
  Sort [ko3iko.Partition, ko3iko.Position, WindowRef(0)]
    Project [ko3iko.Partition as Partition, ko3iko.Position as Position, WindowRef(0) as Label]
      Window [FirstLabel(idx:0; partition: ko3iko.Partition; order: ko3iko.Position, ko3iko.Label; args: ko3iko.Value; frame: rows between unbounded preceding and current row)]
        SchemaScan [#schema.first() as ko3iko]
*/

// === Physical Plan ===
/*
PhysicalMultiStatement
  PhysicalSort [ko3iko.Partition, ko3iko.Position, WindowRef(0)]
    PhysicalProject [ko3iko.Partition as Partition, ko3iko.Position as Position, WindowRef(0) as Label]
      PhysicalWindow [FirstLabel(idx:0; partition: ko3iko.Partition; order: ko3iko.Position, ko3iko.Label; args: ko3iko.Value; frame: rows between unbounded preceding and current row)]
        PhysicalMaterialize
          PhysicalSchemaScan [#schema.first() as ko3iko]
*/

// === Execution Plan ===
/*
ExecutionPlan [compiled]
  Shapes
    SourceEntity [ko3iko: OrderKeyRow]
      Partition: int <- property Partition
      Position: int <- property Position
      Value: int? <- property Value
      Label: string <- property Label
    Generated [ResultRow0]
      Partition: int <- field Partition
      Position: int <- field Position
      Label: string <- field Label

  Body
    PhaseBoundary [Begin]
    PhaseBoundary [From]
    SourceScan [ko3iko: OrderKeyRow] -> ko3ikoRows
    MaterializeChunked [ko3ikoRows -> resultWindowRows]
    ComputeFirstLabelWindow [resultFirstLabels <- resultWindowRows value ko3iko.Value partition by ko3iko.Partition order by ko3iko.Position ASC, ko3iko.Label ASC frame rows between unbounded preceding and current row]
    CreateShapeRows [result: ResultShape0 from ResultRow0]
    ForEachIndexed [windowIndex, ko3iko in resultWindowRows]
      AppendShape [result <- ResultShape0(Partition: ko3iko.Partition, Position: ko3iko.Position, Label: resultFirstLabels[windowIndex])]
    SortOwnedBuffer [result by Partition ASC, Position ASC, Label ASC, stable sequence __musoqSequence]
    ReturnRows [resultSorted: ResultShape0 from owned buffer result]
    PhaseBoundary [Select]
*/

// === Generated C# ===

// === SyntaxTree:  ===
namespace GeneratedSample_K41_TypedCompositeOrderKeyContext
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
            new Column("Partition", typeof(int), 0),
            new Column("Position", typeof(int), 1),
            new Column("Label", typeof(string), 2)
        };
        private static readonly IReadOnlyCollection<ISchemaColumn> __schemaColumns_compiled_ko3iko_0 = Array.AsReadOnly(new ISchemaColumn[] { new Column("Partition", typeof(int), 0), new Column("Position", typeof(int), 1), new Column("Value", typeof(int?), 2), new Column("Label", typeof(string), 3) });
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

        private IEnumerable<ResultShape0> ComputeRows_compiled_0(ISchemaProvider provider, IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> sourceRuntimeSettingsBySourceContextId, IReadOnlyDictionary<string, SourceExecutionPlan> sourceExecutionPlans, ILogger logger, QueryRunContext queryContext)
        {
            foreach (var __musoqShapeRow in ComputeShapeRows_compiled_0(provider, sourceRuntimeSettingsBySourceContextId, sourceExecutionPlans, logger, queryContext))
            {
                yield return __musoqShapeRow;
            }
        }

        private IEnumerable<ResultShape0> ComputeShapeRows_compiled_0(ISchemaProvider provider, IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> sourceRuntimeSettingsBySourceContextId, IReadOnlyDictionary<string, SourceExecutionPlan> sourceExecutionPlans, ILogger logger, QueryRunContext queryContext)
        {
            var token = queryContext.CancellationToken;
            var __musoqProgressContext = queryContext.QueryProgress == null ? null : queryContext;
            Action<string, QueryPhase> OnPhaseChanged = queryContext.NotifyPhaseChanged;
            DataSourceEventHandler OnDataSourceProgress = queryContext.NotifyDataSourceProgress;
            QueryProgressEventHandler OnQueryProgress = queryContext.QueryProgress;
            try
            {
                var __musoqExecutionState = ExecutionState.Capture(queryContext.TypedParameters);
                ScriptParameterBinder.ValidateNoUnknownParameters(__musoqExecutionState, Array.Empty<string>());
                OnPhaseChanged("compiled", QueryPhase.Begin);
                OnPhaseChanged("compiled", QueryPhase.From);
                var __ko3ikoSchema = provider.GetSchema("#schema");
                var ko3ikoRowsSource = SourceInvocation<Musoq.Evaluator.Tests.LibraryExecutionWindowQueryTestsFixtures.OrderKeyRow>.Open(__ko3ikoSchema, "first", new SourceExecutionContext("ko3iko:1", sourceExecutionPlans["ko3iko:1"], token, __schemaColumns_compiled_ko3iko_0, sourceRuntimeSettingsBySourceContextId["ko3iko:1"], logger, OnDataSourceProgress) { WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["ko3iko:1"].Identity) }, global::Musoq.Schema.SourceArguments.Empty);
                var ko3ikoRows = __musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Evaluator.Tests.LibraryExecutionWindowQueryTestsFixtures.OrderKeyRow>(ko3ikoRowsSource.Chunks, __musoqProgressContext, "ko3iko:1") : ko3ikoRowsSource.Chunks;
                var resultWindowRows = EvaluationHelper.MaterializeChunkedRowsList(ko3ikoRows);
                var resultFirstLabelsPartitionKeys = new int[resultWindowRows.Count];
                var resultFirstLabelsOrderKeys = new WindowResultFirstLabelsOrderKeysKey[resultWindowRows.Count];
                var resultFirstLabelsValues = new int? [resultWindowRows.Count];
                var resultFirstLabelsOrderValues = new ValueTuple<int, string>[resultWindowRows.Count];
                for (int resultFirstLabelsExtractionIndex = 0; resultFirstLabelsExtractionIndex < resultWindowRows.Count; ++resultFirstLabelsExtractionIndex)
                {
                    Musoq.Evaluator.Tests.LibraryExecutionWindowQueryTestsFixtures.OrderKeyRow ko3iko = resultWindowRows[resultFirstLabelsExtractionIndex];
                    resultFirstLabelsPartitionKeys[resultFirstLabelsExtractionIndex] = (int)ko3iko.Partition;
                    resultFirstLabelsOrderKeys[resultFirstLabelsExtractionIndex] = new WindowResultFirstLabelsOrderKeysKey(ko3iko.Position, ko3iko.Label);
                    resultFirstLabelsOrderValues[resultFirstLabelsExtractionIndex] = (ValueTuple<int, string>)resultFirstLabelsOrderKeys[resultFirstLabelsExtractionIndex].RawValues;
                    resultFirstLabelsValues[resultFirstLabelsExtractionIndex] = (int?)(int?)ko3iko.Value;
                }

                var resultFirstLabelsPartitions = WindowFunctionHelpers.ResolvePartitionSet(resultWindowRows.Count, resultFirstLabelsPartitionKeys);
                WindowFunctionHelpers.SortStructPartitionSetInPlace(resultFirstLabelsPartitions, resultFirstLabelsOrderKeys, false);
                var resultFirstLabels = new string[resultWindowRows.Count];
                for (int resultFirstLabelsPartition = 0; resultFirstLabelsPartition < resultFirstLabelsPartitions.PartitionCount; ++resultFirstLabelsPartition)
                {
                    var resultFirstLabelsStart = resultFirstLabelsPartitions.GetStart(resultFirstLabelsPartition);
                    var resultFirstLabelsCount = resultFirstLabelsPartitions.GetLength(resultFirstLabelsPartition);
                    var resultFirstLabelsIndices = resultFirstLabelsPartitions.Indices;
                    for (int resultFirstLabelsPosition = 0; resultFirstLabelsPosition < resultFirstLabelsCount; ++resultFirstLabelsPosition)
                    {
                        if ((resultFirstLabelsPosition & 1023) == 0)
                            token.ThrowIfCancellationRequested();
                        var resultFirstLabelsCurrent = resultFirstLabelsIndices[resultFirstLabelsStart + resultFirstLabelsPosition];
                        var resultFirstLabelsFrameStart = 0;
                        var resultFirstLabelsFrameEnd = resultFirstLabelsPosition;
                        var resultFirstLabelsContext = new Musoq.Plugins.WindowFrameContext<int?, ValueTuple<int, string>>(resultFirstLabelsValues, resultFirstLabelsOrderValues, new System.ReadOnlySpan<int>(resultFirstLabelsIndices, resultFirstLabelsStart, resultFirstLabelsCount), resultFirstLabelsPosition, resultFirstLabelsFrameStart, resultFirstLabelsFrameEnd, token);
                        resultFirstLabels[resultFirstLabelsCurrent] = Musoq.Evaluator.Tests.LibraryExecutionWindowQueryTestsFixtures.FirstLabelKernel.Get(in resultFirstLabelsContext);
                    }
                }

                var result = new List<ResultShape0>(resultWindowRows.Count);
                for (int windowIndex = 0; windowIndex < resultWindowRows.Count; ++windowIndex)
                {
                    if ((windowIndex & 1023) == 0)
                    {
                        token.ThrowIfCancellationRequested();
                    }

                    Musoq.Evaluator.Tests.LibraryExecutionWindowQueryTestsFixtures.OrderKeyRow ko3iko = resultWindowRows[windowIndex];
                    result.Add(new ResultShape0(ko3iko.Partition, ko3iko.Position, (string)resultFirstLabels[windowIndex]) { __musoqSequence = result.Count });
                }

                result.Sort(Comparer<ResultShape0>.Create((left, right) =>
                {
                    var comparison = left.Partition.CompareTo(right.Partition);
                    if (comparison != 0)
                        return comparison;
                    comparison = left.Position.CompareTo(right.Position);
                    if (comparison != 0)
                        return comparison;
                    comparison = StringComparer.Ordinal.Compare(left.Label, right.Label);
                    if (comparison != 0)
                        return comparison;
                    return left.__musoqSequence.CompareTo(right.__musoqSequence);
                }));
                OnPhaseChanged("compiled", QueryPhase.Select);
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
            public ResultRow0(int __value0, int __value1, string __value2)
            {
                Partition = __value0;
                Position = __value1;
                Label = __value2;
            }

            public override int Count => 3;
            public string Label { get; private set; }
            public int Partition { get; private set; }
            public int Position { get; private set; }

            public override void AssignValue<T>(int columnNumber, T value)
            {
                global::Musoq.Runtime.Tables.TypedColumnRead.Discard<T>(columnNumber switch
                {
                    0 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.Partition = global::Musoq.Runtime.Tables.TypedColumnRead.Read<int, T>(value)),
                    1 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.Position = global::Musoq.Runtime.Tables.TypedColumnRead.Read<int, T>(value)),
                    2 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, string>(this.Label = global::Musoq.Runtime.Tables.TypedColumnRead.Read<string, T>(value)),
                    _ => throw new ArgumentOutOfRangeException(nameof(columnNumber))
                });
            }

            public override T GetValue<T>(int columnIndex) => columnIndex switch
            {
                0 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.Partition),
                1 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.Position),
                2 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, string>(this.Label),
                _ => throw new ArgumentOutOfRangeException(nameof(columnIndex))
            };
            public override bool HasColumn(string name) => name switch
            {
                "Partition" => true,
                "Position" => true,
                "Label" => true,
                _ => false

            };
            public override void VisitColumns<TVisitor>(ref TVisitor visitor)
            {
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(0, this.Partition, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(1, this.Position, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(2, this.Label, ref visitor);
            }
        }

        private sealed class ResultShape0 : Row
        {
            public ResultShape0(int Partition, int Position, string Label)
            {
                this.Partition = Partition;
                this.Position = Position;
                this.Label = Label;
            }

            public override int Count => 3;
            public string Label { get; private set; }
            public int Partition { get; private set; }
            public int Position { get; private set; }
            public int __musoqSequence { get; init; }

            public override void AssignValue<T>(int columnNumber, T value)
            {
                global::Musoq.Runtime.Tables.TypedColumnRead.Discard<T>(columnNumber switch
                {
                    0 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.Partition = global::Musoq.Runtime.Tables.TypedColumnRead.Read<int, T>(value)),
                    1 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.Position = global::Musoq.Runtime.Tables.TypedColumnRead.Read<int, T>(value)),
                    2 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, string>(this.Label = global::Musoq.Runtime.Tables.TypedColumnRead.Read<string, T>(value)),
                    _ => throw new ArgumentOutOfRangeException(nameof(columnNumber))
                });
            }

            public override T GetValue<T>(int columnIndex) => columnIndex switch
            {
                0 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.Partition),
                1 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.Position),
                2 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, string>(this.Label),
                _ => throw new ArgumentOutOfRangeException(nameof(columnIndex))
            };
            public override bool HasColumn(string name) => name switch
            {
                "Partition" => true,
                "Position" => true,
                "Label" => true,
                _ => false

            };
            public override void VisitColumns<TVisitor>(ref TVisitor visitor)
            {
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(0, this.Partition, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(1, this.Position, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(2, this.Label, ref visitor);
            }
        }

        private readonly struct WindowResultFirstLabelsOrderKeysKey : System.IEquatable<WindowResultFirstLabelsOrderKeysKey>, System.IComparable<WindowResultFirstLabelsOrderKeysKey>
        {
            private readonly int _value0;
            private readonly string _value1;
            public WindowResultFirstLabelsOrderKeysKey(int value0, string value1)
            {
                _value0 = value0;
                _value1 = value1;
            }

            public ValueTuple<int, string> RawValues => (_value0, _value1);

            public int CompareTo(WindowResultFirstLabelsOrderKeysKey other)
            {
                var comparison0 = CompareValue0(_value0, other._value0);
                if (comparison0 != 0)
                    return comparison0;
                var comparison1 = CompareValue1(_value1, other._value1);
                if (comparison1 != 0)
                    return comparison1;
                return 0;
            }

            public bool Equals(WindowResultFirstLabelsOrderKeysKey other)
            {
                return System.Collections.Generic.EqualityComparer<int>.Default.Equals(_value0, other._value0) && System.String.Equals(_value1, other._value1, System.StringComparison.Ordinal);
            }

            public override bool Equals(object obj)
            {
                return obj is WindowResultFirstLabelsOrderKeysKey other && Equals(other);
            }

            public override int GetHashCode()
            {
                var hash = new System.HashCode();
                hash.Add(_value0);
                hash.Add(_value1, System.StringComparer.Ordinal);
                return hash.ToHashCode();
            }

            private static int CompareValue0(int left, int right)
            {
                var comparison = left.CompareTo(right);
                return comparison;
            }

            private static int CompareValue1(string left, string right)
            {
                if (left == null)
                    return right == null ? 0 : -1;
                if (right == null)
                    return 1;
                var comparison = System.String.CompareOrdinal(left, right);
                return comparison;
            }
        }
    }
}
