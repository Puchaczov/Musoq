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
PhysicalSort [i.Name, n.Ordinal]
  PhysicalProject [i.Name as Name, n.Value as Number, n.Ordinal as NumberOrdinal]
    PhysicalNestedLoopApply [Cross, with ordinality]
      PhysicalSchemaScan [#apply.items() as i]
      PhysicalPropertySource [i.Numbers as n] [apply: Cross] [type: Int32[]]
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
    Generated [ResultRow0]
      Name: string <- field Name
      Number: int <- field Number
      NumberOrdinal: int <- field NumberOrdinal

  Body
    PhaseBoundary [Begin]
    PhaseBoundary [From]
    SourceScan [i: GeneratedApplySampleEntity] -> iRows
    CreateShapeRows [result: ResultShape0 from ResultRow0]
    PhaseBoundary [Select]
    ChunkedForEach [i in iRows]
      Let [iName: string = i.Name]
      EnumerableSource [i.Numbers -> nRows]
      ForEachWithOrdinality [nOrdinal, n in nRows]
        AppendShape [result <- ResultShape0(Name: iName, Number: n.Value, NumberOrdinal: n.Ordinal)]
    SortOwnedBuffer [result by Name ASC, NumberOrdinal ASC, stable sequence __musoqSequence] (adaptive)
    CompleteResult [resultSorted: ResultShape0 from owned buffer result]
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
        private static readonly Column[] __columns_compiled_result_1 = new Column[]
        {
            new Column("Name", typeof(string), 0),
            new Column("Number", typeof(int), 1),
            new Column("NumberOrdinal", typeof(int), 2)
        };
        private static readonly IReadOnlyCollection<ISchemaColumn> __schemaColumns_compiled_i_0 = Array.AsReadOnly(new ISchemaColumn[] { new Column("Name", typeof(string), 0), new Column("Numbers", typeof(int[]), 1) });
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

        private IEnumerable<ResultShape0> ComputeRows_compiled_0(QueryRunContext queryContext)
        {
            return ComputeShapeRows_compiled_0(queryContext);
        }

        private IEnumerable<ResultShape0> ComputeShapeRows_compiled_0(QueryRunContext queryContext)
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
                var __iSchema = provider.GetSchema("#apply");
                var iRowsSource = SourceInvocation<Musoq.Evaluator.Tests.Schema.Generated.GeneratedApplySampleEntity>.Open(__iSchema, "items", new SourceExecutionContext("i:1", sourceExecutionPlans["i:1"], token, __schemaColumns_compiled_i_0, sourceRuntimeSettingsBySourceContextId["i:1"], logger, OnDataSourceProgress) { WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["i:1"].Identity) }, global::Musoq.Schema.SourceArguments.Empty);
                var iRows = __musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Evaluator.Tests.Schema.Generated.GeneratedApplySampleEntity>(iRowsSource.Chunks, __musoqProgressContext, "i:1") : iRowsSource.Chunks;
                var result = new List<ResultShape0>();
                OnPhaseChanged("compiled", QueryPhase.Select);
                foreach (var iChunk in iRows)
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
                                var nRows = (IEnumerable<int>)i.Numbers ?? Array.Empty<int>();
                                var nOrdinalRows = nRows;
                                if (nOrdinalRows is int[] nOrdinalArray)
                                    for (int nOrdinal = 0, nOrdinalCount = nOrdinalArray.Length; nOrdinal < nOrdinalCount; ++nOrdinal)
                                    {
                                        if ((nOrdinal & 1023) == 0)
                                        {
                                            token.ThrowIfCancellationRequested();
                                        }

                                        int n = nOrdinalArray[nOrdinal];
                                        result.Add(new ResultShape0(iName, n, nOrdinal) { __musoqSequence = result.Count });
                                    }
                                else if (nOrdinalRows is List<int> nOrdinalConcreteList)
                                    for (int nOrdinal = 0, nOrdinalCount = nOrdinalConcreteList.Count; nOrdinal < nOrdinalCount; ++nOrdinal)
                                    {
                                        if ((nOrdinal & 1023) == 0)
                                        {
                                            token.ThrowIfCancellationRequested();
                                        }

                                        int n = nOrdinalConcreteList[nOrdinal];
                                        result.Add(new ResultShape0(iName, n, nOrdinal) { __musoqSequence = result.Count });
                                    }
                                else
                                {
                                    int nOrdinal = 0;
                                    foreach (var n in nOrdinalRows)
                                    {
                                        token.ThrowIfCancellationRequested();
                                        result.Add(new ResultShape0(iName, n, nOrdinal) { __musoqSequence = result.Count });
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
                                var nRows = (IEnumerable<int>)i.Numbers ?? Array.Empty<int>();
                                var nOrdinalRows = nRows;
                                if (nOrdinalRows is int[] nOrdinalArray)
                                    for (int nOrdinal = 0, nOrdinalCount = nOrdinalArray.Length; nOrdinal < nOrdinalCount; ++nOrdinal)
                                    {
                                        if ((nOrdinal & 1023) == 0)
                                        {
                                            token.ThrowIfCancellationRequested();
                                        }

                                        int n = nOrdinalArray[nOrdinal];
                                        result.Add(new ResultShape0(iName, n, nOrdinal) { __musoqSequence = result.Count });
                                    }
                                else if (nOrdinalRows is List<int> nOrdinalConcreteList)
                                    for (int nOrdinal = 0, nOrdinalCount = nOrdinalConcreteList.Count; nOrdinal < nOrdinalCount; ++nOrdinal)
                                    {
                                        if ((nOrdinal & 1023) == 0)
                                        {
                                            token.ThrowIfCancellationRequested();
                                        }

                                        int n = nOrdinalConcreteList[nOrdinal];
                                        result.Add(new ResultShape0(iName, n, nOrdinal) { __musoqSequence = result.Count });
                                    }
                                else
                                {
                                    int nOrdinal = 0;
                                    foreach (var n in nOrdinalRows)
                                    {
                                        token.ThrowIfCancellationRequested();
                                        result.Add(new ResultShape0(iName, n, nOrdinal) { __musoqSequence = result.Count });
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
                        var nRows = (IEnumerable<int>)i.Numbers ?? Array.Empty<int>();
                        var nOrdinalRows = nRows;
                        if (nOrdinalRows is int[] nOrdinalArray)
                            for (int nOrdinal = 0, nOrdinalCount = nOrdinalArray.Length; nOrdinal < nOrdinalCount; ++nOrdinal)
                            {
                                if ((nOrdinal & 1023) == 0)
                                {
                                    token.ThrowIfCancellationRequested();
                                }

                                int n = nOrdinalArray[nOrdinal];
                                result.Add(new ResultShape0(iName, n, nOrdinal) { __musoqSequence = result.Count });
                            }
                        else if (nOrdinalRows is List<int> nOrdinalConcreteList)
                            for (int nOrdinal = 0, nOrdinalCount = nOrdinalConcreteList.Count; nOrdinal < nOrdinalCount; ++nOrdinal)
                            {
                                if ((nOrdinal & 1023) == 0)
                                {
                                    token.ThrowIfCancellationRequested();
                                }

                                int n = nOrdinalConcreteList[nOrdinal];
                                result.Add(new ResultShape0(iName, n, nOrdinal) { __musoqSequence = result.Count });
                            }
                        else
                        {
                            int nOrdinal = 0;
                            foreach (var n in nOrdinalRows)
                            {
                                token.ThrowIfCancellationRequested();
                                result.Add(new ResultShape0(iName, n, nOrdinal) { __musoqSequence = result.Count });
                                ++nOrdinal;
                            }
                        }
                    }
                }

                EvaluationHelper.SortRecordsIfUnordered(result, Comparer<ResultShape0>.Create((left, right) =>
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

        private sealed class ResultShape0 : Row
        {
            public ResultShape0(string Name, int Number, int NumberOrdinal)
            {
                this.Name = Name;
                this.Number = Number;
                this.NumberOrdinal = NumberOrdinal;
            }

            public override int Count => 3;
            public string Name { get; }
            public int Number { get; }
            public int NumberOrdinal { get; }
            public int __musoqSequence { get; init; }

            public override T GetValue<T>(int columnIndex) => columnIndex switch
            {
                0 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, string>(this.Name),
                1 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.Number),
                2 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.NumberOrdinal),
                _ => throw new ArgumentOutOfRangeException(nameof(columnIndex))
            };
            public override void VisitColumns<TVisitor>(ref TVisitor visitor)
            {
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(0, this.Name, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(1, this.Number, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(2, this.NumberOrdinal, ref visitor);
            }
        }
    }
}
