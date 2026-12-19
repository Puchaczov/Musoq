// === Parsed Query ===
/*
binary Packet { Amount: int le, Currency: byte }; select s.Position as Position, p.ParsedFields as ParsedFields, p.ErrorField as ErrorField, p.BytesConsumed as BytesConsumed from #schema.first() s cross apply PartialInterpret<Packet>(s.Data) p order by s.Position
*/

// === Logical Plan ===
/*
MultiStatement
  Project [s.Position as s.Position, s.Data as s.Data, p.ParsedFields as p.ParsedFields, p.ErrorField as p.ErrorField, p.BytesConsumed as p.BytesConsumed]
    Apply [Cross]
      SchemaScan [#schema.first() as s]
      InterpretSource [#Packet(s.Data) as p]
  Sort [s.Position]
    Project [s.Position as Position, p.ParsedFields as ParsedFields, p.ErrorField as ErrorField, p.BytesConsumed as BytesConsumed]
      CteRef [sp as sp]
*/

// === Physical Plan ===
/*
PhysicalSort [s.Position]
  PhysicalProject [s.Position as Position, p.ParsedFields as ParsedFields, p.ErrorField as ErrorField, p.BytesConsumed as BytesConsumed]
    PhysicalNestedLoopApply [Cross]
      PhysicalSchemaScan [#schema.first() as s]
      PhysicalInterpretSource [#Packet(s.Data) as p]
*/

// === Execution Plan ===
/*
ExecutionPlan [compiled]
  Shapes
    SourceEntity [s: PartialBytes]
      Position: int <- property Position
      Data: byte[] <- property Data
    SourceEntity [p: object]
      ParsedFields: object <- property ParsedFields
      ErrorField: string <- property ErrorField
      ErrorMessage: string <- property ErrorMessage
      BytesConsumed: int <- property BytesConsumed
      CompletedFields: IReadOnlySet<string> <- property CompletedFields
      IsSuccess: bool <- property IsSuccess
      BitOffset: int <- property BitOffset
    Generated [ResultRow0]
      Position: int <- field Position
      ParsedFields: object <- field ParsedFields
      ErrorField: string <- field ErrorField
      BytesConsumed: int <- field BytesConsumed

  Body
    PhaseBoundary [Begin]
    PhaseBoundary [From]
    SourceScan [s: PartialBytes] -> sRows
    CreateShapeRows [result: ResultShape0 from ResultRow0]
    PhaseBoundary [Select]
    ChunkedForEach [s in sRows]
      Let [sPosition: int = s.Position]
      InterpretSource [Packet.PartialInterpret(s.Data) -> pRows]
      ScalarForEach [p in pRows]
        AppendShape [result <- ResultShape0(Position: sPosition, ParsedFields: p.ParsedFields, ErrorField: p.ErrorField, BytesConsumed: p.BytesConsumed)]
    SortOwnedBuffer [result by Position ASC, stable sequence __musoqSequence] (adaptive)
    CompleteResult [resultSorted: ResultShape0 from owned buffer result]
*/

// === Generated C# ===

// === SyntaxTree:  ===
// === SYNTAX TREE 0 ===
namespace GeneratedSample_P58_TypedPartialPayload_Full
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Microsoft.Extensions.Logging;
    using Musoq.Schema;
    using Musoq.Schema.Diagnostics;
    using Musoq.Schema.Optimization;
    using Musoq.Runtime;
    using Musoq.Runtime.Diagnostics;
    using Musoq.Runtime.Tables;
    using Musoq.Runtime.Helpers;
    using Musoq.Schema.DataSources;
    using System.Linq;

    public sealed class CompiledQuery : BaseOperations, IRowRunnable, IQueryProgressSource, IParameterizedRunnable, ITypedParameterizedRunnable, IProfiledRunnable
    {
        private static readonly Column[] __columns_compiled_result_1 = new Column[]
        {
            new Column("Position", typeof(int), 0),
            new Column("ParsedFields", typeof(Musoq.Generated.Interpreters.Packet), 1),
            new Column("ErrorField", typeof(string), 2),
            new Column("BytesConsumed", typeof(int), 3)
        };
        private static readonly IReadOnlyCollection<ISchemaColumn> __schemaColumns_compiled_s_0 = Array.AsReadOnly(new ISchemaColumn[] { new Column("Position", typeof(int), 0), new Column("Data", typeof(byte[]), 1) });
        public ILogger Logger { get; set; }
        public IReadOnlyList<ScriptParameterContract> ParameterContracts { get; } = Array.Empty<ScriptParameterContract>();
        public IReadOnlyList<ScriptParameterDefinition> ParameterDefinitions { get; } = Array.Empty<ScriptParameterDefinition>();
        public ResultColumns ProfileColumns => ResultColumns;
        public ISchemaProvider Provider { get; set; }
        public ResultColumns ResultColumns { get; } = new ResultColumns(__columns_compiled_result_1);
        public IReadOnlyDictionary<string, SourceExecutionPlan> SourceExecutionPlans { get; set; }
        public IReadOnlyDictionary<string, IReadOnlyList<SourceRuntimeSettingDescription>> SourceRuntimeSettingDescriptionsBySourceContextId { get; set; }
        public IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> SourceRuntimeSettingsBySourceContextId { get; set; }
        public TypedParameterSnapshot TypedParameters { get; set; } = TypedParameterSnapshot.Empty;

        public event DataSourceEventHandler DataSourceProgress;
        public event QueryPhaseEventHandler PhaseChanged;
        public event QueryProgressEventHandler QueryProgress;
        public IEnumerable<Row> RunWithProfile(QueryRunContext queryContext, QueryProfileRecorder profileRecorder)
        {
            ArgumentNullException.ThrowIfNull(profileRecorder);
            return ComputeRows_compiled_0_Profiled(queryContext, profileRecorder);
        }

        public IEnumerable<IReadOnlyRow> Stream(QueryRunContext queryContext)
        {
            return ComputeRows_compiled_0(queryContext);
        }

        private IEnumerable<ResultShape0> ComputeRows_compiled_0(QueryRunContext queryContext)
        {
            return ComputeShapeRows_compiled_0(queryContext);
        }

        private IEnumerable<ResultShape0> ComputeRows_compiled_0_Profiled(QueryRunContext queryContext, QueryProfileRecorder profileRecorder)
        {
            return ComputeShapeRows_compiled_0_Profiled(queryContext, profileRecorder);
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
                var __sSchema = provider.GetSchema("#schema");
                var sRowsSource = SourceInvocation<Musoq.Evaluator.Tests.LibraryExecutionProviderQueryTestsFixtures.PartialBytes>.Open(__sSchema, "first", new SourceExecutionContext("s:1", sourceExecutionPlans["s:1"], token, __schemaColumns_compiled_s_0, sourceRuntimeSettingsBySourceContextId["s:1"], logger, OnDataSourceProgress) { WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["s:1"].Identity) }, global::Musoq.Schema.SourceArguments.Empty);
                var sRows = __musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Evaluator.Tests.LibraryExecutionProviderQueryTestsFixtures.PartialBytes>(sRowsSource.Chunks, __musoqProgressContext, "s:1") : sRowsSource.Chunks;
                var result = new List<ResultShape0>();
                OnPhaseChanged("compiled", QueryPhase.Select);
                foreach (var sChunk in sRows)
                {
                    if (sChunk is global::Musoq.Schema.DataSources.RowChunk<Musoq.Evaluator.Tests.LibraryExecutionProviderQueryTestsFixtures.PartialBytes> sChunkView)
                    {
                        if (sChunkView.Source is Musoq.Evaluator.Tests.LibraryExecutionProviderQueryTestsFixtures.PartialBytes[] sChunkViewArray)
                        {
                            int sChunkViewOffset = sChunkView.Offset;
                            for (int sIndex = 0, sIndexCount = sChunkView.Count; sIndex < sIndexCount; ++sIndex)
                            {
                                if ((sIndex & 1023) == 0)
                                {
                                    token.ThrowIfCancellationRequested();
                                }

                                var s = sChunkViewArray[sChunkViewOffset + sIndex];
                                int sPosition = s.Position;
                                var _interpreter_Packet = new Musoq.Generated.Interpreters.Packet();
                                var pRows = _interpreter_Packet.PartialInterpret(s.Data);
                                if (pRows != null)
                                {
                                    token.ThrowIfCancellationRequested();
                                    var p = pRows;
                                    result.Add(new ResultShape0(sPosition, p.ParsedFields, p.ErrorField, p.BytesConsumed) { __musoqSequence = result.Count });
                                }
                            }

                            continue;
                        }

                        if (sChunkView.Source is List<Musoq.Evaluator.Tests.LibraryExecutionProviderQueryTestsFixtures.PartialBytes> sChunkViewList)
                        {
                            int sChunkViewOffset = sChunkView.Offset;
                            for (int sIndex = 0, sIndexCount = sChunkView.Count; sIndex < sIndexCount; ++sIndex)
                            {
                                if ((sIndex & 1023) == 0)
                                {
                                    token.ThrowIfCancellationRequested();
                                }

                                var s = sChunkViewList[sChunkViewOffset + sIndex];
                                int sPosition = s.Position;
                                var _interpreter_Packet = new Musoq.Generated.Interpreters.Packet();
                                var pRows = _interpreter_Packet.PartialInterpret(s.Data);
                                if (pRows != null)
                                {
                                    token.ThrowIfCancellationRequested();
                                    var p = pRows;
                                    result.Add(new ResultShape0(sPosition, p.ParsedFields, p.ErrorField, p.BytesConsumed) { __musoqSequence = result.Count });
                                }
                            }

                            continue;
                        }
                    }

                    for (int sIndex = 0, sIndexCount = sChunk.Count; sIndex < sIndexCount; ++sIndex)
                    {
                        if ((sIndex & 1023) == 0)
                        {
                            token.ThrowIfCancellationRequested();
                        }

                        var s = sChunk[sIndex];
                        int sPosition = s.Position;
                        var _interpreter_Packet = new Musoq.Generated.Interpreters.Packet();
                        var pRows = _interpreter_Packet.PartialInterpret(s.Data);
                        if (pRows != null)
                        {
                            token.ThrowIfCancellationRequested();
                            var p = pRows;
                            result.Add(new ResultShape0(sPosition, p.ParsedFields, p.ErrorField, p.BytesConsumed) { __musoqSequence = result.Count });
                        }
                    }
                }

                EvaluationHelper.SortRecordsIfUnordered(result, Comparer<ResultShape0>.Create((left, right) =>
                {
                    var comparison = left.Position.CompareTo(right.Position);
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

        private IEnumerable<ResultShape0> ComputeShapeRows_compiled_0_Profiled(QueryRunContext queryContext, QueryProfileRecorder profileRecorder)
        {
            var __profileScopeDepth = profileRecorder?.GetCurrentOperatorScopeDepth() ?? 0;
            try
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
                    var __op20Handle = profileRecorder?.GetOperatorHandle("op20", "PhaseBoundary") ?? OperatorProfileHandle.None;
                    var __op21Handle = profileRecorder?.GetOperatorHandle("op21", "PhaseBoundary") ?? OperatorProfileHandle.None;
                    var __op22Handle = profileRecorder?.GetOperatorHandle("op22", "SourceScan") ?? OperatorProfileHandle.None;
                    var __op23Handle = profileRecorder?.GetOperatorHandle("op23", "CreateShapeRows") ?? OperatorProfileHandle.None;
                    var __op24Handle = profileRecorder?.GetOperatorHandle("op24", "PhaseBoundary") ?? OperatorProfileHandle.None;
                    var __op25Handle = profileRecorder?.GetOperatorHandle("op25", "ChunkedForEach") ?? OperatorProfileHandle.None;
                    var __op27Handle = profileRecorder?.GetOperatorHandle("op27", "InterpretSource") ?? OperatorProfileHandle.None;
                    var __op28Handle = profileRecorder?.GetOperatorHandle("op28", "ScalarForEach") ?? OperatorProfileHandle.None;
                    var __op29Handle = profileRecorder?.GetOperatorHandle("op29", "AppendShape") ?? OperatorProfileHandle.None;
                    var __op30Handle = profileRecorder?.GetOperatorHandle("op30", "SortOwnedBuffer") ?? OperatorProfileHandle.None;
                    long __op29OutputRows = 0L;
                    try
                    {
                        var __op20Scope = profileRecorder?.BeginOperatorValue(__op20Handle) ?? OperatorProfileValueScope.None;
                        OnPhaseChanged("compiled", QueryPhase.Begin);
                        __op20Scope.Dispose();
                        var __op21Scope = profileRecorder?.BeginOperatorValue(__op21Handle) ?? OperatorProfileValueScope.None;
                        OnPhaseChanged("compiled", QueryPhase.From);
                        __op21Scope.Dispose();
                        var __op22Scope = profileRecorder?.BeginOperatorValue(__op22Handle) ?? OperatorProfileValueScope.None;
                        var __sSchema = provider.GetSchema("#schema");
                        var sRowsProfile = profileRecorder?.CreateSourceRecorder("s");
                        var sRowsSource = SourceInvocation<Musoq.Evaluator.Tests.LibraryExecutionProviderQueryTestsFixtures.PartialBytes>.Open(__sSchema, "first", new SourceExecutionContext("s:1", sourceExecutionPlans["s:1"], token, __schemaColumns_compiled_s_0, sourceRuntimeSettingsBySourceContextId["s:1"], logger, OnDataSourceProgress, sRowsProfile == null ? SourceDiagnostics.None : sRowsProfile.CreateDiagnostics()) { WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["s:1"].Identity) }, global::Musoq.Schema.SourceArguments.Empty);
                        var sRows = sRowsProfile == null ? __musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Evaluator.Tests.LibraryExecutionProviderQueryTestsFixtures.PartialBytes>(sRowsSource.Chunks, __musoqProgressContext, "s:1") : sRowsSource.Chunks : ProfiledChunkedEnumerable<Musoq.Evaluator.Tests.LibraryExecutionProviderQueryTestsFixtures.PartialBytes>.Create(__musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Evaluator.Tests.LibraryExecutionProviderQueryTestsFixtures.PartialBytes>(sRowsSource.Chunks, __musoqProgressContext, "s:1") : sRowsSource.Chunks, sRowsProfile);
                        __op22Scope.Dispose();
                        var __op23Scope = profileRecorder?.BeginOperatorValue(__op23Handle) ?? OperatorProfileValueScope.None;
                        var result = new List<ResultShape0>();
                        __op23Scope.Dispose();
                        var __op24Scope = profileRecorder?.BeginOperatorValue(__op24Handle) ?? OperatorProfileValueScope.None;
                        OnPhaseChanged("compiled", QueryPhase.Select);
                        __op24Scope.Dispose();
                        long __op25InputRows = 0L;
                        long __op25OutputRows = 0L;
                        var __op25Scope = profileRecorder?.BeginOperatorValue(__op25Handle) ?? OperatorProfileValueScope.None;
                        try
                        {
                            foreach (var sChunk in sRows)
                            {
                                if (sChunk is global::Musoq.Schema.DataSources.RowChunk<Musoq.Evaluator.Tests.LibraryExecutionProviderQueryTestsFixtures.PartialBytes> sChunkView)
                                {
                                    if (sChunkView.Source is Musoq.Evaluator.Tests.LibraryExecutionProviderQueryTestsFixtures.PartialBytes[] sChunkViewArray)
                                    {
                                        int sChunkViewOffset = sChunkView.Offset;
                                        for (int sIndex = 0, sIndexCount = sChunkView.Count; sIndex < sIndexCount; ++sIndex)
                                        {
                                            if ((sIndex & 1023) == 0)
                                            {
                                                token.ThrowIfCancellationRequested();
                                            }

                                            var s = sChunkViewArray[sChunkViewOffset + sIndex];
                                            __op25InputRows++;
                                            __op25OutputRows++;
                                            int sPosition = s.Position;
                                            var __op27Scope = profileRecorder?.BeginOperatorValue(__op27Handle) ?? OperatorProfileValueScope.None;
                                            var _interpreter_Packet = new Musoq.Generated.Interpreters.Packet();
                                            var pRows = _interpreter_Packet.PartialInterpret(s.Data);
                                            __op27Scope.Dispose();
                                            long __op28InputRows = 0L;
                                            long __op28OutputRows = 0L;
                                            var __op28Scope = profileRecorder?.BeginOperatorValue(__op28Handle) ?? OperatorProfileValueScope.None;
                                            try
                                            {
                                                if (pRows != null)
                                                {
                                                    token.ThrowIfCancellationRequested();
                                                    var p = pRows;
                                                    __op28InputRows++;
                                                    __op28OutputRows++;
                                                    result.Add(new ResultShape0(sPosition, p.ParsedFields, p.ErrorField, p.BytesConsumed) { __musoqSequence = result.Count });
                                                    __op29OutputRows += 1;
                                                }
                                            }
                                            finally
                                            {
                                                __op28Scope.AddInputRows(__op28InputRows);
                                                __op28Scope.AddOutputRows(__op28OutputRows);
                                                __op28Scope.Dispose();
                                            }
                                        }

                                        continue;
                                    }

                                    if (sChunkView.Source is List<Musoq.Evaluator.Tests.LibraryExecutionProviderQueryTestsFixtures.PartialBytes> sChunkViewList)
                                    {
                                        int sChunkViewOffset = sChunkView.Offset;
                                        for (int sIndex = 0, sIndexCount = sChunkView.Count; sIndex < sIndexCount; ++sIndex)
                                        {
                                            if ((sIndex & 1023) == 0)
                                            {
                                                token.ThrowIfCancellationRequested();
                                            }

                                            var s = sChunkViewList[sChunkViewOffset + sIndex];
                                            __op25InputRows++;
                                            __op25OutputRows++;
                                            int sPosition = s.Position;
                                            var __op27Scope = profileRecorder?.BeginOperatorValue(__op27Handle) ?? OperatorProfileValueScope.None;
                                            var _interpreter_Packet = new Musoq.Generated.Interpreters.Packet();
                                            var pRows = _interpreter_Packet.PartialInterpret(s.Data);
                                            __op27Scope.Dispose();
                                            long __op28InputRows = 0L;
                                            long __op28OutputRows = 0L;
                                            var __op28Scope = profileRecorder?.BeginOperatorValue(__op28Handle) ?? OperatorProfileValueScope.None;
                                            try
                                            {
                                                if (pRows != null)
                                                {
                                                    token.ThrowIfCancellationRequested();
                                                    var p = pRows;
                                                    __op28InputRows++;
                                                    __op28OutputRows++;
                                                    result.Add(new ResultShape0(sPosition, p.ParsedFields, p.ErrorField, p.BytesConsumed) { __musoqSequence = result.Count });
                                                    __op29OutputRows += 1;
                                                }
                                            }
                                            finally
                                            {
                                                __op28Scope.AddInputRows(__op28InputRows);
                                                __op28Scope.AddOutputRows(__op28OutputRows);
                                                __op28Scope.Dispose();
                                            }
                                        }

                                        continue;
                                    }
                                }

                                for (int sIndex = 0, sIndexCount = sChunk.Count; sIndex < sIndexCount; ++sIndex)
                                {
                                    if ((sIndex & 1023) == 0)
                                    {
                                        token.ThrowIfCancellationRequested();
                                    }

                                    var s = sChunk[sIndex];
                                    __op25InputRows++;
                                    __op25OutputRows++;
                                    int sPosition = s.Position;
                                    var __op27Scope = profileRecorder?.BeginOperatorValue(__op27Handle) ?? OperatorProfileValueScope.None;
                                    var _interpreter_Packet = new Musoq.Generated.Interpreters.Packet();
                                    var pRows = _interpreter_Packet.PartialInterpret(s.Data);
                                    __op27Scope.Dispose();
                                    long __op28InputRows = 0L;
                                    long __op28OutputRows = 0L;
                                    var __op28Scope = profileRecorder?.BeginOperatorValue(__op28Handle) ?? OperatorProfileValueScope.None;
                                    try
                                    {
                                        if (pRows != null)
                                        {
                                            token.ThrowIfCancellationRequested();
                                            var p = pRows;
                                            __op28InputRows++;
                                            __op28OutputRows++;
                                            result.Add(new ResultShape0(sPosition, p.ParsedFields, p.ErrorField, p.BytesConsumed) { __musoqSequence = result.Count });
                                            __op29OutputRows += 1;
                                        }
                                    }
                                    finally
                                    {
                                        __op28Scope.AddInputRows(__op28InputRows);
                                        __op28Scope.AddOutputRows(__op28OutputRows);
                                        __op28Scope.Dispose();
                                    }
                                }
                            }
                        }
                        finally
                        {
                            __op25Scope.AddInputRows(__op25InputRows);
                            __op25Scope.AddOutputRows(__op25OutputRows);
                            __op25Scope.Dispose();
                        }

                        var __op30Scope = profileRecorder?.BeginOperatorValue(__op30Handle) ?? OperatorProfileValueScope.None;
                        __op30Scope.AddInputRows(result.Count);
                        EvaluationHelper.SortRecordsIfUnordered(result, Comparer<ResultShape0>.Create((left, right) =>
                        {
                            var comparison = left.Position.CompareTo(right.Position);
                            if (comparison != 0)
                                return comparison;
                            return left.__musoqSequence.CompareTo(right.__musoqSequence);
                        }));
                        __op30Scope.AddOutputRows(result.Count);
                        __op30Scope.Dispose();
                        return result;
                    }
                    finally
                    {
                        if (__op29OutputRows > 0L)
                            profileRecorder?.AddOperatorOutputRows(__op29Handle, __op29OutputRows);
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
            catch (Exception __profileException)when (profileRecorder != null && profileRecorder.RecordActiveOperatorException(__profileException, __profileScopeDepth))
            {
                profileRecorder.DisposeActiveOperatorScopes(__profileScopeDepth);
                throw;
            }
        }

        private sealed class ResultShape0 : Row
        {
            public ResultShape0(int Position, Musoq.Generated.Interpreters.Packet ParsedFields, string ErrorField, int BytesConsumed)
            {
                this.Position = Position;
                this.ParsedFields = ParsedFields;
                this.ErrorField = ErrorField;
                this.BytesConsumed = BytesConsumed;
            }

            public int BytesConsumed { get; }
            public override int Count => 4;
            public string ErrorField { get; }
            public Musoq.Generated.Interpreters.Packet ParsedFields { get; }
            public int Position { get; }
            public int __musoqSequence { get; init; }

            public override T GetValue<T>(int columnIndex) => columnIndex switch
            {
                0 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.Position),
                1 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, Musoq.Generated.Interpreters.Packet>(this.ParsedFields),
                2 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, string>(this.ErrorField),
                3 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.BytesConsumed),
                _ => throw new ArgumentOutOfRangeException(nameof(columnIndex))
            };
            public override void VisitColumns<TVisitor>(ref TVisitor visitor)
            {
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(0, this.Position, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(1, this.ParsedFields, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(2, this.ErrorField, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(3, this.BytesConsumed, ref visitor);
            }
        }
    }
} // === SYNTAX TREE 1 ===
// <auto-generated>
// This code was generated by Musoq Interpretation Schema code generator.
// Do not modify this file directly.
// </auto-generated>
#nullable enable
using  System ;  using  System . Buffers . Binary ;  using  System . Collections . Generic ;  using  System . Dynamic ;  using  Musoq . Schema . Interpreters ; 

namespace Musoq.Generated.Interpreters
{
    /// <summary>
    /// Generated interpreter for binary schema 'Packet'.
    /// </summary>
    [global::System.Text.Json.Serialization.JsonConverter(typeof(global::Musoq.Plugins.JsonPayloadConverterFactory))]
    public sealed class Packet : BytesInterpreterBase<Packet>, IBytesInterpreterStatus<Packet>, IParserCompletionLayoutSource, global::Musoq.Plugins.IJsonPayload
    {
        public int Amount { get; set; }
        public byte Currency { get; set; }

        private static readonly global::Musoq.Schema.Interpreters.ParserCompletionLayout __musoqCompletionLayout = new(new string[] { "Amount", "Currency" });
        global::Musoq.Schema.Interpreters.ParserCompletionLayout global::Musoq.Schema.Interpreters.IParserCompletionLayoutSource.CompletionLayout => __musoqCompletionLayout;

        private System.Collections.Generic.IReadOnlySet<string>? __completedFieldNames;
        public bool IsFieldComplete(string name) => __completedFieldNames?.Contains(name) ?? true;
        protected override void AttachPartialFieldNames(Packet value, System.Collections.Generic.IReadOnlySet<string> completedFields)
        {
            value.__completedFieldNames = completedFields;
        }

        public void WriteJson(global::System.Text.Json.Utf8JsonWriter writer, global::System.Text.Json.JsonSerializerOptions? options = null)
        {
            writer.WriteStartObject();
            if (IsFieldComplete("Amount"))
            {
                writer.WritePropertyName("Amount");
                var fieldValue = this.Amount;
                global::Musoq.Plugins.JsonPayloadWriter.Write(writer, in fieldValue, options);
            }

            if (IsFieldComplete("Currency"))
            {
                writer.WritePropertyName("Currency");
                var fieldValue = this.Currency;
                global::Musoq.Plugins.JsonPayloadWriter.Write(writer, in fieldValue, options);
            }

            writer.WriteEndObject();
        }

        public override string SchemaName => "Packet";

        public override Packet InterpretAt(ReadOnlySpan<byte> data, int offset) => ((global::Musoq.Schema.Interpreters.IBytesInterpreterStatus<Packet>)this).ReadAt(data, offset).GetValueOrThrow();
        global::Musoq.Schema.Interpreters.ParseAttempt<Packet> global::Musoq.Schema.Interpreters.IBytesInterpreterStatus<Packet>.ReadAt(ReadOnlySpan<byte> data, int offset)
        {
            Packet? __parsedValue = null;
            try
            {
                if (base.InitializeParsePositionStatus(data, offset)is { } __musoqReadFailure0)
                {
                    return global::Musoq.Schema.Interpreters.ParseAttempt<Packet>.Failed(__parsedValue, __musoqReadFailure0);
                }

                SetCurrentField(null);
                __parsedValue = new Packet();
                RecordParsedValue(__parsedValue);
                SetCurrentField("Amount");
                if (base.PrepareByteInputStatus(data, 4)is { } __musoqReadFailure1)
                {
                    return global::Musoq.Schema.Interpreters.ParseAttempt<Packet>.Failed(__parsedValue, __musoqReadFailure1);
                }

                var _field6_Amount = global::System.Buffers.Binary.BinaryPrimitives.ReadInt32LittleEndian(base.TakePreparedBytes(data, 4));
                __parsedValue.Amount = _field6_Amount;
                base.RecordParsedFieldSlot(0);
                SetCurrentField("Currency");
                if (base.PrepareByteInputStatus(data, 1)is { } __musoqReadFailure2)
                {
                    return global::Musoq.Schema.Interpreters.ParseAttempt<Packet>.Failed(__parsedValue, __musoqReadFailure2);
                }

                var _field8_Currency = base.TakePreparedBytes(data, 1)[0];
                __parsedValue.Currency = _field8_Currency;
                base.RecordParsedFieldSlot(1);
                return global::Musoq.Schema.Interpreters.ParseAttempt<Packet>.Success(__parsedValue);
            }
            catch (global::Musoq.Schema.Interpreters.ParseException __parseFailure)
            {
                return global::Musoq.Schema.Interpreters.ParseAttempt<Packet>.Failed(__parsedValue, global::Musoq.Schema.Interpreters.ParseFailure.FromException(__parseFailure));
            }
        }
    }
}
