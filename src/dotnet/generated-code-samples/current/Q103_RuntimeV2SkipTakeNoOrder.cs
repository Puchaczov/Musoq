// === Parsed Query ===
/*
SELECT FirstName, LastName, Email
              FROM #test.entities()
              SKIP 100 TAKE 100
*/

// === Logical Plan ===
/*
MultiStatement
  Take [100]
    Skip [100]
      Project [ko3iko.FirstName as FirstName, ko3iko.LastName as LastName, ko3iko.Email as Email]
        SchemaScan [#test.entities() as ko3iko]
*/

// === Physical Plan ===
/*
PhysicalMultiStatement
  PhysicalTake [100]
    PhysicalSkip [100]
      PhysicalProject [ko3iko.FirstName as FirstName, ko3iko.LastName as LastName, ko3iko.Email as Email]
        PhysicalSchemaScan [#test.entities() as ko3iko]
*/

// === Execution Plan ===
/*
ExecutionPlan [compiled]
  Shapes
    SourceEntity [ko3iko: RuntimeV2RegressionEntity]
      FirstName: string <- property FirstName
      LastName: string <- property LastName
      Email: string <- property Email
    Generated [ResultRow0]
      FirstName: string <- field FirstName
      LastName: string <- field LastName
      Email: string <- field Email

  Body
    PhaseBoundary [Begin]
    PhaseBoundary [From]
    SourceScan [ko3iko: RuntimeV2RegressionEntity] -> ko3ikoRows
    CreateShapeRows [result: ResultRow0 from ResultRow0]
    Let [__resultSkipRemaining: int = 100]
    Let [__resultTakeRemaining: int = 100]
    PhaseBoundary [Select]
    ChunkedForEach [ko3iko in ko3ikoRows]
      If [(__resultSkipRemaining > 0)]
        Assign [__resultSkipRemaining = (__resultSkipRemaining - 1)]
        Continue
      If [(__resultTakeRemaining <= 0)]
        Break
      AppendShape [result <- ResultRow0(FirstName: ko3iko.FirstName, LastName: ko3iko.LastName, Email: ko3iko.Email)]
      Assign [__resultTakeRemaining = (__resultTakeRemaining - 1)]
      If [(__resultTakeRemaining <= 0)]
        Break
    ReturnRows [result: ResultRow0 <- ResultRow0]
*/

// === Generated C# ===

// === SyntaxTree:  ===
namespace GeneratedSample_Q103_RuntimeV2SkipTakeNoOrder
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
            new Column("FirstName", typeof(string), 0),
            new Column("LastName", typeof(string), 1),
            new Column("Email", typeof(string), 2)
        };
        private static readonly IReadOnlyCollection<ISchemaColumn> __schemaColumns_compiled_ko3iko_0 = Array.AsReadOnly(new ISchemaColumn[] { new Column("FirstName", typeof(string), 0), new Column("LastName", typeof(string), 1), new Column("Email", typeof(string), 2) });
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

        private IEnumerable<ResultRow0> ComputeRows_compiled_0(ISchemaProvider provider, IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> sourceRuntimeSettingsBySourceContextId, IReadOnlyDictionary<string, SourceExecutionPlan> sourceExecutionPlans, ILogger logger, QueryRunContext queryContext)
        {
            foreach (var __musoqShapeRow in ComputeShapeRows_compiled_0(provider, sourceRuntimeSettingsBySourceContextId, sourceExecutionPlans, logger, queryContext))
            {
                yield return __musoqShapeRow;
            }
        }

        private IEnumerable<ResultRow0> ComputeShapeRows_compiled_0(ISchemaProvider provider, IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> sourceRuntimeSettingsBySourceContextId, IReadOnlyDictionary<string, SourceExecutionPlan> sourceExecutionPlans, ILogger logger, QueryRunContext queryContext)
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
                var __ko3ikoSchema = provider.GetSchema("#test");
                var ko3ikoRowsSource = SourceInvocation<Musoq.Evaluator.Tests.Schema.RuntimeV2.RuntimeV2RegressionEntity>.Open(__ko3ikoSchema, "entities", new SourceExecutionContext("ko3iko:1", sourceExecutionPlans["ko3iko:1"], token, __schemaColumns_compiled_ko3iko_0, sourceRuntimeSettingsBySourceContextId["ko3iko:1"], logger, OnDataSourceProgress) { WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["ko3iko:1"].Identity) }, global::Musoq.Schema.SourceArguments.Empty);
                var ko3ikoRows = __musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Evaluator.Tests.Schema.RuntimeV2.RuntimeV2RegressionEntity>(ko3ikoRowsSource.Chunks, __musoqProgressContext, "ko3iko:1") : ko3ikoRowsSource.Chunks;
                int __resultSkipRemaining = 100;
                int __resultTakeRemaining = 100;
                OnPhaseChanged("compiled", QueryPhase.Select);
                {
                    foreach (var ko3ikoChunkInput in ko3ikoRows)
                    {
                        var ko3ikoChunk = global::Musoq.Runtime.Helpers.ArrayChunkRows.SkipPrefix(ko3ikoChunkInput, ref __resultSkipRemaining, token);
                        {
                            if (ko3ikoChunk is global::Musoq.Schema.DataSources.RowChunk<Musoq.Evaluator.Tests.Schema.RuntimeV2.RuntimeV2RegressionEntity> ko3ikoChunkView)
                            {
                                if (ko3ikoChunkView.Source is Musoq.Evaluator.Tests.Schema.RuntimeV2.RuntimeV2RegressionEntity[] ko3ikoChunkViewArray)
                                {
                                    int ko3ikoChunkViewOffset = ko3ikoChunkView.Offset;
                                    for (int ko3ikoIndex = 0, ko3ikoIndexCount = ko3ikoChunkView.Count; ko3ikoIndex < ko3ikoIndexCount; ++ko3ikoIndex)
                                    {
                                        if ((ko3ikoIndex & 1023) == 0)
                                        {
                                            token.ThrowIfCancellationRequested();
                                        }

                                        var ko3iko = ko3ikoChunkViewArray[ko3ikoChunkViewOffset + ko3ikoIndex];
                                        if ((__resultSkipRemaining > 0))
                                        {
                                            __resultSkipRemaining = (__resultSkipRemaining - 1);
                                            continue;
                                        }

                                        if ((__resultTakeRemaining <= 0))
                                        {
                                            goto __ko3ikoChunkLoopEnd;
                                        }

                                        yield return new ResultRow0(ko3iko.FirstName, ko3iko.LastName, ko3iko.Email);
                                        __resultTakeRemaining = (__resultTakeRemaining - 1);
                                        if ((__resultTakeRemaining <= 0))
                                        {
                                            goto __ko3ikoChunkLoopEnd;
                                        }
                                    }

                                    continue;
                                }

                                if (ko3ikoChunkView.Source is List<Musoq.Evaluator.Tests.Schema.RuntimeV2.RuntimeV2RegressionEntity> ko3ikoChunkViewList)
                                {
                                    int ko3ikoChunkViewOffset = ko3ikoChunkView.Offset;
                                    for (int ko3ikoIndex = 0, ko3ikoIndexCount = ko3ikoChunkView.Count; ko3ikoIndex < ko3ikoIndexCount; ++ko3ikoIndex)
                                    {
                                        if ((ko3ikoIndex & 1023) == 0)
                                        {
                                            token.ThrowIfCancellationRequested();
                                        }

                                        var ko3iko = ko3ikoChunkViewList[ko3ikoChunkViewOffset + ko3ikoIndex];
                                        if ((__resultSkipRemaining > 0))
                                        {
                                            __resultSkipRemaining = (__resultSkipRemaining - 1);
                                            continue;
                                        }

                                        if ((__resultTakeRemaining <= 0))
                                        {
                                            goto __ko3ikoChunkLoopEnd;
                                        }

                                        yield return new ResultRow0(ko3iko.FirstName, ko3iko.LastName, ko3iko.Email);
                                        __resultTakeRemaining = (__resultTakeRemaining - 1);
                                        if ((__resultTakeRemaining <= 0))
                                        {
                                            goto __ko3ikoChunkLoopEnd;
                                        }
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
                                if ((__resultSkipRemaining > 0))
                                {
                                    __resultSkipRemaining = (__resultSkipRemaining - 1);
                                    continue;
                                }

                                if ((__resultTakeRemaining <= 0))
                                {
                                    goto __ko3ikoChunkLoopEnd;
                                }

                                yield return new ResultRow0(ko3iko.FirstName, ko3iko.LastName, ko3iko.Email);
                                __resultTakeRemaining = (__resultTakeRemaining - 1);
                                if ((__resultTakeRemaining <= 0))
                                {
                                    goto __ko3ikoChunkLoopEnd;
                                }
                            }
                        }
                    }

                    __ko3ikoChunkLoopEnd:
                        ;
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
            public ResultRow0(string __value0, string __value1, string __value2)
            {
                FirstName = __value0;
                LastName = __value1;
                Email = __value2;
            }

            public override int Count => 3;
            public string Email { get; private set; }
            public string FirstName { get; private set; }
            public string LastName { get; private set; }

            public override void AssignValue<T>(int columnNumber, T value)
            {
                global::Musoq.Runtime.Tables.TypedColumnRead.Discard<T>(columnNumber switch
                {
                    0 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, string>(this.FirstName = global::Musoq.Runtime.Tables.TypedColumnRead.Read<string, T>(value)),
                    1 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, string>(this.LastName = global::Musoq.Runtime.Tables.TypedColumnRead.Read<string, T>(value)),
                    2 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, string>(this.Email = global::Musoq.Runtime.Tables.TypedColumnRead.Read<string, T>(value)),
                    _ => throw new ArgumentOutOfRangeException(nameof(columnNumber))
                });
            }

            public override T GetValue<T>(int columnIndex) => columnIndex switch
            {
                0 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, string>(this.FirstName),
                1 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, string>(this.LastName),
                2 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, string>(this.Email),
                _ => throw new ArgumentOutOfRangeException(nameof(columnIndex))
            };
            public override bool HasColumn(string name) => name switch
            {
                "FirstName" => true,
                "LastName" => true,
                "Email" => true,
                _ => false

            };
            public override void VisitColumns<TVisitor>(ref TVisitor visitor)
            {
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(0, this.FirstName, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(1, this.LastName, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(2, this.Email, ref visitor);
            }
        }
    }
}
