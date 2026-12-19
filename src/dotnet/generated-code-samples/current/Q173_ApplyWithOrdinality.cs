// === Parsed Query ===
/*
select i.Name, n.Value as Number, n.Ordinal as NumberOrdinal from #apply.items() i cross apply i.Numbers n with ordinality order by i.Name, n.Ordinal
*/

// === Logical Plan ===
/*
MultiStatement
  Project [i.Name as i.Name, i.Numbers as i.Numbers, n.Value as n.Value, n.Ordinal as n.Ordinal]
    Apply [Cross, with ordinality]
      SchemaScan [#apply.items() as i]
      PropertySource [i.Numbers as n] [apply: Cross] [type: Int32[]]
  Sort [i.Name, n.Ordinal]
    Project [i.Name as Name, n.Value as Number, n.Ordinal as NumberOrdinal]
      CteRef [in as in]
*/

// === Physical Plan ===
/*
PhysicalMultiStatement
  PhysicalProject [i.Name as i.Name, n.Value as n.Value, n.Ordinal as n.Ordinal]
    PhysicalNestedLoopApply [Cross, with ordinality]
      PhysicalSchemaScan [#apply.items() as i]
      PhysicalPropertySource [i.Numbers as n] [apply: Cross] [type: Int32[]]
  PhysicalSort [i.Name, n.Ordinal]
    PhysicalProject [i.Name as Name, n.Value as Number, n.Ordinal as NumberOrdinal]
      PhysicalCteRef [in as in]
*/

// === Execution Plan ===
/*
ExecutionPlan [compiled]
  Shapes
    SourceEntity [i: GeneratedApplySampleEntity]
      Name: string <- property Name
      Numbers: int[] <- property Numbers
    SourceEntity [n: int]
      Value: int <- direct scalar value
      Ordinal: int <- apply ordinality nOrdinal
    Generated [Statement0Row0]
      i.Name: string <- field i_Name
      n.Value: int <- field n_Value
      n.Ordinal: int <- field n_Ordinal
    TableRow [in]
      i.Name: string <- field i_Name
      n.Value: int <- field n_Value
      n.Ordinal: int <- field n_Ordinal
    Generated [ResultRow0]
      Name: string <- field Name
      Number: int <- field Number
      NumberOrdinal: int <- field NumberOrdinal

  Body
    PhaseBoundary [Begin]
    PhaseBoundary [From]
    SourceScan [i: GeneratedApplySampleEntity] -> statement0_iRows
    CreateTable [statement0: Statement0Row0]
    PhaseBoundary [Select]
    ChunkedForEach [i in statement0_iRows]
      Let [iName: string = i.Name]
      EnumerableSource [i.Numbers -> statement0_nRows]
      ForEachWithOrdinality [nOrdinal, n in statement0_nRows]
        AppendRow [statement0 <- Statement0Row0(i.Name: iName, n.Value: n.Value, n.Ordinal: n.Ordinal)]
    StoreTable [statement0 -> _cteRowResults.Slot0: List<Statement0Row0>]
    CreateShapeRows [result: ResultShape0 from ResultRow0]
    ForEach [in in _cteRowResults.Slot0]
      AppendShape [result <- ResultShape0(Name: in.i.Name, Number: in.n.Value, NumberOrdinal: in.n.Ordinal)]
    SortOwnedBuffer [result by Name ASC, NumberOrdinal ASC, stable sequence __musoqSequence]
    ReturnRows [resultSorted: ResultShape0 from owned buffer result]
*/

// === Generated C# ===

// === SyntaxTree:  ===
namespace GeneratedSample_Q173_ApplyWithOrdinality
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
        private static readonly Column[] __columns_compiled_result_2 = new Column[]
        {
            new Column("Name", typeof(string), 0),
            new Column("Number", typeof(int), 1),
            new Column("NumberOrdinal", typeof(int), 2)
        };
        private static readonly Column[] __columns_compiled_statement0_1 = new Column[]
        {
            new Column("i.Name", typeof(string), 0),
            new Column("n.Value", typeof(int), 1),
            new Column("n.Ordinal", typeof(int), 2)
        };
        private static readonly IReadOnlyCollection<ISchemaColumn> __schemaColumns_compiled_i_0 = Array.AsReadOnly(new ISchemaColumn[] { new Column("Name", typeof(string), 0), new Column("Numbers", typeof(int[]), 1) });
        public ILogger Logger { get; set; }
        public IReadOnlyList<ScriptParameterContract> ParameterContracts { get; } = Array.Empty<ScriptParameterContract>();
        public IReadOnlyList<ScriptParameterDefinition> ParameterDefinitions { get; } = Array.Empty<ScriptParameterDefinition>();
        public ISchemaProvider Provider { get; set; }
        public ResultColumns ResultColumns { get; } = new ResultColumns(__columns_compiled_result_2);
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
                var _cteRowResults = new CteRowResults();
                var __musoqExecutionState = ExecutionState.Capture(queryContext.TypedParameters);
                ScriptParameterBinder.ValidateNoUnknownParameters(__musoqExecutionState, Array.Empty<string>());
                OnPhaseChanged("compiled", QueryPhase.Begin);
                OnPhaseChanged("compiled", QueryPhase.From);
                OnPhaseChanged("compiled", QueryPhase.Select);
                _cteRowResults.Slot0 = BuildCte0(provider, sourceRuntimeSettingsBySourceContextId, sourceExecutionPlans, logger, token, __musoqProgressContext, OnDataSourceProgress, OnQueryProgress, OnPhaseChanged, _cteRowResults);
                var result = new List<ResultShape0>();
                var __storedTable0Rows = _cteRowResults.Slot0;
                for (int __storedTable0Index = 0; __storedTable0Index < __storedTable0Rows.Count; ++__storedTable0Index)
                {
                    if ((__storedTable0Index & 1023) == 0)
                    {
                        token.ThrowIfCancellationRequested();
                    }

                    Statement0Row0 @in = __storedTable0Rows[__storedTable0Index];
                    result.Add(new ResultShape0(@in.i_Name, @in.n_Value, @in.n_Ordinal) { __musoqSequence = result.Count });
                }

                result.Sort(Comparer<ResultShape0>.Create((left, right) =>
                {
                    var comparison = StringComparer.Ordinal.Compare(left.Name, right.Name);
                    if (comparison != 0)
                        return comparison;
                    comparison = left.NumberOrdinal.CompareTo(right.NumberOrdinal);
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

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        private static List<Statement0Row0> BuildCte0(Musoq.Schema.ISchemaProvider provider, IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> sourceRuntimeSettingsBySourceContextId, IReadOnlyDictionary<string, SourceExecutionPlan> sourceExecutionPlans, Microsoft.Extensions.Logging.ILogger logger, CancellationToken token, QueryRunContext? __musoqProgressContext, Musoq.Schema.DataSourceEventHandler OnDataSourceProgress, Musoq.Runtime.QueryProgressEventHandler OnQueryProgress, Action<string, QueryPhase> OnPhaseChanged, CteRowResults _cteRowResults)
        {
            var __statement0_iSchema = provider.GetSchema("#apply");
            var statement0_iRowsSource = SourceInvocation<Musoq.Evaluator.Tests.Schema.Generated.GeneratedApplySampleEntity>.Open(__statement0_iSchema, "items", new SourceExecutionContext("i:1", sourceExecutionPlans["i:1"], token, __schemaColumns_compiled_i_0, sourceRuntimeSettingsBySourceContextId["i:1"], logger, OnDataSourceProgress) { WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["i:1"].Identity) }, global::Musoq.Schema.SourceArguments.Empty);
            var statement0_iRows = __musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Evaluator.Tests.Schema.Generated.GeneratedApplySampleEntity>(statement0_iRowsSource.Chunks, __musoqProgressContext, "i:1") : statement0_iRowsSource.Chunks;
            var statement0 = new List<Statement0Row0>();
            foreach (var iChunk in statement0_iRows)
            {
                if (iChunk is global::Musoq.Schema.DataSources.RowChunk<Musoq.Evaluator.Tests.Schema.Generated.GeneratedApplySampleEntity> iChunkView)
                {
                    if (iChunkView.Source is Musoq.Evaluator.Tests.Schema.Generated.GeneratedApplySampleEntity[] iChunkViewArray)
                    {
                        int iChunkViewOffset = iChunkView.Offset;
                        for (int iIndex = 0, iIndexCount = iChunkView.Count; iIndex < iIndexCount; ++iIndex)
                        {
                            if ((iIndex & 1023) == 0)
                            {
                                token.ThrowIfCancellationRequested();
                            }

                            var i = iChunkViewArray[iChunkViewOffset + iIndex];
                            string iName = i.Name;
                            var statement0_nRows = (IEnumerable<int>)i.Numbers ?? Array.Empty<int>();
                            var nOrdinalRows = statement0_nRows;
                            if (nOrdinalRows is int[] nOrdinalArray)
                                for (int nOrdinal = 0, nOrdinalCount = nOrdinalArray.Length; nOrdinal < nOrdinalCount; ++nOrdinal)
                                {
                                    if ((nOrdinal & 1023) == 0)
                                    {
                                        token.ThrowIfCancellationRequested();
                                    }

                                    int n = nOrdinalArray[nOrdinal];
                                    statement0.Add(new Statement0Row0(iName, n, nOrdinal));
                                }
                            else if (nOrdinalRows is List<int> nOrdinalConcreteList)
                                for (int nOrdinal = 0, nOrdinalCount = nOrdinalConcreteList.Count; nOrdinal < nOrdinalCount; ++nOrdinal)
                                {
                                    if ((nOrdinal & 1023) == 0)
                                    {
                                        token.ThrowIfCancellationRequested();
                                    }

                                    int n = nOrdinalConcreteList[nOrdinal];
                                    statement0.Add(new Statement0Row0(iName, n, nOrdinal));
                                }
                            else
                            {
                                int nOrdinal = 0;
                                foreach (var n in nOrdinalRows)
                                {
                                    token.ThrowIfCancellationRequested();
                                    statement0.Add(new Statement0Row0(iName, n, nOrdinal));
                                    ++nOrdinal;
                                }
                            }
                        }

                        continue;
                    }

                    if (iChunkView.Source is List<Musoq.Evaluator.Tests.Schema.Generated.GeneratedApplySampleEntity> iChunkViewList)
                    {
                        int iChunkViewOffset = iChunkView.Offset;
                        for (int iIndex = 0, iIndexCount = iChunkView.Count; iIndex < iIndexCount; ++iIndex)
                        {
                            if ((iIndex & 1023) == 0)
                            {
                                token.ThrowIfCancellationRequested();
                            }

                            var i = iChunkViewList[iChunkViewOffset + iIndex];
                            string iName = i.Name;
                            var statement0_nRows = (IEnumerable<int>)i.Numbers ?? Array.Empty<int>();
                            var nOrdinalRows = statement0_nRows;
                            if (nOrdinalRows is int[] nOrdinalArray)
                                for (int nOrdinal = 0, nOrdinalCount = nOrdinalArray.Length; nOrdinal < nOrdinalCount; ++nOrdinal)
                                {
                                    if ((nOrdinal & 1023) == 0)
                                    {
                                        token.ThrowIfCancellationRequested();
                                    }

                                    int n = nOrdinalArray[nOrdinal];
                                    statement0.Add(new Statement0Row0(iName, n, nOrdinal));
                                }
                            else if (nOrdinalRows is List<int> nOrdinalConcreteList)
                                for (int nOrdinal = 0, nOrdinalCount = nOrdinalConcreteList.Count; nOrdinal < nOrdinalCount; ++nOrdinal)
                                {
                                    if ((nOrdinal & 1023) == 0)
                                    {
                                        token.ThrowIfCancellationRequested();
                                    }

                                    int n = nOrdinalConcreteList[nOrdinal];
                                    statement0.Add(new Statement0Row0(iName, n, nOrdinal));
                                }
                            else
                            {
                                int nOrdinal = 0;
                                foreach (var n in nOrdinalRows)
                                {
                                    token.ThrowIfCancellationRequested();
                                    statement0.Add(new Statement0Row0(iName, n, nOrdinal));
                                    ++nOrdinal;
                                }
                            }
                        }

                        continue;
                    }
                }

                for (int iIndex = 0, iIndexCount = iChunk.Count; iIndex < iIndexCount; ++iIndex)
                {
                    if ((iIndex & 1023) == 0)
                    {
                        token.ThrowIfCancellationRequested();
                    }

                    var i = iChunk[iIndex];
                    string iName = i.Name;
                    var statement0_nRows = (IEnumerable<int>)i.Numbers ?? Array.Empty<int>();
                    var nOrdinalRows = statement0_nRows;
                    if (nOrdinalRows is int[] nOrdinalArray)
                        for (int nOrdinal = 0, nOrdinalCount = nOrdinalArray.Length; nOrdinal < nOrdinalCount; ++nOrdinal)
                        {
                            if ((nOrdinal & 1023) == 0)
                            {
                                token.ThrowIfCancellationRequested();
                            }

                            int n = nOrdinalArray[nOrdinal];
                            statement0.Add(new Statement0Row0(iName, n, nOrdinal));
                        }
                    else if (nOrdinalRows is List<int> nOrdinalConcreteList)
                        for (int nOrdinal = 0, nOrdinalCount = nOrdinalConcreteList.Count; nOrdinal < nOrdinalCount; ++nOrdinal)
                        {
                            if ((nOrdinal & 1023) == 0)
                            {
                                token.ThrowIfCancellationRequested();
                            }

                            int n = nOrdinalConcreteList[nOrdinal];
                            statement0.Add(new Statement0Row0(iName, n, nOrdinal));
                        }
                    else
                    {
                        int nOrdinal = 0;
                        foreach (var n in nOrdinalRows)
                        {
                            token.ThrowIfCancellationRequested();
                            statement0.Add(new Statement0Row0(iName, n, nOrdinal));
                            ++nOrdinal;
                        }
                    }
                }
            }

            return statement0;
        }

        private sealed class CteRowResults
        {
            public List<Statement0Row0> Slot0;
        }

        private sealed class ResultRow0 : Row
        {
            public ResultRow0(string __value0, int __value1, int __value2)
            {
                Name = __value0;
                Number = __value1;
                NumberOrdinal = __value2;
            }

            public override int Count => 3;
            public string Name { get; private set; }
            public int Number { get; private set; }
            public int NumberOrdinal { get; private set; }

            public override void AssignValue<T>(int columnNumber, T value)
            {
                global::Musoq.Runtime.Tables.TypedColumnRead.Discard<T>(columnNumber switch
                {
                    0 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, string>(this.Name = global::Musoq.Runtime.Tables.TypedColumnRead.Read<string, T>(value)),
                    1 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.Number = global::Musoq.Runtime.Tables.TypedColumnRead.Read<int, T>(value)),
                    2 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.NumberOrdinal = global::Musoq.Runtime.Tables.TypedColumnRead.Read<int, T>(value)),
                    _ => throw new ArgumentOutOfRangeException(nameof(columnNumber))
                });
            }

            public override T GetValue<T>(int columnIndex) => columnIndex switch
            {
                0 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, string>(this.Name),
                1 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.Number),
                2 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.NumberOrdinal),
                _ => throw new ArgumentOutOfRangeException(nameof(columnIndex))
            };
            public override bool HasColumn(string name) => name switch
            {
                "Name" => true,
                "Number" => true,
                "NumberOrdinal" => true,
                _ => false

            };
            public override void VisitColumns<TVisitor>(ref TVisitor visitor)
            {
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(0, this.Name, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(1, this.Number, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(2, this.NumberOrdinal, ref visitor);
            }
        }

        private sealed class ResultShape0 : Row
        {
            public ResultShape0(string Name, int Number, int NumberOrdinal)
            {
                this.Name = Name;
                this.Number = Number;
                this.NumberOrdinal = NumberOrdinal;
            }

            public override int Count => 3;
            public string Name { get; private set; }
            public int Number { get; private set; }
            public int NumberOrdinal { get; private set; }
            public int __musoqSequence { get; init; }

            public override void AssignValue<T>(int columnNumber, T value)
            {
                global::Musoq.Runtime.Tables.TypedColumnRead.Discard<T>(columnNumber switch
                {
                    0 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, string>(this.Name = global::Musoq.Runtime.Tables.TypedColumnRead.Read<string, T>(value)),
                    1 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.Number = global::Musoq.Runtime.Tables.TypedColumnRead.Read<int, T>(value)),
                    2 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.NumberOrdinal = global::Musoq.Runtime.Tables.TypedColumnRead.Read<int, T>(value)),
                    _ => throw new ArgumentOutOfRangeException(nameof(columnNumber))
                });
            }

            public override T GetValue<T>(int columnIndex) => columnIndex switch
            {
                0 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, string>(this.Name),
                1 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.Number),
                2 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.NumberOrdinal),
                _ => throw new ArgumentOutOfRangeException(nameof(columnIndex))
            };
            public override bool HasColumn(string name) => name switch
            {
                "Name" => true,
                "Number" => true,
                "NumberOrdinal" => true,
                _ => false

            };
            public override void VisitColumns<TVisitor>(ref TVisitor visitor)
            {
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(0, this.Name, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(1, this.Number, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(2, this.NumberOrdinal, ref visitor);
            }
        }

        private sealed class Statement0Row0
        {
            public Statement0Row0(string __value0, int __value1, int __value2)
            {
                i_Name = __value0;
                n_Value = __value1;
                n_Ordinal = __value2;
            }

            public string i_Name { get; }
            public int n_Ordinal { get; }
            public int n_Value { get; }
        }
    }
}
