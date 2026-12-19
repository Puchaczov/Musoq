// === Parsed Query ===
/*
SELECT
                Id,
                Value,
                Value * 2,
                Value + 100,
                ExpensiveCompute(Value),
                ExpensiveCompute(Value) * 2,
                ExpensiveCompute(Value) + Value,
                Name,
                StringTransform(Name),
                Category,
                CASE
                    WHEN Value > 500 AND ExpensiveCompute(Value) > 1000 THEN 'VeryHigh'
                    WHEN Value > 200 AND ExpensiveCompute(Value) > 500 THEN 'High'
                    WHEN Value > 100 THEN 'Medium'
                    ELSE 'Low'
                END as Classification,
                Value + ExpensiveCompute(Value) + Value * 2
            FROM #test.entities()
            WHERE Value > 50
              AND ExpensiveCompute(Value) > 0
              AND Value < 900
*/

// === Logical Plan ===
/*
MultiStatement
  Project [ko3iko.Id as Id, ko3iko.Value as Value, (ko3iko.Value * 2) as Value * 2, (ko3iko.Value + 100) as Value + 100, ExpensiveCompute(ko3iko.Value) as ExpensiveCompute(Value), (ExpensiveCompute(ko3iko.Value) * 2) as ExpensiveCompute(Value) * 2, (ExpensiveCompute(ko3iko.Value) + ko3iko.Value) as ExpensiveCompute(Value) + Value, ko3iko.Name as Name, StringTransform(ko3iko.Name) as StringTransform(Name), ko3iko.Category as Category, CASE WHEN ((ko3iko.Value > 500) AND (ExpensiveCompute(ko3iko.Value) > 1000)) THEN 'VeryHigh' WHEN ((ko3iko.Value > 200) AND (ExpensiveCompute(ko3iko.Value) > 500)) THEN 'High' WHEN (ko3iko.Value > 100) THEN 'Medium' ELSE 'Low' END as Classification, ((ko3iko.Value + ExpensiveCompute(ko3iko.Value)) + (ko3iko.Value * 2)) as Value + ExpensiveCompute(Value) + Value * 2]
    Filter [(((ko3iko.Value > 50) AND (ExpensiveCompute(ko3iko.Value) > 0)) AND (ko3iko.Value < 900))]
      SchemaScan [#test.entities() as ko3iko]
*/

// === Physical Plan ===
/*
PhysicalMultiStatement
  PhysicalProject [ko3iko.Id as Id, ko3iko.Value as Value, (ko3iko.Value * 2) as Value * 2, (ko3iko.Value + 100) as Value + 100, ExpensiveCompute(ko3iko.Value) as ExpensiveCompute(Value), (ExpensiveCompute(ko3iko.Value) * 2) as ExpensiveCompute(Value) * 2, (ExpensiveCompute(ko3iko.Value) + ko3iko.Value) as ExpensiveCompute(Value) + Value, ko3iko.Name as Name, StringTransform(ko3iko.Name) as StringTransform(Name), ko3iko.Category as Category, CASE WHEN ((ko3iko.Value > 500) AND (ExpensiveCompute(ko3iko.Value) > 1000)) THEN 'VeryHigh' WHEN ((ko3iko.Value > 200) AND (ExpensiveCompute(ko3iko.Value) > 500)) THEN 'High' WHEN (ko3iko.Value > 100) THEN 'Medium' ELSE 'Low' END as Classification, ((ko3iko.Value + ExpensiveCompute(ko3iko.Value)) + (ko3iko.Value * 2)) as Value + ExpensiveCompute(Value) + Value * 2]
    PhysicalFilter [(((ko3iko.Value > 50) AND (ExpensiveCompute(ko3iko.Value) > 0)) AND (ko3iko.Value < 900))]
      PhysicalSchemaScan [#test.entities() as ko3iko]
*/

// === Execution Plan ===
/*
ExecutionPlan [compiled]
  Shapes
    SourceEntity [ko3iko: BenchmarkParityEntity]
      Id: int <- property Id
      Name: string <- property Name
      Value: int <- property Value
      Category: string <- property Category
    Generated [ResultRow0]
      Id: int <- field Id
      Value: int <- field Value
      Value * 2: int <- field Value___2
      Value + 100: int <- field Value___100
      ExpensiveCompute(Value): decimal <- field ExpensiveCompute_Value_
      ExpensiveCompute(Value) * 2: decimal <- field ExpensiveCompute_Value____2
      ExpensiveCompute(Value) + Value: decimal <- field ExpensiveCompute_Value____Value
      Name: string <- field Name
      StringTransform(Name): string <- field StringTransform_Name_
      Category: string <- field Category
      Classification: string <- field Classification
      Value + ExpensiveCompute(Value) + Value * 2: decimal <- field Value___ExpensiveCompute_Value____Value___2

  Body
    PhaseBoundary [Begin]
    PhaseBoundary [From]
    SourceScan [ko3iko: BenchmarkParityEntity] -> ko3ikoRows
    CreateShapeRows [result: ResultShape0 from ResultRow0]
    CreateObject [__resultBenchmarkParityLibrary0: BenchmarkParityLibrary]
    PhaseBoundary [Where]
    PhaseBoundary [Select]
    ParallelFilterProjectLoop [ko3iko in ko3ikoRows where (((ko3iko.Value > 50) AND (ExpensiveCompute(ko3iko.Value) > 0)) AND (ko3iko.Value < 900)); threshold 4096, maxDegree 24]
      ParallelProject
        Let [value: int = ko3iko.Value]
        If [(((value > 50) AND (ExpensiveCompute(value) > 0)) AND (value < 900))]
          Let [name: string = ko3iko.Name]
          Let [__expr: int = (value * 2)]
          Let [expensiveCompute: decimal = ExpensiveCompute(value)]
          AppendShape [result <- ResultShape0(Id: ko3iko.Id, Value: value, Value * 2: __expr, Value + 100: (value + 100), ExpensiveCompute(Value): expensiveCompute, ExpensiveCompute(Value) * 2: (expensiveCompute * 2), ExpensiveCompute(Value) + Value: (expensiveCompute + value), Name: name, StringTransform(Name): StringTransform(name), Category: ko3iko.Category, Classification: CASE WHEN ((value > 500) AND (expensiveCompute > 1000)) THEN 'VeryHigh' WHEN ((value > 200) AND (expensiveCompute > 500)) THEN 'High' WHEN (value > 100) THEN 'Medium' ELSE 'Low' END, Value + ExpensiveCompute(Value) + Value * 2: ((value + expensiveCompute) + __expr))]
    ReturnRows [result: ResultRow0 <- ResultShape0]
*/

// === Generated C# ===

// === SyntaxTree:  ===
namespace GeneratedSample_Q179_BenchmarkOptimizedHeavyMixedMaterialized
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
            new Column("Id", typeof(int), 0),
            new Column("Value", typeof(int), 1),
            new Column("Value * 2", typeof(int), 2),
            new Column("Value + 100", typeof(int), 3),
            new Column("ExpensiveCompute(Value)", typeof(decimal), 4),
            new Column("ExpensiveCompute(Value) * 2", typeof(decimal), 5),
            new Column("ExpensiveCompute(Value) + Value", typeof(decimal), 6),
            new Column("Name", typeof(string), 7),
            new Column("StringTransform(Name)", typeof(string), 8),
            new Column("Category", typeof(string), 9),
            new Column("Classification", typeof(string), 10),
            new Column("Value + ExpensiveCompute(Value) + Value * 2", typeof(decimal), 11)
        };
        private static readonly IReadOnlyCollection<ISchemaColumn> __schemaColumns_compiled_ko3iko_0 = Array.AsReadOnly(new ISchemaColumn[] { new Column("Id", typeof(int), 0), new Column("Name", typeof(string), 1), new Column("Value", typeof(int), 2), new Column("Category", typeof(string), 3) });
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
            var __resultExpensiveComputeCache0 = new System.Collections.Concurrent.ConcurrentDictionary<int, decimal>();
            try
            {
                OnPhaseChanged("compiled", QueryPhase.Begin);
                OnPhaseChanged("compiled", QueryPhase.From);
                var __ko3ikoSchema = provider.GetSchema("#test");
                var ko3ikoRowsSource = SourceInvocation<Musoq.Evaluator.Tests.Schema.RuntimeV2.BenchmarkParityEntity>.Open(__ko3ikoSchema, "entities", new SourceExecutionContext("ko3iko:1", sourceExecutionPlans["ko3iko:1"], token, __schemaColumns_compiled_ko3iko_0, sourceRuntimeSettingsBySourceContextId["ko3iko:1"], logger, OnDataSourceProgress) { WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["ko3iko:1"].Identity) }, global::Musoq.Schema.SourceArguments.Empty);
                var ko3ikoRows = QueryProgressRuntime.ReadChunksAsync(ko3ikoRowsSource, queryContext, "ko3iko:1");
                var __resultBenchmarkParityLibrary0 = new Musoq.Evaluator.Tests.Schema.RuntimeV2.BenchmarkParityLibrary();
                OnPhaseChanged("compiled", QueryPhase.Where);
                OnPhaseChanged("compiled", QueryPhase.Select);
                await foreach (var ko3ikoChunk in ko3ikoRows.ConfigureAwait(false))
                {
                    for (int ko3ikoIndex = 0, ko3ikoIndexCount = ko3ikoChunk.Count; ko3ikoIndex < ko3ikoIndexCount; ++ko3ikoIndex)
                    {
                        if ((ko3ikoIndex & 1023) == 0)
                        {
                            token.ThrowIfCancellationRequested();
                        }

                        var ko3iko = ko3ikoChunk[ko3ikoIndex];
                        int value = ko3iko.Value;
                        if ((((value > 50) && ((decimal)EvaluationHelper.GetOrAddCachedMethod<Musoq.Evaluator.Tests.Schema.RuntimeV2.BenchmarkParityLibrary, int, decimal>(__resultExpensiveComputeCache0, __resultBenchmarkParityLibrary0, value, static (__cacheTarget, __cacheKey) => __cacheTarget.ExpensiveCompute(__cacheKey)) > 0)) && (value < 900)))
                        {
                            string name = ko3iko.Name;
                            int __expr = (value * 2);
                            decimal expensiveCompute = (decimal)__resultBenchmarkParityLibrary0.ExpensiveCompute(value);
                            yield return new ResultRow0(ko3iko.Id, value, __expr, (value + 100), expensiveCompute, (expensiveCompute * 2), (expensiveCompute + value), name, (string)__resultBenchmarkParityLibrary0.StringTransform(name), ko3iko.Category, ((value > 500) && (expensiveCompute > 1000)) ? (string)"VeryHigh" : (((value > 200) && (expensiveCompute > 500)) ? (string)"High" : ((value > 100) ? (string)"Medium" : (string)"Low")), ((value + expensiveCompute) + __expr));
                        }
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
            var __resultExpensiveComputeCache0 = new System.Collections.Concurrent.ConcurrentDictionary<int, decimal>();
            OnPhaseChanged("compiled", QueryPhase.Begin);
            OnPhaseChanged("compiled", QueryPhase.From);
            var __ko3ikoSchema = provider.GetSchema("#test");
            var ko3ikoRowsSource = SourceInvocation<Musoq.Evaluator.Tests.Schema.RuntimeV2.BenchmarkParityEntity>.Open(__ko3ikoSchema, "entities", new SourceExecutionContext("ko3iko:1", sourceExecutionPlans["ko3iko:1"], token, __schemaColumns_compiled_ko3iko_0, sourceRuntimeSettingsBySourceContextId["ko3iko:1"], logger, OnDataSourceProgress) { WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["ko3iko:1"].Identity) }, global::Musoq.Schema.SourceArguments.Empty);
            var ko3ikoRows = __musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Evaluator.Tests.Schema.RuntimeV2.BenchmarkParityEntity>(ko3ikoRowsSource.Chunks, __musoqProgressContext, "ko3iko:1") : ko3ikoRowsSource.Chunks;
            var __resultBenchmarkParityLibrary0 = new Musoq.Evaluator.Tests.Schema.RuntimeV2.BenchmarkParityLibrary();
            var __musoqTableSourceRows = ko3ikoRows;
            OnPhaseChanged("compiled", QueryPhase.Where);
            OnPhaseChanged("compiled", QueryPhase.Select);
            if (__musoqTableSourceRows is not IReadOnlyList<IReadOnlyList<Musoq.Evaluator.Tests.Schema.RuntimeV2.BenchmarkParityEntity>> _)
            {
                return new QueryEnumerable<ResultRow0>((_) => EvaluationHelper.ProjectChunkedRowsParallel<Musoq.Evaluator.Tests.Schema.RuntimeV2.BenchmarkParityEntity, ResultRow0>(__musoqTableSourceRows, 24, (ko3iko) =>
                {
                    int value = ko3iko.Value;
                    if ((((value > 50) && ((decimal)EvaluationHelper.GetOrAddCachedMethod<Musoq.Evaluator.Tests.Schema.RuntimeV2.BenchmarkParityLibrary, int, decimal>(__resultExpensiveComputeCache0, __resultBenchmarkParityLibrary0, value, static (__cacheTarget, __cacheKey) => __cacheTarget.ExpensiveCompute(__cacheKey)) > 0)) && (value < 900)))
                    {
                        string name = ko3iko.Name;
                        int __expr = (value * 2);
                        decimal expensiveCompute = (decimal)__resultBenchmarkParityLibrary0.ExpensiveCompute(value);
                        return new ResultRow0(ko3iko.Id, value, __expr, (value + 100), expensiveCompute, (expensiveCompute * 2), (expensiveCompute + value), name, (string)__resultBenchmarkParityLibrary0.StringTransform(name), ko3iko.Category, ((value > 500) && (expensiveCompute > 1000)) ? (string)"VeryHigh" : (((value > 200) && (expensiveCompute > 500)) ? (string)"High" : ((value > 100) ? (string)"Medium" : (string)"Low")), ((value + expensiveCompute) + __expr));
                    }

                    return null;
                }, token), token, onCompleted: () =>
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

            var __musoqTableParallelRows = EvaluationHelper.GetParallelProjectionRowsOrEmpty<Musoq.Evaluator.Tests.Schema.RuntimeV2.BenchmarkParityEntity>(__musoqTableSourceRows, 4096);
            return new QueryEnumerable<ResultRow0>((_) => QueryRows.FromRowShards(EvaluationHelper.ProjectRowsParallel<Musoq.Evaluator.Tests.Schema.RuntimeV2.BenchmarkParityEntity, ResultRow0>(__musoqTableParallelRows, 24, (ko3iko) =>
            {
                int value = ko3iko.Value;
                if ((((value > 50) && ((decimal)EvaluationHelper.GetOrAddCachedMethod<Musoq.Evaluator.Tests.Schema.RuntimeV2.BenchmarkParityLibrary, int, decimal>(__resultExpensiveComputeCache0, __resultBenchmarkParityLibrary0, value, static (__cacheTarget, __cacheKey) => __cacheTarget.ExpensiveCompute(__cacheKey)) > 0)) && (value < 900)))
                {
                    string name = ko3iko.Name;
                    int __expr = (value * 2);
                    decimal expensiveCompute = (decimal)__resultBenchmarkParityLibrary0.ExpensiveCompute(value);
                    return new ResultRow0(ko3iko.Id, value, __expr, (value + 100), expensiveCompute, (expensiveCompute * 2), (expensiveCompute + value), name, (string)__resultBenchmarkParityLibrary0.StringTransform(name), ko3iko.Category, ((value > 500) && (expensiveCompute > 1000)) ? (string)"VeryHigh" : (((value > 200) && (expensiveCompute > 500)) ? (string)"High" : ((value > 100) ? (string)"Medium" : (string)"Low")), ((value + expensiveCompute) + __expr));
                }

                return null;
            }, token)), token, onCompleted: () =>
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

        private sealed class ResultRow0 : Row
        {
            public ResultRow0(int __value0, int __value1, int __value2, int __value3, decimal __value4, decimal __value5, decimal __value6, string __value7, string __value8, string __value9, string __value10, decimal __value11)
            {
                Id = __value0;
                Value = __value1;
                Value___2 = __value2;
                Value___100 = __value3;
                ExpensiveCompute_Value_ = __value4;
                ExpensiveCompute_Value____2 = __value5;
                ExpensiveCompute_Value____Value = __value6;
                Name = __value7;
                StringTransform_Name_ = __value8;
                Category = __value9;
                Classification = __value10;
                Value___ExpensiveCompute_Value____Value___2 = __value11;
            }

            public string Category { get; private set; }
            public string Classification { get; private set; }
            public override int Count => 12;
            public decimal ExpensiveCompute_Value_ { get; private set; }
            public decimal ExpensiveCompute_Value____2 { get; private set; }
            public decimal ExpensiveCompute_Value____Value { get; private set; }
            public int Id { get; private set; }
            public string Name { get; private set; }
            public string StringTransform_Name_ { get; private set; }
            public int Value { get; private set; }
            public int Value___100 { get; private set; }
            public int Value___2 { get; private set; }
            public decimal Value___ExpensiveCompute_Value____Value___2 { get; private set; }

            public override void AssignValue<T>(int columnNumber, T value)
            {
                global::Musoq.Runtime.Tables.TypedColumnRead.Discard<T>(columnNumber switch
                {
                    0 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.Id = global::Musoq.Runtime.Tables.TypedColumnRead.Read<int, T>(value)),
                    1 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.Value = global::Musoq.Runtime.Tables.TypedColumnRead.Read<int, T>(value)),
                    2 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.Value___2 = global::Musoq.Runtime.Tables.TypedColumnRead.Read<int, T>(value)),
                    3 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.Value___100 = global::Musoq.Runtime.Tables.TypedColumnRead.Read<int, T>(value)),
                    4 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, decimal>(this.ExpensiveCompute_Value_ = global::Musoq.Runtime.Tables.TypedColumnRead.Read<decimal, T>(value)),
                    5 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, decimal>(this.ExpensiveCompute_Value____2 = global::Musoq.Runtime.Tables.TypedColumnRead.Read<decimal, T>(value)),
                    6 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, decimal>(this.ExpensiveCompute_Value____Value = global::Musoq.Runtime.Tables.TypedColumnRead.Read<decimal, T>(value)),
                    7 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, string>(this.Name = global::Musoq.Runtime.Tables.TypedColumnRead.Read<string, T>(value)),
                    8 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, string>(this.StringTransform_Name_ = global::Musoq.Runtime.Tables.TypedColumnRead.Read<string, T>(value)),
                    9 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, string>(this.Category = global::Musoq.Runtime.Tables.TypedColumnRead.Read<string, T>(value)),
                    10 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, string>(this.Classification = global::Musoq.Runtime.Tables.TypedColumnRead.Read<string, T>(value)),
                    11 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, decimal>(this.Value___ExpensiveCompute_Value____Value___2 = global::Musoq.Runtime.Tables.TypedColumnRead.Read<decimal, T>(value)),
                    _ => throw new ArgumentOutOfRangeException(nameof(columnNumber))
                });
            }

            public override T GetValue<T>(int columnIndex) => columnIndex switch
            {
                0 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.Id),
                1 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.Value),
                2 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.Value___2),
                3 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.Value___100),
                4 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, decimal>(this.ExpensiveCompute_Value_),
                5 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, decimal>(this.ExpensiveCompute_Value____2),
                6 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, decimal>(this.ExpensiveCompute_Value____Value),
                7 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, string>(this.Name),
                8 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, string>(this.StringTransform_Name_),
                9 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, string>(this.Category),
                10 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, string>(this.Classification),
                11 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, decimal>(this.Value___ExpensiveCompute_Value____Value___2),
                _ => throw new ArgumentOutOfRangeException(nameof(columnIndex))
            };
            public override bool HasColumn(string name) => name switch
            {
                "Id" => true,
                "Value" => true,
                "Value * 2" => true,
                "Value___2" => true,
                "Value + 100" => true,
                "Value___100" => true,
                "ExpensiveCompute(Value)" => true,
                "ExpensiveCompute_Value_" => true,
                "ExpensiveCompute(Value) * 2" => true,
                "ExpensiveCompute_Value____2" => true,
                "ExpensiveCompute(Value) + Value" => true,
                "ExpensiveCompute_Value____Value" => true,
                "Name" => true,
                "StringTransform(Name)" => true,
                "StringTransform_Name_" => true,
                "Category" => true,
                "Classification" => true,
                "Value + ExpensiveCompute(Value) + Value * 2" => true,
                "Value___ExpensiveCompute_Value____Value___2" => true,
                _ => false

            };
            public override void VisitColumns<TVisitor>(ref TVisitor visitor)
            {
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(0, this.Id, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(1, this.Value, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(2, this.Value___2, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(3, this.Value___100, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(4, this.ExpensiveCompute_Value_, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(5, this.ExpensiveCompute_Value____2, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(6, this.ExpensiveCompute_Value____Value, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(7, this.Name, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(8, this.StringTransform_Name_, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(9, this.Category, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(10, this.Classification, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(11, this.Value___ExpensiveCompute_Value____Value___2, ref visitor);
            }
        }

        private sealed class ResultShape0
        {
            public ResultShape0(int Id, int Value, int Value___2, int Value___100, decimal ExpensiveCompute_Value_, decimal ExpensiveCompute_Value____2, decimal ExpensiveCompute_Value____Value, string Name, string StringTransform_Name_, string Category, string Classification, decimal Value___ExpensiveCompute_Value____Value___2)
            {
                this.Id = Id;
                this.Value = Value;
                this.Value___2 = Value___2;
                this.Value___100 = Value___100;
                this.ExpensiveCompute_Value_ = ExpensiveCompute_Value_;
                this.ExpensiveCompute_Value____2 = ExpensiveCompute_Value____2;
                this.ExpensiveCompute_Value____Value = ExpensiveCompute_Value____Value;
                this.Name = Name;
                this.StringTransform_Name_ = StringTransform_Name_;
                this.Category = Category;
                this.Classification = Classification;
                this.Value___ExpensiveCompute_Value____Value___2 = Value___ExpensiveCompute_Value____Value___2;
            }

            public string Category { get; }
            public string Classification { get; }
            public decimal ExpensiveCompute_Value_ { get; }
            public decimal ExpensiveCompute_Value____2 { get; }
            public decimal ExpensiveCompute_Value____Value { get; }
            public int Id { get; }
            public string Name { get; }
            public string StringTransform_Name_ { get; }
            public int Value { get; }
            public int Value___100 { get; }
            public int Value___2 { get; }
            public decimal Value___ExpensiveCompute_Value____Value___2 { get; }
        }
    }
}
