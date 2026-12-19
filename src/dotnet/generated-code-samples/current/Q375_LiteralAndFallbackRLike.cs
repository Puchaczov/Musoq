// === Parsed Query ===
/*
select Name, Name rlike r'\AAlex\z' as IsExact, Name rlike r'^[A-Z]' as UsesRegex from #A.entities() order by Name
*/

// === Logical Plan ===
/*
MultiStatement
  Sort [ko3iko.Name]
    Project [ko3iko.Name as Name, ko3iko.Name RLIKE '\\AAlex\\z' as IsExact, ko3iko.Name RLIKE '^[A-Z]' as UsesRegex]
      SchemaScan [#A.entities() as ko3iko]
*/

// === Physical Plan ===
/*
PhysicalMultiStatement
  PhysicalSort [ko3iko.Name]
    PhysicalProject [ko3iko.Name as Name, ko3iko.Name RLIKE '\\AAlex\\z' as IsExact, ko3iko.Name RLIKE '^[A-Z]' as UsesRegex]
      PhysicalSchemaScan [#A.entities() as ko3iko]
*/

// === Execution Plan ===
/*
ExecutionPlan [compiled]
  Shapes
    SourceEntity [ko3iko: BasicEntity]
      Name: string <- property Name
    GeneratedRecord [ResultRow0WithSortKeys]
      Name: string <- field Name
      IsExact: bool <- field IsExact
      UsesRegex: bool <- field UsesRegex
      __ordinal: int <- field __ordinal
    Generated [ResultRow0]
      Name: string <- field Name
      IsExact: bool <- field IsExact
      UsesRegex: bool <- field UsesRegex

  Body
    PhaseBoundary [Begin]
    Let [__rlikeMatcher0: PreparedRLikeMatcher = PREPARE_RLIKE('^[A-Z]', strategy=regex, anchors=none, literal-span=none, fallback=RegexMetacharacter)]
    PhaseBoundary [From]
    SourceScan [ko3iko: BasicEntity] -> ko3ikoRows
    CreateRecordList [resultOrderRecords: ResultRow0WithSortKeys]
    PhaseBoundary [Select]
    ChunkedForEach [ko3iko in ko3ikoRows]
      Let [name: string = ko3iko.Name]
      AppendRecord [resultOrderRecords <- ResultRow0WithSortKeys(Name: name, IsExact: STRING_MATCH(name, pattern='\AAlex\z', needle='Alex', kind=Exact, comparison=Ordinal, strategy=direct-ordinal, anchors=StartAndEnd, literal-span=2:4, fallback=none), UsesRegex: PREPARED_RLIKE(name, __rlikeMatcher0))]
    OrderRecordList [resultOrderRecords: ResultRow0WithSortKeys by Name ASC]
    TransferOwnedRows [resultOrderRecords -> result: ResultRow0WithSortKeys]
    ReturnRows [result: ResultRow0WithSortKeys from owned buffer resultOrderRecords]
*/

// === Generated C# ===

// === SyntaxTree:  ===
namespace GeneratedSample_Q375_LiteralAndFallbackRLike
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
            new Column("IsExact", typeof(bool), 1),
            new Column("UsesRegex", typeof(bool), 2)
        };
        private static readonly IReadOnlyCollection<ISchemaColumn> __schemaColumns_compiled_ko3iko_0 = Array.AsReadOnly(new ISchemaColumn[] { new Column("Name", typeof(string), 0) });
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

        private IEnumerable<ResultRow0WithSortKeys> ComputeRows_compiled_0(ISchemaProvider provider, IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> sourceRuntimeSettingsBySourceContextId, IReadOnlyDictionary<string, SourceExecutionPlan> sourceExecutionPlans, ILogger logger, QueryRunContext queryContext)
        {
            foreach (var __musoqShapeRow in ComputeShapeRows_compiled_0(provider, sourceRuntimeSettingsBySourceContextId, sourceExecutionPlans, logger, queryContext))
            {
                yield return __musoqShapeRow;
            }
        }

        private IEnumerable<ResultRow0WithSortKeys> ComputeShapeRows_compiled_0(ISchemaProvider provider, IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> sourceRuntimeSettingsBySourceContextId, IReadOnlyDictionary<string, SourceExecutionPlan> sourceExecutionPlans, ILogger logger, QueryRunContext queryContext)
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
                Musoq.Runtime.PreparedRLikeMatcher __rlikeMatcher0 = Operators.PrepareRLike("^[A-Z]", TimeSpan.FromTicks(20000000L));
                OnPhaseChanged("compiled", QueryPhase.Begin);
                OnPhaseChanged("compiled", QueryPhase.From);
                var __ko3ikoSchema = provider.GetSchema("#A");
                var ko3ikoRowsSource = SourceInvocation<Musoq.Evaluator.Tests.Schema.Basic.BasicEntity>.Open(__ko3ikoSchema, "entities", new SourceExecutionContext("ko3iko:1", sourceExecutionPlans["ko3iko:1"], token, __schemaColumns_compiled_ko3iko_0, sourceRuntimeSettingsBySourceContextId["ko3iko:1"], logger, OnDataSourceProgress) { WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["ko3iko:1"].Identity) }, global::Musoq.Schema.SourceArguments.Empty);
                var ko3ikoRows = __musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Evaluator.Tests.Schema.Basic.BasicEntity>(ko3ikoRowsSource.Chunks, __musoqProgressContext, "ko3iko:1") : ko3ikoRowsSource.Chunks;
                var resultOrderRecords = new List<ResultRow0WithSortKeys>();
                OnPhaseChanged("compiled", QueryPhase.Select);
                foreach (var ko3ikoChunk in ko3ikoRows)
                {
                    if (ko3ikoChunk is global::Musoq.Schema.DataSources.RowChunk<Musoq.Evaluator.Tests.Schema.Basic.BasicEntity> ko3ikoChunkView)
                    {
                        if (ko3ikoChunkView.Source is Musoq.Evaluator.Tests.Schema.Basic.BasicEntity[] ko3ikoChunkViewArray)
                        {
                            int ko3ikoChunkViewOffset = ko3ikoChunkView.Offset;
                            for (int ko3ikoIndex = 0, ko3ikoIndexCount = ko3ikoChunkView.Count; ko3ikoIndex < ko3ikoIndexCount; ++ko3ikoIndex)
                            {
                                if ((ko3ikoIndex & 1023) == 0)
                                {
                                    token.ThrowIfCancellationRequested();
                                }

                                var ko3iko = ko3ikoChunkViewArray[ko3ikoChunkViewOffset + ko3ikoIndex];
                                string name = ko3iko.Name;
                                resultOrderRecords.Add(new ResultRow0WithSortKeys(name, (name switch
                                {
                                    string __musoqStringMatch1 => string.Equals(__musoqStringMatch1, "Alex", StringComparison.Ordinal),
                                    _ => false

                                }), Operators.RLikePrepared(name, __rlikeMatcher0), resultOrderRecords.Count));
                            }

                            continue;
                        }

                        if (ko3ikoChunkView.Source is List<Musoq.Evaluator.Tests.Schema.Basic.BasicEntity> ko3ikoChunkViewList)
                        {
                            int ko3ikoChunkViewOffset = ko3ikoChunkView.Offset;
                            for (int ko3ikoIndex = 0, ko3ikoIndexCount = ko3ikoChunkView.Count; ko3ikoIndex < ko3ikoIndexCount; ++ko3ikoIndex)
                            {
                                if ((ko3ikoIndex & 1023) == 0)
                                {
                                    token.ThrowIfCancellationRequested();
                                }

                                var ko3iko = ko3ikoChunkViewList[ko3ikoChunkViewOffset + ko3ikoIndex];
                                string name = ko3iko.Name;
                                resultOrderRecords.Add(new ResultRow0WithSortKeys(name, (name switch
                                {
                                    string __musoqStringMatch2 => string.Equals(__musoqStringMatch2, "Alex", StringComparison.Ordinal),
                                    _ => false

                                }), Operators.RLikePrepared(name, __rlikeMatcher0), resultOrderRecords.Count));
                            }

                            continue;
                        }
                    }

                    for (int ko3ikoIndex = 0, ko3ikoIndexCount = ko3ikoChunk.Count; ko3ikoIndex < ko3ikoIndexCount; ++ko3ikoIndex)
                    {
                        if ((ko3ikoIndex & 1023) == 0)
                        {
                            token.ThrowIfCancellationRequested();
                        }

                        var ko3iko = ko3ikoChunk[ko3ikoIndex];
                        string name = ko3iko.Name;
                        resultOrderRecords.Add(new ResultRow0WithSortKeys(name, (name switch
                        {
                            string __musoqStringMatch3 => string.Equals(__musoqStringMatch3, "Alex", StringComparison.Ordinal),
                            _ => false

                        }), Operators.RLikePrepared(name, __rlikeMatcher0), resultOrderRecords.Count));
                    }
                }

                EvaluationHelper.SortRecordsIfUnordered(resultOrderRecords, ResultRow0WithSortKeysComparer.Instance);
                return resultOrderRecords;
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
            public ResultRow0(string __value0, bool __value1, bool __value2)
            {
                Name = __value0;
                IsExact = __value1;
                UsesRegex = __value2;
            }

            public override int Count => 3;
            public bool IsExact { get; private set; }
            public string Name { get; private set; }
            public bool UsesRegex { get; private set; }

            public override void AssignValue<T>(int columnNumber, T value)
            {
                global::Musoq.Runtime.Tables.TypedColumnRead.Discard<T>(columnNumber switch
                {
                    0 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, string>(this.Name = global::Musoq.Runtime.Tables.TypedColumnRead.Read<string, T>(value)),
                    1 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, bool>(this.IsExact = global::Musoq.Runtime.Tables.TypedColumnRead.Read<bool, T>(value)),
                    2 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, bool>(this.UsesRegex = global::Musoq.Runtime.Tables.TypedColumnRead.Read<bool, T>(value)),
                    _ => throw new ArgumentOutOfRangeException(nameof(columnNumber))
                });
            }

            public override T GetValue<T>(int columnIndex) => columnIndex switch
            {
                0 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, string>(this.Name),
                1 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, bool>(this.IsExact),
                2 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, bool>(this.UsesRegex),
                _ => throw new ArgumentOutOfRangeException(nameof(columnIndex))
            };
            public override bool HasColumn(string name) => name switch
            {
                "Name" => true,
                "IsExact" => true,
                "UsesRegex" => true,
                _ => false

            };
            public override void VisitColumns<TVisitor>(ref TVisitor visitor)
            {
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(0, this.Name, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(1, this.IsExact, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(2, this.UsesRegex, ref visitor);
            }
        }

        private sealed class ResultRow0WithSortKeys : Row
        {
            public ResultRow0WithSortKeys(string Name, bool IsExact, bool UsesRegex, int __ordinal)
            {
                this.Name = Name;
                this.IsExact = IsExact;
                this.UsesRegex = UsesRegex;
                this.__ordinal = __ordinal;
            }

            public override int Count => 3;
            public bool IsExact { get; private set; }
            public string Name { get; private set; }
            public bool UsesRegex { get; private set; }
            public int __ordinal { get; private set; }

            public override void AssignValue<T>(int columnNumber, T value)
            {
                global::Musoq.Runtime.Tables.TypedColumnRead.Discard<T>(columnNumber switch
                {
                    0 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, string>(this.Name = global::Musoq.Runtime.Tables.TypedColumnRead.Read<string, T>(value)),
                    1 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, bool>(this.IsExact = global::Musoq.Runtime.Tables.TypedColumnRead.Read<bool, T>(value)),
                    2 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, bool>(this.UsesRegex = global::Musoq.Runtime.Tables.TypedColumnRead.Read<bool, T>(value)),
                    _ => throw new ArgumentOutOfRangeException(nameof(columnNumber))
                });
            }

            public override T GetValue<T>(int columnIndex) => columnIndex switch
            {
                0 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, string>(this.Name),
                1 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, bool>(this.IsExact),
                2 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, bool>(this.UsesRegex),
                _ => throw new ArgumentOutOfRangeException(nameof(columnIndex))
            };
            public override bool HasColumn(string name) => name switch
            {
                "Name" => true,
                "IsExact" => true,
                "UsesRegex" => true,
                _ => false

            };
            public override void VisitColumns<TVisitor>(ref TVisitor visitor)
            {
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(0, this.Name, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(1, this.IsExact, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(2, this.UsesRegex, ref visitor);
            }
        }

        private sealed class ResultRow0WithSortKeysComparer : IComparer<ResultRow0WithSortKeys>
        {
            public static readonly ResultRow0WithSortKeysComparer Instance = new ResultRow0WithSortKeysComparer();
            public int Compare(ResultRow0WithSortKeys left, ResultRow0WithSortKeys right)
            {
                var comparison = StringComparer.Ordinal.Compare(left.Name, right.Name);
                if (comparison != 0)
                    return comparison;
                return left.__ordinal.CompareTo(right.__ordinal);
            }
        }
    }
}
