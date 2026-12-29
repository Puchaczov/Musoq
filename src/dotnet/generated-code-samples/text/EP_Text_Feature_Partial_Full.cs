// === Parsed Query ===
/*
text Alert { Channel: chars[4], Separator: literal '::', Body: rest }; select r.Id as Id, p.BytesConsumed as Consumed, p.ErrorField as Fault from perf.rows() r cross apply PartialParse<Alert>(r.Text) p order by r.Id
*/

// === Logical Plan ===
/*
MultiStatement
  Project [r.Id as r.Id, r.Text as r.Text, p.ErrorField as p.ErrorField, p.BytesConsumed as p.BytesConsumed]
    Apply [Cross]
      SchemaScan [#perf.rows() as r]
      InterpretSource [#Alert(r.Text) as p]
  Sort [r.Id]
    Project [r.Id as Id, p.BytesConsumed as Consumed, p.ErrorField as Fault]
      CteRef [rp as rp]
*/

// === Physical Plan ===
/*
PhysicalSort [r.Id]
  PhysicalProject [r.Id as Id, p.BytesConsumed as Consumed, p.ErrorField as Fault]
    PhysicalNestedLoopApply [Cross]
      PhysicalSchemaScan [#perf.rows() as r]
      PhysicalInterpretSource [#Alert(r.Text) as p] [reusable scalar reader] [partial metadata] [text fields: Body=Discard, Channel=Discard]
*/

// === Execution Plan ===
/*
ExecutionPlan [compiled]
  Shapes
    SourceEntity [r: PerformanceRow]
      Id: int <- property Id
      Text: string <- property Text
    SourceEntity [p: object]
      ParsedFields: object <- property ParsedFields
      ErrorField: string <- property ErrorField
      ErrorMessage: string <- property ErrorMessage
      BytesConsumed: int <- property BytesConsumed
      CompletedFields: IReadOnlySet<string> <- property CompletedFields
      IsSuccess: bool <- property IsSuccess
      BitOffset: int <- property BitOffset
    Generated [ResultRow0]
      Id: int <- field Id
      Consumed: int <- field Consumed
      Fault: string <- field Fault

  Body
    PhaseBoundary [Begin]
    PhaseBoundary [From]
    SourceScan [r: PerformanceRow] -> rRows
    Let [pRowsReaderBuffer: object = NULL]
    CreateShapeRows [result: ResultShape0 from ResultRow0]
    PhaseBoundary [Select]
    ChunkedForEach [r in rRows]
      Let [rId: int = r.Id]
      InterpretSource [Alert.PartialParse(r.Text) -> pRows]
      Assign [pRowsReaderBuffer = pRows]
      ScalarForEach [p in pRows]
        AppendShape [result <- ResultShape0(Id: rId, Consumed: p.BytesConsumed, Fault: p.ErrorField)]
    SortOwnedBuffer [result by Id ASC, stable sequence __musoqSequence] (adaptive)
    CompleteResult [resultSorted: ResultShape0 from owned buffer result]
*/

// === Generated C# ===

// === SyntaxTree:  ===
namespace Sample_EP_Text_Feature_Partial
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
        private static readonly IReadOnlyCollection<ISchemaColumn> __schemaColumns_compiled_r_0 = Array.AsReadOnly(new ISchemaColumn[] { new Column("Id", typeof(int), 0), new Column("Text", typeof(string), 1) });
        private static readonly Column[] __columns_compiled_result_1 = new Column[]
        {
            new Column("Id", typeof(int), 0),
            new Column("Consumed", typeof(int), 1),
            new Column("Fault", typeof(string), 2)
        };
        public ISchemaProvider Provider { get; set; }
        public IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> SourceRuntimeSettingsBySourceContextId { get; set; }
        public IReadOnlyDictionary<string, IReadOnlyList<SourceRuntimeSettingDescription>> SourceRuntimeSettingDescriptionsBySourceContextId { get; set; }
        public IReadOnlyDictionary<string, SourceExecutionPlan> SourceExecutionPlans { get; set; }
        public ILogger Logger { get; set; }
        public TypedParameterSnapshot TypedParameters { get; set; } = TypedParameterSnapshot.Empty;
        public IReadOnlyList<ScriptParameterDefinition> ParameterDefinitions { get; } = Array.Empty<ScriptParameterDefinition>();
        public IReadOnlyList<ScriptParameterContract> ParameterContracts { get; } = Array.Empty<ScriptParameterContract>();
        public ResultColumns ResultColumns { get; } = new ResultColumns(__columns_compiled_result_1);
        public ResultColumns ProfileColumns => ResultColumns;

        public event QueryPhaseEventHandler PhaseChanged;
        public event DataSourceEventHandler DataSourceProgress;
        public event QueryProgressEventHandler QueryProgress;
        public IEnumerable<IReadOnlyRow> Stream(QueryRunContext queryContext)
        {
            return ComputeRows_compiled_0(queryContext);
        }

        public IEnumerable<Row> RunWithProfile(QueryRunContext queryContext, QueryProfileRecorder profileRecorder)
        {
            ArgumentNullException.ThrowIfNull(profileRecorder);
            return ComputeRows_compiled_0_Profiled(queryContext, profileRecorder);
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
                var __rSchema = provider.GetSchema("#perf");
                var rRowsSource = SourceInvocation<Musoq.Benchmarks.Scenarios.PerformanceRow>.Open(__rSchema, "rows", new SourceExecutionContext("r:1", sourceExecutionPlans["r:1"], token, __schemaColumns_compiled_r_0, sourceRuntimeSettingsBySourceContextId["r:1"], logger, OnDataSourceProgress) { WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["r:1"].Identity) }, global::Musoq.Schema.SourceArguments.Empty);
                var rRows = __musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Benchmarks.Scenarios.PerformanceRow>(rRowsSource.Chunks, __musoqProgressContext, "r:1") : rRowsSource.Chunks;
                Musoq.Generated.Interpreters.__MusoqMetadataReader0.Alert pRowsReaderBuffer = null;
                var result = new List<ResultShape0>();
                OnPhaseChanged("compiled", QueryPhase.Select);
                foreach (var rChunk in rRows)
                {
                    if (rChunk is global::Musoq.Schema.DataSources.RowChunk<Musoq.Benchmarks.Scenarios.PerformanceRow> rChunkView)
                    {
                        if (rChunkView.Source is Musoq.Benchmarks.Scenarios.PerformanceRow[] rChunkViewArray)
                        {
                            int rChunkViewOffset = rChunkView.Offset;
                            for (int rIndex = 0, rIndexCount = rChunkView.Count; rIndex < rIndexCount; ++rIndex)
                            {
                                if ((rIndex & 1023) == 0)
                                {
                                    token.ThrowIfCancellationRequested();
                                }

                                var r = rChunkViewArray[rChunkViewOffset + rIndex];
                                int rId = r.Id;
                                var _interpreter_Alert = (pRowsReaderBuffer ?? new Musoq.Generated.Interpreters.__MusoqMetadataReader0.Alert());
                                var pRows = _interpreter_Alert.__MusoqReadMetadata(r.Text);
                                pRowsReaderBuffer = pRows;
                                if (pRows != null)
                                {
                                    token.ThrowIfCancellationRequested();
                                    var p = pRows;
                                    result.Add(new ResultShape0(rId, p.BytesConsumed, p.ErrorField) { __musoqSequence = result.Count });
                                }
                            }

                            continue;
                        }

                        if (rChunkView.Source is List<Musoq.Benchmarks.Scenarios.PerformanceRow> rChunkViewList)
                        {
                            int rChunkViewOffset = rChunkView.Offset;
                            for (int rIndex = 0, rIndexCount = rChunkView.Count; rIndex < rIndexCount; ++rIndex)
                            {
                                if ((rIndex & 1023) == 0)
                                {
                                    token.ThrowIfCancellationRequested();
                                }

                                var r = rChunkViewList[rChunkViewOffset + rIndex];
                                int rId = r.Id;
                                var _interpreter_Alert = (pRowsReaderBuffer ?? new Musoq.Generated.Interpreters.__MusoqMetadataReader0.Alert());
                                var pRows = _interpreter_Alert.__MusoqReadMetadata(r.Text);
                                pRowsReaderBuffer = pRows;
                                if (pRows != null)
                                {
                                    token.ThrowIfCancellationRequested();
                                    var p = pRows;
                                    result.Add(new ResultShape0(rId, p.BytesConsumed, p.ErrorField) { __musoqSequence = result.Count });
                                }
                            }

                            continue;
                        }
                    }

                    for (int rIndex = 0, rIndexCount = rChunk.Count; rIndex < rIndexCount; ++rIndex)
                    {
                        if ((rIndex & 1023) == 0)
                        {
                            token.ThrowIfCancellationRequested();
                        }

                        var r = rChunk[rIndex];
                        int rId = r.Id;
                        var _interpreter_Alert = (pRowsReaderBuffer ?? new Musoq.Generated.Interpreters.__MusoqMetadataReader0.Alert());
                        var pRows = _interpreter_Alert.__MusoqReadMetadata(r.Text);
                        pRowsReaderBuffer = pRows;
                        if (pRows != null)
                        {
                            token.ThrowIfCancellationRequested();
                            var p = pRows;
                            result.Add(new ResultShape0(rId, p.BytesConsumed, p.ErrorField) { __musoqSequence = result.Count });
                        }
                    }
                }

                EvaluationHelper.SortRecordsIfUnordered(result, Comparer<ResultShape0>.Create((left, right) =>
                {
                    var comparison = left.Id.CompareTo(right.Id);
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
                    var __op19Handle = profileRecorder?.GetOperatorHandle("op19", "PhaseBoundary") ?? OperatorProfileHandle.None;
                    var __op20Handle = profileRecorder?.GetOperatorHandle("op20", "PhaseBoundary") ?? OperatorProfileHandle.None;
                    var __op21Handle = profileRecorder?.GetOperatorHandle("op21", "SourceScan") ?? OperatorProfileHandle.None;
                    var __op23Handle = profileRecorder?.GetOperatorHandle("op23", "CreateShapeRows") ?? OperatorProfileHandle.None;
                    var __op24Handle = profileRecorder?.GetOperatorHandle("op24", "PhaseBoundary") ?? OperatorProfileHandle.None;
                    var __op25Handle = profileRecorder?.GetOperatorHandle("op25", "ChunkedForEach") ?? OperatorProfileHandle.None;
                    var __op27Handle = profileRecorder?.GetOperatorHandle("op27", "InterpretSource") ?? OperatorProfileHandle.None;
                    var __op29Handle = profileRecorder?.GetOperatorHandle("op29", "ScalarForEach") ?? OperatorProfileHandle.None;
                    var __op30Handle = profileRecorder?.GetOperatorHandle("op30", "AppendShape") ?? OperatorProfileHandle.None;
                    var __op31Handle = profileRecorder?.GetOperatorHandle("op31", "SortOwnedBuffer") ?? OperatorProfileHandle.None;
                    long __op30OutputRows = 0L;
                    try
                    {
                        var __op19Scope = profileRecorder?.BeginOperatorValue(__op19Handle) ?? OperatorProfileValueScope.None;
                        OnPhaseChanged("compiled", QueryPhase.Begin);
                        __op19Scope.Dispose();
                        var __op20Scope = profileRecorder?.BeginOperatorValue(__op20Handle) ?? OperatorProfileValueScope.None;
                        OnPhaseChanged("compiled", QueryPhase.From);
                        __op20Scope.Dispose();
                        var __op21Scope = profileRecorder?.BeginOperatorValue(__op21Handle) ?? OperatorProfileValueScope.None;
                        var __rSchema = provider.GetSchema("#perf");
                        var rRowsProfile = profileRecorder?.CreateSourceRecorder("r");
                        var rRowsSource = SourceInvocation<Musoq.Benchmarks.Scenarios.PerformanceRow>.Open(__rSchema, "rows", new SourceExecutionContext("r:1", sourceExecutionPlans["r:1"], token, __schemaColumns_compiled_r_0, sourceRuntimeSettingsBySourceContextId["r:1"], logger, OnDataSourceProgress, rRowsProfile == null ? SourceDiagnostics.None : rRowsProfile.CreateDiagnostics()) { WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["r:1"].Identity) }, global::Musoq.Schema.SourceArguments.Empty);
                        var rRows = rRowsProfile == null ? __musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Benchmarks.Scenarios.PerformanceRow>(rRowsSource.Chunks, __musoqProgressContext, "r:1") : rRowsSource.Chunks : ProfiledChunkedEnumerable<Musoq.Benchmarks.Scenarios.PerformanceRow>.Create(__musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Benchmarks.Scenarios.PerformanceRow>(rRowsSource.Chunks, __musoqProgressContext, "r:1") : rRowsSource.Chunks, rRowsProfile);
                        __op21Scope.Dispose();
                        Musoq.Generated.Interpreters.__MusoqMetadataReader0.Alert pRowsReaderBuffer = null;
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
                            foreach (var rChunk in rRows)
                            {
                                if (rChunk is global::Musoq.Schema.DataSources.RowChunk<Musoq.Benchmarks.Scenarios.PerformanceRow> rChunkView)
                                {
                                    if (rChunkView.Source is Musoq.Benchmarks.Scenarios.PerformanceRow[] rChunkViewArray)
                                    {
                                        int rChunkViewOffset = rChunkView.Offset;
                                        for (int rIndex = 0, rIndexCount = rChunkView.Count; rIndex < rIndexCount; ++rIndex)
                                        {
                                            if ((rIndex & 1023) == 0)
                                            {
                                                token.ThrowIfCancellationRequested();
                                            }

                                            var r = rChunkViewArray[rChunkViewOffset + rIndex];
                                            __op25InputRows++;
                                            __op25OutputRows++;
                                            int rId = r.Id;
                                            var __op27Scope = profileRecorder?.BeginOperatorValue(__op27Handle) ?? OperatorProfileValueScope.None;
                                            var _interpreter_Alert = (pRowsReaderBuffer ?? new Musoq.Generated.Interpreters.__MusoqMetadataReader0.Alert());
                                            var pRows = _interpreter_Alert.__MusoqReadMetadata(r.Text);
                                            __op27Scope.Dispose();
                                            pRowsReaderBuffer = pRows;
                                            long __op29InputRows = 0L;
                                            long __op29OutputRows = 0L;
                                            var __op29Scope = profileRecorder?.BeginOperatorValue(__op29Handle) ?? OperatorProfileValueScope.None;
                                            try
                                            {
                                                if (pRows != null)
                                                {
                                                    token.ThrowIfCancellationRequested();
                                                    var p = pRows;
                                                    __op29InputRows++;
                                                    __op29OutputRows++;
                                                    result.Add(new ResultShape0(rId, p.BytesConsumed, p.ErrorField) { __musoqSequence = result.Count });
                                                    __op30OutputRows += 1;
                                                }
                                            }
                                            finally
                                            {
                                                __op29Scope.AddInputRows(__op29InputRows);
                                                __op29Scope.AddOutputRows(__op29OutputRows);
                                                __op29Scope.Dispose();
                                            }
                                        }

                                        continue;
                                    }

                                    if (rChunkView.Source is List<Musoq.Benchmarks.Scenarios.PerformanceRow> rChunkViewList)
                                    {
                                        int rChunkViewOffset = rChunkView.Offset;
                                        for (int rIndex = 0, rIndexCount = rChunkView.Count; rIndex < rIndexCount; ++rIndex)
                                        {
                                            if ((rIndex & 1023) == 0)
                                            {
                                                token.ThrowIfCancellationRequested();
                                            }

                                            var r = rChunkViewList[rChunkViewOffset + rIndex];
                                            __op25InputRows++;
                                            __op25OutputRows++;
                                            int rId = r.Id;
                                            var __op27Scope = profileRecorder?.BeginOperatorValue(__op27Handle) ?? OperatorProfileValueScope.None;
                                            var _interpreter_Alert = (pRowsReaderBuffer ?? new Musoq.Generated.Interpreters.__MusoqMetadataReader0.Alert());
                                            var pRows = _interpreter_Alert.__MusoqReadMetadata(r.Text);
                                            __op27Scope.Dispose();
                                            pRowsReaderBuffer = pRows;
                                            long __op29InputRows = 0L;
                                            long __op29OutputRows = 0L;
                                            var __op29Scope = profileRecorder?.BeginOperatorValue(__op29Handle) ?? OperatorProfileValueScope.None;
                                            try
                                            {
                                                if (pRows != null)
                                                {
                                                    token.ThrowIfCancellationRequested();
                                                    var p = pRows;
                                                    __op29InputRows++;
                                                    __op29OutputRows++;
                                                    result.Add(new ResultShape0(rId, p.BytesConsumed, p.ErrorField) { __musoqSequence = result.Count });
                                                    __op30OutputRows += 1;
                                                }
                                            }
                                            finally
                                            {
                                                __op29Scope.AddInputRows(__op29InputRows);
                                                __op29Scope.AddOutputRows(__op29OutputRows);
                                                __op29Scope.Dispose();
                                            }
                                        }

                                        continue;
                                    }
                                }

                                for (int rIndex = 0, rIndexCount = rChunk.Count; rIndex < rIndexCount; ++rIndex)
                                {
                                    if ((rIndex & 1023) == 0)
                                    {
                                        token.ThrowIfCancellationRequested();
                                    }

                                    var r = rChunk[rIndex];
                                    __op25InputRows++;
                                    __op25OutputRows++;
                                    int rId = r.Id;
                                    var __op27Scope = profileRecorder?.BeginOperatorValue(__op27Handle) ?? OperatorProfileValueScope.None;
                                    var _interpreter_Alert = (pRowsReaderBuffer ?? new Musoq.Generated.Interpreters.__MusoqMetadataReader0.Alert());
                                    var pRows = _interpreter_Alert.__MusoqReadMetadata(r.Text);
                                    __op27Scope.Dispose();
                                    pRowsReaderBuffer = pRows;
                                    long __op29InputRows = 0L;
                                    long __op29OutputRows = 0L;
                                    var __op29Scope = profileRecorder?.BeginOperatorValue(__op29Handle) ?? OperatorProfileValueScope.None;
                                    try
                                    {
                                        if (pRows != null)
                                        {
                                            token.ThrowIfCancellationRequested();
                                            var p = pRows;
                                            __op29InputRows++;
                                            __op29OutputRows++;
                                            result.Add(new ResultShape0(rId, p.BytesConsumed, p.ErrorField) { __musoqSequence = result.Count });
                                            __op30OutputRows += 1;
                                        }
                                    }
                                    finally
                                    {
                                        __op29Scope.AddInputRows(__op29InputRows);
                                        __op29Scope.AddOutputRows(__op29OutputRows);
                                        __op29Scope.Dispose();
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

                        var __op31Scope = profileRecorder?.BeginOperatorValue(__op31Handle) ?? OperatorProfileValueScope.None;
                        __op31Scope.AddInputRows(result.Count);
                        EvaluationHelper.SortRecordsIfUnordered(result, Comparer<ResultShape0>.Create((left, right) =>
                        {
                            var comparison = left.Id.CompareTo(right.Id);
                            if (comparison != 0)
                                return comparison;
                            return left.__musoqSequence.CompareTo(right.__musoqSequence);
                        }));
                        __op31Scope.AddOutputRows(result.Count);
                        __op31Scope.Dispose();
                        return result;
                    }
                    finally
                    {
                        if (__op30OutputRows > 0L)
                            profileRecorder?.AddOperatorOutputRows(__op30Handle, __op30OutputRows);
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

        private IEnumerable<ResultShape0> ComputeRows_compiled_0_Profiled(QueryRunContext queryContext, QueryProfileRecorder profileRecorder)
        {
            return ComputeShapeRows_compiled_0_Profiled(queryContext, profileRecorder);
        }

        private IEnumerable<ResultShape0> ComputeRows_compiled_0(QueryRunContext queryContext)
        {
            return ComputeShapeRows_compiled_0(queryContext);
        }

        private sealed class ResultShape0 : Row
        {
            public ResultShape0(int Id, int Consumed, string Fault)
            {
                this.Id = Id;
                this.Consumed = Consumed;
                this.Fault = Fault;
            }

            public int Id { get; }
            public int Consumed { get; }
            public string Fault { get; }
            public override int Count => 3;

            public override void VisitColumns<TVisitor>(ref TVisitor visitor)
            {
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(0, this.Id, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(1, this.Consumed, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(2, this.Fault, ref visitor);
            }

            public override T GetValue<T>(int columnIndex) => columnIndex switch
            {
                0 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.Id),
                1 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.Consumed),
                2 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, string>(this.Fault),
                _ => throw new ArgumentOutOfRangeException(nameof(columnIndex))};
            public int __musoqSequence { get; init; }
        }
    }
}

// === SyntaxTree:  ===
// <auto-generated>
// This code was generated by Musoq Interpretation Schema code generator.
// Do not modify this file directly.
// </auto-generated>
#nullable enable
using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Dynamic;
using Musoq.Schema.Interpreters;

namespace Musoq.Generated.Interpreters
{
    /// <summary>
    /// Generated interpreter for text schema 'Alert'.
    /// </summary>
    [global::System.Text.Json.Serialization.JsonConverter(typeof(global::Musoq.Plugins.JsonPayloadConverterFactory))]
    public sealed class Alert : TextInterpreterBase<Alert>, ITextInterpreterStatus<Alert>, IParserCompletionLayoutSource, global::Musoq.Plugins.IJsonPayload
    {
        public string? Channel { get; set; }
        public string? Separator { get; set; }
        public string? Body { get; set; }

        private static readonly global::Musoq.Schema.Interpreters.ParserCompletionLayout __musoqCompletionLayout = new(new string[] { "Channel", "Separator", "Body" });
        global::Musoq.Schema.Interpreters.ParserCompletionLayout global::Musoq.Schema.Interpreters.IParserCompletionLayoutSource.CompletionLayout => __musoqCompletionLayout;

        private System.Collections.Generic.IReadOnlySet<string>? __completedFieldNames;
        public bool IsFieldComplete(string name) => __completedFieldNames?.Contains(name) ?? true;
        protected override void AttachPartialFieldNames(Alert value, System.Collections.Generic.IReadOnlySet<string> completedFields)
        {
            value.__completedFieldNames = completedFields;
        }

        public void WriteJson(global::System.Text.Json.Utf8JsonWriter writer, global::System.Text.Json.JsonSerializerOptions? options = null)
        {
            writer.WriteStartObject();
            if (IsFieldComplete("Channel"))
            {
                writer.WritePropertyName("Channel");
                var fieldValue = this.Channel;
                global::Musoq.Plugins.JsonPayloadWriter.Write(writer, in fieldValue, options);
            }

            if (IsFieldComplete("Separator"))
            {
                writer.WritePropertyName("Separator");
                var fieldValue = this.Separator;
                global::Musoq.Plugins.JsonPayloadWriter.Write(writer, in fieldValue, options);
            }

            if (IsFieldComplete("Body"))
            {
                writer.WritePropertyName("Body");
                var fieldValue = this.Body;
                global::Musoq.Plugins.JsonPayloadWriter.Write(writer, in fieldValue, options);
            }

            writer.WriteEndObject();
        }

        public override string SchemaName => "Alert";

        public override Alert ParseAt(ReadOnlySpan<char> data, int offset)
        {
            var input = new global::Musoq.Schema.Interpreters.TextParseInput(data);
            return ((global::Musoq.Schema.Interpreters.ITextInterpreterStatus<Alert>)this).ReadAt(ref input, offset).GetValueOrThrow();
        }

        global::Musoq.Schema.Interpreters.ParseAttempt<Alert> global::Musoq.Schema.Interpreters.ITextInterpreterStatus<Alert>.ReadAt(ref global::Musoq.Schema.Interpreters.TextParseInput __musoqTextInput, int offset)
        {
            var data = __musoqTextInput.Text;
            Alert? __parsedValue = null;
            try
            {
                ParsePosition = offset;
                SetCurrentField(null);
                __parsedValue = new Alert();
                RecordParsedValue(__parsedValue);
                SetCurrentField("Channel");
                var __musoqReadResult0 = base.ReadCharsStatus(data, 4, fieldName: "Channel");
                if (!__musoqReadResult0.Succeeded)
                {
                    return global::Musoq.Schema.Interpreters.ParseAttempt<Alert>.Failed(__parsedValue, __musoqReadResult0.Failure!);
                }

                var _field7_Channel = __musoqReadResult0.Value!;
                __parsedValue.Channel = _field7_Channel;
                base.RecordParsedFieldSlot(0);
                SetCurrentField("Separator");
                var __musoqReadResult1 = base.ExpectLiteralStatus(ref __musoqTextInput, "::", fieldName: "Separator");
                if (!__musoqReadResult1.Succeeded)
                {
                    return global::Musoq.Schema.Interpreters.ParseAttempt<Alert>.Failed(__parsedValue, __musoqReadResult1.Failure!);
                }

                var _field9_Separator = __musoqReadResult1.Value!;
                __parsedValue.Separator = _field9_Separator;
                base.RecordParsedFieldSlot(1);
                SetCurrentField("Body");
                var __musoqReadResult2 = base.ReadRestStatus(data, fieldName: "Body");
                if (!__musoqReadResult2.Succeeded)
                {
                    return global::Musoq.Schema.Interpreters.ParseAttempt<Alert>.Failed(__parsedValue, __musoqReadResult2.Failure!);
                }

                var _field4_Body = __musoqReadResult2.Value!;
                __parsedValue.Body = _field4_Body;
                base.RecordParsedFieldSlot(2);
                return global::Musoq.Schema.Interpreters.ParseAttempt<Alert>.Success(__parsedValue);
            }
            catch (global::Musoq.Schema.Interpreters.ParseException __parseFailure)
            {
                return global::Musoq.Schema.Interpreters.ParseAttempt<Alert>.Failed(__parsedValue, global::Musoq.Schema.Interpreters.ParseFailure.FromException(__parseFailure));
            }
        }
    }

    internal static class __MusoqMetadataReader0
    {
        /// <summary>
        /// Generated interpreter for text schema 'Alert'.
        /// </summary>
        [global::System.Text.Json.Serialization.JsonConverter(typeof(global::Musoq.Plugins.JsonPayloadConverterFactory))]
        public sealed class Alert : TextInterpreterBase<Alert>, ITextInterpreterStatus<Alert>, IParserCompletionLayoutSource, global::Musoq.Plugins.IJsonPayload
        {
            public string? Channel { get; set; }
            public string? Separator { get; set; }
            public string? Body { get; set; }

            private static readonly global::Musoq.Schema.Interpreters.ParserCompletionLayout __musoqCompletionLayout = new(new string[] { "Channel", "Separator", "Body" });
            global::Musoq.Schema.Interpreters.ParserCompletionLayout global::Musoq.Schema.Interpreters.IParserCompletionLayoutSource.CompletionLayout => __musoqCompletionLayout;

            private System.Collections.Generic.IReadOnlySet<string>? __completedFieldNames;
            public bool IsFieldComplete(string name) => __completedFieldNames?.Contains(name) ?? true;
            protected override void AttachPartialFieldNames(Alert value, System.Collections.Generic.IReadOnlySet<string> completedFields)
            {
                value.__completedFieldNames = completedFields;
            }

            public void WriteJson(global::System.Text.Json.Utf8JsonWriter writer, global::System.Text.Json.JsonSerializerOptions? options = null)
            {
                writer.WriteStartObject();
                if (IsFieldComplete("Channel"))
                {
                    writer.WritePropertyName("Channel");
                    var fieldValue = this.Channel;
                    global::Musoq.Plugins.JsonPayloadWriter.Write(writer, in fieldValue, options);
                }

                if (IsFieldComplete("Separator"))
                {
                    writer.WritePropertyName("Separator");
                    var fieldValue = this.Separator;
                    global::Musoq.Plugins.JsonPayloadWriter.Write(writer, in fieldValue, options);
                }

                if (IsFieldComplete("Body"))
                {
                    writer.WritePropertyName("Body");
                    var fieldValue = this.Body;
                    global::Musoq.Plugins.JsonPayloadWriter.Write(writer, in fieldValue, options);
                }

                writer.WriteEndObject();
            }

            public override string SchemaName => "Alert";
            public int BytesConsumed => CharsConsumed;
            public int BitOffset => 0;
            public string? ErrorField { get; private set; }
            public bool IsSuccess => ErrorField is null;

            internal Alert __MusoqReadMetadata(string? text)
            {
                ErrorField = null;
                var attempt = global::Musoq.Schema.Interpreters.InterpretationStatus.ReadAt(this, text.AsSpan(), 0);
                ErrorField = attempt.Succeeded ? null : (attempt.Failure!.FieldName ?? ErrorField ?? "Unknown");
                return this;
            }

            public override Alert ParseAt(ReadOnlySpan<char> data, int offset)
            {
                var input = new global::Musoq.Schema.Interpreters.TextParseInput(data);
                return ((global::Musoq.Schema.Interpreters.ITextInterpreterStatus<Alert>)this).ReadAt(ref input, offset).GetValueOrThrow();
            }

            global::Musoq.Schema.Interpreters.ParseAttempt<Alert> global::Musoq.Schema.Interpreters.ITextInterpreterStatus<Alert>.ReadAt(ref global::Musoq.Schema.Interpreters.TextParseInput __musoqTextInput, int offset)
            {
                var data = __musoqTextInput.Text;
                Alert? __parsedValue = null;
                try
                {
                    ParsePosition = offset;
                    SetCurrentField(null);
                    __parsedValue = this;
                    RecordParsedValue(__parsedValue);
                    SetCurrentField("Channel");
                    ErrorField = "Channel";
                    if ((uint)ParsePosition <= (uint)data.Length && (uint)(4) <= (uint)(data.Length - ParsePosition))
                    {
                        ParsePosition += 4;
                    }
                    else
                    {
                        var __musoqReadResult1 = base.ReadCharsStatus(data, 4, fieldName: "Channel");
                        if (!__musoqReadResult1.Succeeded)
                        {
                            return global::Musoq.Schema.Interpreters.ParseAttempt<Alert>.Failed(__parsedValue, __musoqReadResult1.Failure!);
                        }

                        var __musoqDelimitedFallback0 = __musoqReadResult1.Value!;
                    }

                    SetCurrentField("Separator");
                    ErrorField = "Separator";
                    var __musoqReadResult2 = base.ExpectLiteralStatus(ref __musoqTextInput, "::", fieldName: "Separator");
                    if (!__musoqReadResult2.Succeeded)
                    {
                        return global::Musoq.Schema.Interpreters.ParseAttempt<Alert>.Failed(__parsedValue, __musoqReadResult2.Failure!);
                    }

                    var _field9_Separator = __musoqReadResult2.Value!;
                    __parsedValue.Separator = _field9_Separator;
                    base.RecordParsedFieldSlot(1);
                    SetCurrentField("Body");
                    ErrorField = "Body";
                    if ((uint)ParsePosition <= (uint)data.Length)
                    {
                        ParsePosition = data.Length;
                    }
                    else
                    {
                        var __musoqReadResult4 = base.ReadRestStatus(data, fieldName: "Body");
                        if (!__musoqReadResult4.Succeeded)
                        {
                            return global::Musoq.Schema.Interpreters.ParseAttempt<Alert>.Failed(__parsedValue, __musoqReadResult4.Failure!);
                        }

                        var __musoqDelimitedFallback3 = __musoqReadResult4.Value!;
                    }

                    return global::Musoq.Schema.Interpreters.ParseAttempt<Alert>.Success(__parsedValue);
                }
                catch (global::Musoq.Schema.Interpreters.ParseException __parseFailure)
                {
                    return global::Musoq.Schema.Interpreters.ParseAttempt<Alert>.Failed(__parsedValue, global::Musoq.Schema.Interpreters.ParseFailure.FromException(__parseFailure));
                }
            }
        }
    }
}
