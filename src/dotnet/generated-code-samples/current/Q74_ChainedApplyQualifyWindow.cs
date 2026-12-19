// === Parsed Query ===
/*
select i.Name, n.Value as FirstValue, m.Value as SecondValue from #apply.items() i cross apply i.Numbers n cross apply i.Numbers m qualify RowNumber() over (partition by i.Name order by n.Value, m.Value) <= 1 order by i.Name
*/

// === Logical Plan ===
/*
MultiStatement
  Sort [i.Name]
    Project [i.Name as Name, n.Value as FirstValue, m.Value as SecondValue]
      Qualify [(WindowRef(0) <= 1)]
        Window [RowNumber(idx:0; partition: i.Name; order: n.Value, m.Value)]
          Apply [Cross]
            Apply [Cross]
              SchemaScan [#apply.items() as i]
              PropertySource [i.Numbers as n] [apply: Cross] [type: Int32[]]
            PropertySource [i.Numbers as m] [apply: Cross] [type: Int32[]]
*/

// === Physical Plan ===
/*
PhysicalMultiStatement
  PhysicalSort [i.Name]
    PhysicalProject [i.Name as Name, n.Value as FirstValue, m.Value as SecondValue]
      PhysicalQualify [(WindowRef(0) <= 1)]
        PhysicalWindow [RowNumber(idx:0; partition: i.Name; order: n.Value, m.Value) bounded winners]
          PhysicalMaterialize
            PhysicalNestedLoopApply [Cross]
              PhysicalNestedLoopApply [Cross]
                PhysicalSchemaScan [#apply.items() as i]
                PhysicalPropertySource [i.Numbers as n] [apply: Cross] [type: Int32[]]
              PhysicalPropertySource [i.Numbers as m] [apply: Cross] [type: Int32[]]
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
    SourceEntity [m: int]
      Value: int <- direct scalar value
    Generated [apply_0_i_n_mRow0]
      i.Name: string <- field i_Name
      i.Numbers: int[] <- field i_Numbers
      n.Value: int <- field n_Value
      m.Value: int <- field m_Value
    TableRow [apply_0_i_n_m]
      i.Name: string <- field i_Name
      i.Numbers: int[] <- field i_Numbers
      n.Value: int <- field n_Value
      m.Value: int <- field m_Value
    Generated [ResultRow0]
      Name: string <- field Name
      FirstValue: int <- field FirstValue
      SecondValue: int <- field SecondValue

  Body
    PhaseBoundary [Begin]
    PhaseBoundary [From]
    SourceScan [i: GeneratedApplySampleEntity] -> apply_0_i_n_mTable_iRows
    CreateRowBuffer [apply_0_i_n_mTable: List<apply_0_i_n_mRow0>]
    PhaseBoundary [Select]
    ChunkedForEach [i in apply_0_i_n_mTable_iRows]
      Let [iName: string = i.Name]
      EnumerableSource [i.Numbers -> apply_0_i_n_mTable_nRows]
      ForEach [n in apply_0_i_n_mTable_nRows]
        Let [nValue: int = n.Value]
        EnumerableSource [i.Numbers -> apply_0_i_n_mTable_mRows]
        ForEach [m in apply_0_i_n_mTable_mRows]
          AppendRowBuffer [apply_0_i_n_mTable <- apply_0_i_n_mRow0(i.Name: iName, i.Numbers: i.Numbers, n.Value: nValue, m.Value: m.Value)]
    Materialize [apply_0_i_n_mTable -> resultWindowRows]
    ComputeRowNumberWindow [resultRowNumbers <- resultWindowRows partition by apply_0_i_n_m.i.Name order by apply_0_i_n_m.n.Value ASC, apply_0_i_n_m.m.Value ASC qualify <= 1] [bounded winners]
    CreateShapeRows [result: ResultShape0 from ResultRow0]
    ForEachIndexed [windowIndex, apply_0_i_n_m in resultWindowRows] [positions: resultRowNumbersWinnerPositions]
      If [((resultRowNumbers[windowIndex] > 0) AND (resultRowNumbers[windowIndex] <= 1))]
        AppendShape [result <- ResultShape0(Name: apply_0_i_n_m.i.Name, FirstValue: apply_0_i_n_m.n.Value, SecondValue: apply_0_i_n_m.m.Value)]
    SortOwnedBuffer [result by Name ASC, stable sequence __musoqSequence]
    ReturnRows [resultSorted: ResultShape0 from owned buffer result]
*/

// === Generated C# ===

// === SyntaxTree:  ===
namespace GeneratedSample_Q74_ChainedApplyQualifyWindow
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
        private static readonly Column[] __columns_compiled_apply_0_i_n_mTable_1 = new Column[]
        {
            new Column("i.Name", typeof(string), 0),
            new Column("i.Numbers", typeof(int[]), 1),
            new Column("n.Value", typeof(int), 2),
            new Column("m.Value", typeof(int), 3)
        };
        private static readonly Column[] __columns_compiled_result_2 = new Column[]
        {
            new Column("Name", typeof(string), 0),
            new Column("FirstValue", typeof(int), 1),
            new Column("SecondValue", typeof(int), 2)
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
                var __musoqExecutionState = ExecutionState.Capture(queryContext.TypedParameters);
                ScriptParameterBinder.ValidateNoUnknownParameters(__musoqExecutionState, Array.Empty<string>());
                OnPhaseChanged("compiled", QueryPhase.Begin);
                OnPhaseChanged("compiled", QueryPhase.From);
                var __apply_0_i_n_mTable_iSchema = provider.GetSchema("#apply");
                var apply_0_i_n_mTable_iRowsSource = SourceInvocation<Musoq.Evaluator.Tests.Schema.Generated.GeneratedApplySampleEntity>.Open(__apply_0_i_n_mTable_iSchema, "items", new SourceExecutionContext("i:1", sourceExecutionPlans["i:1"], token, __schemaColumns_compiled_i_0, sourceRuntimeSettingsBySourceContextId["i:1"], logger, OnDataSourceProgress) { WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["i:1"].Identity) }, global::Musoq.Schema.SourceArguments.Empty);
                var apply_0_i_n_mTable_iRows = __musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Evaluator.Tests.Schema.Generated.GeneratedApplySampleEntity>(apply_0_i_n_mTable_iRowsSource.Chunks, __musoqProgressContext, "i:1") : apply_0_i_n_mTable_iRowsSource.Chunks;
                var apply_0_i_n_mTable = new List<apply_0_i_n_mRow0>();
                OnPhaseChanged("compiled", QueryPhase.Select);
                foreach (var iChunk in apply_0_i_n_mTable_iRows)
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
                                TraverseApply0INMTableNRows(token, i, apply_0_i_n_mTable);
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
                                TraverseApply0INMTableNRows(token, i, apply_0_i_n_mTable);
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
                        TraverseApply0INMTableNRows(token, i, apply_0_i_n_mTable);
                    }
                }

                var resultWindowRows = EvaluationHelper.MaterializeGeneratedRows<apply_0_i_n_mRow0>(apply_0_i_n_mTable);
                var resultRowNumbersPartitionKeys = new string[resultWindowRows.Count];
                var resultRowNumbersOrderKeys = new WindowResultRowNumbersOrderKeysKey[resultWindowRows.Count];
                ExtractResultRowNumbersWindowKeys(resultWindowRows, resultRowNumbersPartitionKeys, resultRowNumbersOrderKeys);
                var resultRowNumbersPartitions = WindowFunctionHelpers.ResolvePartitionSet(resultWindowRows.Count, resultRowNumbersPartitionKeys);
                static long[] resultRowNumbersWinnerPositionsSelect<TKey>(Musoq.Runtime.Helpers.WindowPartitionSet partitions, TKey[] keys, long bound, System.Threading.CancellationToken cancellation, out int[] positions)
                    where TKey : struct, IComparable<TKey>
                {
                    int limit = (int)Math.Clamp(bound, 0L, (long)int.MaxValue);
                    int total = 0;
                    for (int p = 0; p < partitions.PartitionCount; p++)
                        total += Math.Min(limit, partitions.GetLength(p));
                    var ranks = new long[total];
                    bool allSelected = total == keys.Length;
                    var selected = allSelected ? Array.Empty<int>() : new int[total];
                    positions = selected;
                    if (total == 0)
                        return ranks;
                    int next = 0;
                    var comparer = Comparer<int>.Create((a, b) => keys[a].CompareTo(keys[b]));
                    int[] indices = partitions.Indices;
                    for (int p = 0; p < partitions.PartitionCount; p++)
                    {
                        if ((p & 1023) == 0)
                            cancellation.ThrowIfCancellationRequested();
                        int start = partitions.GetStart(p);
                        int length = partitions.GetLength(p);
                        if (length <= limit)
                        {
                            if (length == 2)
                            {
                                int first = indices[start];
                                int second = indices[start + 1];
                                bool reverse = keys[first].CompareTo(keys[second]) > 0;
                                Record(first, reverse ? 2 : 1);
                                Record(second, reverse ? 1 : 2);
                            }
                            else
                            {
                                if (length > 2)
                                    Array.Sort(indices, start, length, comparer);
                                for (int i = 0; i < length; i++)
                                    Record(indices[start + i], i + 1L);
                            }

                            continue;
                        }

                        var best = new Musoq.Runtime.Helpers.EvaluationHelper.BoundedTopRecordList<int>(limit, comparer);
                        for (int i = 0; i < length; i++)
                        {
                            if ((i & 1023) == 0)
                                cancellation.ThrowIfCancellationRequested();
                            best.Add(indices[start + i]);
                        }

                        long rank = 0;
                        foreach (int input in best)
                        {
                            Record(input, ++rank);
                        }
                    }

                    if (!allSelected)
                        Array.Sort(selected, ranks);
                    return ranks;
                    void Record(int input, long rank)
                    {
                        if (allSelected)
                            ranks[input] = rank;
                        else
                        {
                            ranks[next] = rank;
                            selected[next++] = input;
                        }
                    }
                }

                var resultRowNumbers = resultRowNumbersWinnerPositionsSelect(resultRowNumbersPartitions, resultRowNumbersOrderKeys, 1L, token, out var resultRowNumbersWinnerPositions);
                var result = new List<ResultShape0>(resultRowNumbers.Length);
                for (int windowIndex = 0; windowIndex < resultRowNumbers.Length; ++windowIndex)
                {
                    if ((windowIndex & 1023) == 0)
                    {
                        token.ThrowIfCancellationRequested();
                    }

                    apply_0_i_n_mRow0 apply_0_i_n_m = resultWindowRows[resultRowNumbersWinnerPositions.Length == 0 ? windowIndex : resultRowNumbersWinnerPositions[windowIndex]];
                    if ((((long)resultRowNumbers[windowIndex] > 0L) && ((long)resultRowNumbers[windowIndex] <= 1)))
                    {
                        result.Add(new ResultShape0(apply_0_i_n_m.i_Name, apply_0_i_n_m.n_Value, apply_0_i_n_m.m_Value) { __musoqSequence = result.Count });
                    }
                }

                result.Sort(Comparer<ResultShape0>.Create((left, right) =>
                {
                    var comparison = StringComparer.Ordinal.Compare(left.Name, right.Name);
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
        private static void ExtractResultRowNumbersWindowKeys(IReadOnlyList<apply_0_i_n_mRow0> resultWindowRows, string[] resultRowNumbersPartitionKeys, WindowResultRowNumbersOrderKeysKey[] resultRowNumbersOrderKeys)
        {
            for (int windowIndex = 0; windowIndex < resultWindowRows.Count; ++windowIndex)
            {
                apply_0_i_n_mRow0 apply_0_i_n_m = resultWindowRows[windowIndex];
                resultRowNumbersPartitionKeys[windowIndex] = (string)apply_0_i_n_m.i_Name;
                resultRowNumbersOrderKeys[windowIndex] = new WindowResultRowNumbersOrderKeysKey(apply_0_i_n_m.n_Value, apply_0_i_n_m.m_Value);
            }
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        private static void TraverseApply0INMTableNRows(CancellationToken token, Musoq.Evaluator.Tests.Schema.Generated.GeneratedApplySampleEntity i, List<apply_0_i_n_mRow0> apply_0_i_n_mTable)
        {
            token.ThrowIfCancellationRequested();
            string iName = i.Name;
            var apply_0_i_n_mTable_nRows = (IEnumerable<int>)i.Numbers ?? Array.Empty<int>();
            var nIndexRows = apply_0_i_n_mTable_nRows;
            if (nIndexRows is int[] nIndexArray)
                for (int nIndex = 0, nIndexCount = nIndexArray.Length; nIndex < nIndexCount; ++nIndex)
                {
                    if ((nIndex & 1023) == 0)
                    {
                        token.ThrowIfCancellationRequested();
                    }

                    int n = nIndexArray[nIndex];
                    int nValue = n;
                    var apply_0_i_n_mTable_mRows = (IEnumerable<int>)i.Numbers ?? Array.Empty<int>();
                    var mIndexRows = apply_0_i_n_mTable_mRows;
                    if (mIndexRows is int[] mIndexArray)
                        for (int mIndex = 0, mIndexCount = mIndexArray.Length; mIndex < mIndexCount; ++mIndex)
                        {
                            if ((mIndex & 1023) == 0)
                            {
                                token.ThrowIfCancellationRequested();
                            }

                            int m = mIndexArray[mIndex];
                            apply_0_i_n_mTable.Add(new apply_0_i_n_mRow0(iName, i.Numbers, nValue, m));
                        }
                    else if (mIndexRows is List<int> mIndexConcreteList)
                        for (int mIndex = 0, mIndexCount = mIndexConcreteList.Count; mIndex < mIndexCount; ++mIndex)
                        {
                            if ((mIndex & 1023) == 0)
                            {
                                token.ThrowIfCancellationRequested();
                            }

                            int m = mIndexConcreteList[mIndex];
                            apply_0_i_n_mTable.Add(new apply_0_i_n_mRow0(iName, i.Numbers, nValue, m));
                        }
                    else
                    {
                        int mIndex = 0;
                        foreach (var m in mIndexRows)
                        {
                            token.ThrowIfCancellationRequested();
                            apply_0_i_n_mTable.Add(new apply_0_i_n_mRow0(iName, i.Numbers, nValue, m));
                            ++mIndex;
                        }
                    }
                }
            else if (nIndexRows is List<int> nIndexConcreteList)
                for (int nIndex = 0, nIndexCount = nIndexConcreteList.Count; nIndex < nIndexCount; ++nIndex)
                {
                    if ((nIndex & 1023) == 0)
                    {
                        token.ThrowIfCancellationRequested();
                    }

                    int n = nIndexConcreteList[nIndex];
                    int nValue = n;
                    var apply_0_i_n_mTable_mRows = (IEnumerable<int>)i.Numbers ?? Array.Empty<int>();
                    var mIndexRows = apply_0_i_n_mTable_mRows;
                    if (mIndexRows is int[] mIndexArray)
                        for (int mIndex = 0, mIndexCount = mIndexArray.Length; mIndex < mIndexCount; ++mIndex)
                        {
                            if ((mIndex & 1023) == 0)
                            {
                                token.ThrowIfCancellationRequested();
                            }

                            int m = mIndexArray[mIndex];
                            apply_0_i_n_mTable.Add(new apply_0_i_n_mRow0(iName, i.Numbers, nValue, m));
                        }
                    else if (mIndexRows is List<int> mIndexConcreteList)
                        for (int mIndex = 0, mIndexCount = mIndexConcreteList.Count; mIndex < mIndexCount; ++mIndex)
                        {
                            if ((mIndex & 1023) == 0)
                            {
                                token.ThrowIfCancellationRequested();
                            }

                            int m = mIndexConcreteList[mIndex];
                            apply_0_i_n_mTable.Add(new apply_0_i_n_mRow0(iName, i.Numbers, nValue, m));
                        }
                    else
                    {
                        int mIndex = 0;
                        foreach (var m in mIndexRows)
                        {
                            token.ThrowIfCancellationRequested();
                            apply_0_i_n_mTable.Add(new apply_0_i_n_mRow0(iName, i.Numbers, nValue, m));
                            ++mIndex;
                        }
                    }
                }
            else
            {
                int nIndex = 0;
                foreach (var n in nIndexRows)
                {
                    token.ThrowIfCancellationRequested();
                    int nValue = n;
                    var apply_0_i_n_mTable_mRows = (IEnumerable<int>)i.Numbers ?? Array.Empty<int>();
                    var mIndexRows = apply_0_i_n_mTable_mRows;
                    if (mIndexRows is int[] mIndexArray)
                        for (int mIndex = 0, mIndexCount = mIndexArray.Length; mIndex < mIndexCount; ++mIndex)
                        {
                            if ((mIndex & 1023) == 0)
                            {
                                token.ThrowIfCancellationRequested();
                            }

                            int m = mIndexArray[mIndex];
                            apply_0_i_n_mTable.Add(new apply_0_i_n_mRow0(iName, i.Numbers, nValue, m));
                        }
                    else if (mIndexRows is List<int> mIndexConcreteList)
                        for (int mIndex = 0, mIndexCount = mIndexConcreteList.Count; mIndex < mIndexCount; ++mIndex)
                        {
                            if ((mIndex & 1023) == 0)
                            {
                                token.ThrowIfCancellationRequested();
                            }

                            int m = mIndexConcreteList[mIndex];
                            apply_0_i_n_mTable.Add(new apply_0_i_n_mRow0(iName, i.Numbers, nValue, m));
                        }
                    else
                    {
                        int mIndex = 0;
                        foreach (var m in mIndexRows)
                        {
                            token.ThrowIfCancellationRequested();
                            apply_0_i_n_mTable.Add(new apply_0_i_n_mRow0(iName, i.Numbers, nValue, m));
                            ++mIndex;
                        }
                    }

                    ++nIndex;
                }
            }
        }

        private sealed class ResultRow0 : Row
        {
            public ResultRow0(string __value0, int __value1, int __value2)
            {
                Name = __value0;
                FirstValue = __value1;
                SecondValue = __value2;
            }

            public override int Count => 3;
            public int FirstValue { get; private set; }
            public string Name { get; private set; }
            public int SecondValue { get; private set; }

            public override void AssignValue<T>(int columnNumber, T value)
            {
                global::Musoq.Runtime.Tables.TypedColumnRead.Discard<T>(columnNumber switch
                {
                    0 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, string>(this.Name = global::Musoq.Runtime.Tables.TypedColumnRead.Read<string, T>(value)),
                    1 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.FirstValue = global::Musoq.Runtime.Tables.TypedColumnRead.Read<int, T>(value)),
                    2 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.SecondValue = global::Musoq.Runtime.Tables.TypedColumnRead.Read<int, T>(value)),
                    _ => throw new ArgumentOutOfRangeException(nameof(columnNumber))
                });
            }

            public override T GetValue<T>(int columnIndex) => columnIndex switch
            {
                0 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, string>(this.Name),
                1 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.FirstValue),
                2 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.SecondValue),
                _ => throw new ArgumentOutOfRangeException(nameof(columnIndex))
            };
            public override bool HasColumn(string name) => name switch
            {
                "Name" => true,
                "FirstValue" => true,
                "SecondValue" => true,
                _ => false

            };
            public override void VisitColumns<TVisitor>(ref TVisitor visitor)
            {
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(0, this.Name, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(1, this.FirstValue, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(2, this.SecondValue, ref visitor);
            }
        }

        private sealed class ResultShape0 : Row
        {
            public ResultShape0(string Name, int FirstValue, int SecondValue)
            {
                this.Name = Name;
                this.FirstValue = FirstValue;
                this.SecondValue = SecondValue;
            }

            public override int Count => 3;
            public int FirstValue { get; private set; }
            public string Name { get; private set; }
            public int SecondValue { get; private set; }
            public int __musoqSequence { get; init; }

            public override void AssignValue<T>(int columnNumber, T value)
            {
                global::Musoq.Runtime.Tables.TypedColumnRead.Discard<T>(columnNumber switch
                {
                    0 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, string>(this.Name = global::Musoq.Runtime.Tables.TypedColumnRead.Read<string, T>(value)),
                    1 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.FirstValue = global::Musoq.Runtime.Tables.TypedColumnRead.Read<int, T>(value)),
                    2 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.SecondValue = global::Musoq.Runtime.Tables.TypedColumnRead.Read<int, T>(value)),
                    _ => throw new ArgumentOutOfRangeException(nameof(columnNumber))
                });
            }

            public override T GetValue<T>(int columnIndex) => columnIndex switch
            {
                0 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, string>(this.Name),
                1 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.FirstValue),
                2 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.SecondValue),
                _ => throw new ArgumentOutOfRangeException(nameof(columnIndex))
            };
            public override bool HasColumn(string name) => name switch
            {
                "Name" => true,
                "FirstValue" => true,
                "SecondValue" => true,
                _ => false

            };
            public override void VisitColumns<TVisitor>(ref TVisitor visitor)
            {
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(0, this.Name, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(1, this.FirstValue, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(2, this.SecondValue, ref visitor);
            }
        }

        private readonly struct WindowResultRowNumbersOrderKeysKey : System.IEquatable<WindowResultRowNumbersOrderKeysKey>, System.IComparable<WindowResultRowNumbersOrderKeysKey>
        {
            private readonly int _value0;
            private readonly int _value1;
            public WindowResultRowNumbersOrderKeysKey(int value0, int value1)
            {
                _value0 = value0;
                _value1 = value1;
            }

            public ValueTuple<int, int> RawValues => (_value0, _value1);

            public int CompareTo(WindowResultRowNumbersOrderKeysKey other)
            {
                var comparison0 = CompareValue0(_value0, other._value0);
                if (comparison0 != 0)
                    return comparison0;
                var comparison1 = CompareValue1(_value1, other._value1);
                if (comparison1 != 0)
                    return comparison1;
                return 0;
            }

            public bool Equals(WindowResultRowNumbersOrderKeysKey other)
            {
                return System.Collections.Generic.EqualityComparer<int>.Default.Equals(_value0, other._value0) && System.Collections.Generic.EqualityComparer<int>.Default.Equals(_value1, other._value1);
            }

            public override bool Equals(object obj)
            {
                return obj is WindowResultRowNumbersOrderKeysKey other && Equals(other);
            }

            public override int GetHashCode()
            {
                var hash = new System.HashCode();
                hash.Add(_value0);
                hash.Add(_value1);
                return hash.ToHashCode();
            }

            private static int CompareValue0(int left, int right)
            {
                var comparison = left.CompareTo(right);
                return comparison;
            }

            private static int CompareValue1(int left, int right)
            {
                var comparison = left.CompareTo(right);
                return comparison;
            }
        }

        private sealed class apply_0_i_n_mRow0 : Row
        {
            public apply_0_i_n_mRow0(string __value0, int[] __value1, int __value2, int __value3)
            {
                i_Name = __value0;
                i_Numbers = __value1;
                n_Value = __value2;
                m_Value = __value3;
            }

            public override int Count => 4;
            public string i_Name { get; private set; }
            public int[] i_Numbers { get; private set; }
            public int m_Value { get; private set; }
            public int n_Value { get; private set; }

            public override void AssignValue<T>(int columnNumber, T value)
            {
                global::Musoq.Runtime.Tables.TypedColumnRead.Discard<T>(columnNumber switch
                {
                    0 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, string>(this.i_Name = global::Musoq.Runtime.Tables.TypedColumnRead.Read<string, T>(value)),
                    1 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int[]>(this.i_Numbers = global::Musoq.Runtime.Tables.TypedColumnRead.Read<int[], T>(value)),
                    2 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.n_Value = global::Musoq.Runtime.Tables.TypedColumnRead.Read<int, T>(value)),
                    3 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.m_Value = global::Musoq.Runtime.Tables.TypedColumnRead.Read<int, T>(value)),
                    _ => throw new ArgumentOutOfRangeException(nameof(columnNumber))
                });
            }

            public override T GetValue<T>(int columnIndex) => columnIndex switch
            {
                0 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, string>(this.i_Name),
                1 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int[]>(this.i_Numbers),
                2 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.n_Value),
                3 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.m_Value),
                _ => throw new ArgumentOutOfRangeException(nameof(columnIndex))
            };
            public override bool HasColumn(string name) => name switch
            {
                "i.Name" => true,
                "i_Name" => true,
                "Name" => true,
                "i.Numbers" => true,
                "i_Numbers" => true,
                "Numbers" => true,
                "n.Value" => true,
                "n_Value" => true,
                "m.Value" => true,
                "m_Value" => true,
                _ => false

            };
            public override void VisitColumns<TVisitor>(ref TVisitor visitor)
            {
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(0, this.i_Name, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(1, this.i_Numbers, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(2, this.n_Value, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(3, this.m_Value, ref visitor);
            }
        }
    }
}
