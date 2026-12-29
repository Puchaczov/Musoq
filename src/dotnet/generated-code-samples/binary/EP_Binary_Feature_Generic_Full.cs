// === Parsed Query ===
/*
binary Scalar { V: byte }; binary Pair<T> { Items: T[2] }; binary Frame { P: Pair<Scalar> }; select r.Id as Id, f.P.Items[1].V as Observed from perf.rows() r cross apply Interpret<Frame>(r.Payload) f
*/

// === Logical Plan ===
/*
MultiStatement
  Project [r.Id as r.Id, r.Payload as r.Payload, f.P as f.P]
    Apply [Cross]
      SchemaScan [#perf.rows() as r]
      InterpretSource [#Frame(r.Payload) as f]
  Project [r.Id as Id, f.P.Items[1].V as Observed]
    CteRef [rf as rf]
*/

// === Physical Plan ===
/*
PhysicalMultiStatement
  PhysicalProject [r.Id as r.Id, f.P as f.P]
    PhysicalNestedLoopApply [Cross]
      PhysicalSchemaScan [#perf.rows() as r]
      PhysicalInterpretSource [#Frame(r.Payload) as f] [fresh binary result]
  PhysicalProject [r.Id as Id, f.P.Items[1].V as Observed]
    PhysicalCteRef [rf as rf]
*/

// === Execution Plan ===
/*
ExecutionPlan [compiled]
  Shapes
    SourceEntity [r: PerformanceRow]
      Id: int <- property Id
      Payload: byte[] <- property Payload
    SourceEntity [f: object]
      P: object <- property P
      P.Items: object[] <- nested property P.Items
    Generated [ResultRow0]
      Id: int <- field Id
      Observed: byte <- field Observed

  Body
    PhaseBoundary [Begin]
    PhaseBoundary [From]
    PhaseBoundary [Begin:cte0]
    PhaseBoundary [Select]
    SourceScan [r: PerformanceRow] -> rRows
    BeginResult [result: ResultRow0 from ResultRow0]
    ChunkedForEach [r in rRows]
      Let [rId: int = r.Id]
      InterpretSource [Frame.Interpret(r.Payload) -> fRows]
      ScalarForEach [f in fRows]
        EmitRow [result <- ResultRow0(Id: rId, Observed: f.P.Items[1].V)]
    PhaseBoundary [End:cte0]
    CompleteResult [result: ResultRow0 <- ResultRow0]
*/

// === Generated C# ===

// === SyntaxTree:  ===
namespace Sample_EP_Binary_Feature_Generic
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
        private static readonly IReadOnlyCollection<ISchemaColumn> __schemaColumns_compiled_r_0 = Array.AsReadOnly(new ISchemaColumn[] { new Column("Id", typeof(int), 0), new Column("Payload", typeof(byte[]), 1) });
        private static readonly Column[] __columns_compiled_result_1 = new Column[]
        {
            new Column("Id", typeof(int), 0),
            new Column("Observed", typeof(byte), 1)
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
                OnPhaseChanged("compiled:cte0", QueryPhase.Begin);
                try
                {
                    OnPhaseChanged("compiled", QueryPhase.Select);
                    var __rSchema = provider.GetSchema("#perf");
                    var rRowsSource = SourceInvocation<Musoq.Benchmarks.Scenarios.PerformanceRow>.Open(__rSchema, "rows", new SourceExecutionContext("r:1", sourceExecutionPlans["r:1"], token, __schemaColumns_compiled_r_0, sourceRuntimeSettingsBySourceContextId["r:1"], logger, OnDataSourceProgress) { WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["r:1"].Identity) }, global::Musoq.Schema.SourceArguments.Empty);
                    var rRows = __musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Benchmarks.Scenarios.PerformanceRow>(rRowsSource.Chunks, __musoqProgressContext, "r:1") : rRowsSource.Chunks;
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
                                    var _interpreter_Frame = new Musoq.Generated.Interpreters.Frame();
                                    var fRows = _interpreter_Frame.__MusoqReadFresh(r.Payload);
                                    if (fRows != null)
                                    {
                                        token.ThrowIfCancellationRequested();
                                        var f = fRows;
                                        yield return new ResultRow0(rId, (global::Musoq.Runtime.Helpers.SafeArrayAccess.GetArrayElement(((Musoq.Generated.Interpreters.Scalar[])f.P.Items), 1))?.V ?? default(byte));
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
                                    var _interpreter_Frame = new Musoq.Generated.Interpreters.Frame();
                                    var fRows = _interpreter_Frame.__MusoqReadFresh(r.Payload);
                                    if (fRows != null)
                                    {
                                        token.ThrowIfCancellationRequested();
                                        var f = fRows;
                                        yield return new ResultRow0(rId, (global::Musoq.Runtime.Helpers.SafeArrayAccess.GetArrayElement(((Musoq.Generated.Interpreters.Scalar[])f.P.Items), 1))?.V ?? default(byte));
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
                            var _interpreter_Frame = new Musoq.Generated.Interpreters.Frame();
                            var fRows = _interpreter_Frame.__MusoqReadFresh(r.Payload);
                            if (fRows != null)
                            {
                                token.ThrowIfCancellationRequested();
                                var f = fRows;
                                yield return new ResultRow0(rId, (global::Musoq.Runtime.Helpers.SafeArrayAccess.GetArrayElement(((Musoq.Generated.Interpreters.Scalar[])f.P.Items), 1))?.V ?? default(byte));
                            }
                        }
                    }
                }
                finally
                {
                    OnPhaseChanged("compiled:cte0", QueryPhase.End);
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

        private IEnumerable<ResultRow0> ComputeShapeRows_compiled_0_Profiled(QueryRunContext queryContext, QueryProfileRecorder profileRecorder)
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
                var __op13Handle = profileRecorder?.GetOperatorHandle("op13", "PhaseBoundary") ?? OperatorProfileHandle.None;
                var __op14Handle = profileRecorder?.GetOperatorHandle("op14", "PhaseBoundary") ?? OperatorProfileHandle.None;
                var __op15Handle = profileRecorder?.GetOperatorHandle("op15", "PhaseBoundary") ?? OperatorProfileHandle.None;
                var __op16Handle = profileRecorder?.GetOperatorHandle("op16", "PhaseBoundary") ?? OperatorProfileHandle.None;
                var __op17Handle = profileRecorder?.GetOperatorHandle("op17", "SourceScan") ?? OperatorProfileHandle.None;
                var __op19Handle = profileRecorder?.GetOperatorHandle("op19", "ChunkedForEach") ?? OperatorProfileHandle.None;
                var __op21Handle = profileRecorder?.GetOperatorHandle("op21", "InterpretSource") ?? OperatorProfileHandle.None;
                var __op22Handle = profileRecorder?.GetOperatorHandle("op22", "ScalarForEach") ?? OperatorProfileHandle.None;
                var __op23Handle = profileRecorder?.GetOperatorHandle("op23", "EmitRow") ?? OperatorProfileHandle.None;
                var __op24Handle = profileRecorder?.GetOperatorHandle("op24", "PhaseBoundary") ?? OperatorProfileHandle.None;
                long __op23OutputRows = 0L;
                try
                {
                    var __op13Scope = profileRecorder?.BeginOperatorValue(__op13Handle) ?? OperatorProfileValueScope.None;
                    OnPhaseChanged("compiled", QueryPhase.Begin);
                    __op13Scope.Dispose();
                    var __op14Scope = profileRecorder?.BeginOperatorValue(__op14Handle) ?? OperatorProfileValueScope.None;
                    OnPhaseChanged("compiled", QueryPhase.From);
                    __op14Scope.Dispose();
                    var __op15Scope = profileRecorder?.BeginOperatorValue(__op15Handle) ?? OperatorProfileValueScope.None;
                    OnPhaseChanged("compiled:cte0", QueryPhase.Begin);
                    __op15Scope.Dispose();
                    try
                    {
                        var __op16Scope = profileRecorder?.BeginOperatorValue(__op16Handle) ?? OperatorProfileValueScope.None;
                        OnPhaseChanged("compiled", QueryPhase.Select);
                        __op16Scope.Dispose();
                        var __op17Scope = profileRecorder?.BeginOperatorValue(__op17Handle) ?? OperatorProfileValueScope.None;
                        var __rSchema = provider.GetSchema("#perf");
                        var rRowsProfile = profileRecorder?.CreateSourceRecorder("r");
                        var rRowsSource = SourceInvocation<Musoq.Benchmarks.Scenarios.PerformanceRow>.Open(__rSchema, "rows", new SourceExecutionContext("r:1", sourceExecutionPlans["r:1"], token, __schemaColumns_compiled_r_0, sourceRuntimeSettingsBySourceContextId["r:1"], logger, OnDataSourceProgress, rRowsProfile == null ? SourceDiagnostics.None : rRowsProfile.CreateDiagnostics()) { WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["r:1"].Identity) }, global::Musoq.Schema.SourceArguments.Empty);
                        var rRows = rRowsProfile == null ? __musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Benchmarks.Scenarios.PerformanceRow>(rRowsSource.Chunks, __musoqProgressContext, "r:1") : rRowsSource.Chunks : ProfiledChunkedEnumerable<Musoq.Benchmarks.Scenarios.PerformanceRow>.Create(__musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Benchmarks.Scenarios.PerformanceRow>(rRowsSource.Chunks, __musoqProgressContext, "r:1") : rRowsSource.Chunks, rRowsProfile);
                        __op17Scope.Dispose();
                        long __op19InputRows = 0L;
                        long __op19OutputRows = 0L;
                        var __op19Scope = profileRecorder?.BeginOperatorValue(__op19Handle) ?? OperatorProfileValueScope.None;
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
                                            __op19InputRows++;
                                            __op19OutputRows++;
                                            int rId = r.Id;
                                            var __op21Scope = profileRecorder?.BeginOperatorValue(__op21Handle) ?? OperatorProfileValueScope.None;
                                            var _interpreter_Frame = new Musoq.Generated.Interpreters.Frame();
                                            var fRows = _interpreter_Frame.__MusoqReadFresh(r.Payload);
                                            __op21Scope.Dispose();
                                            long __op22InputRows = 0L;
                                            long __op22OutputRows = 0L;
                                            var __op22Scope = profileRecorder?.BeginOperatorValue(__op22Handle) ?? OperatorProfileValueScope.None;
                                            try
                                            {
                                                if (fRows != null)
                                                {
                                                    token.ThrowIfCancellationRequested();
                                                    var f = fRows;
                                                    __op22InputRows++;
                                                    __op22OutputRows++;
                                                    __op23OutputRows += 1;
                                                    yield return new ResultRow0(rId, (global::Musoq.Runtime.Helpers.SafeArrayAccess.GetArrayElement(((Musoq.Generated.Interpreters.Scalar[])f.P.Items), 1))?.V ?? default(byte));
                                                }
                                            }
                                            finally
                                            {
                                                __op22Scope.AddInputRows(__op22InputRows);
                                                __op22Scope.AddOutputRows(__op22OutputRows);
                                                __op22Scope.Dispose();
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
                                            __op19InputRows++;
                                            __op19OutputRows++;
                                            int rId = r.Id;
                                            var __op21Scope = profileRecorder?.BeginOperatorValue(__op21Handle) ?? OperatorProfileValueScope.None;
                                            var _interpreter_Frame = new Musoq.Generated.Interpreters.Frame();
                                            var fRows = _interpreter_Frame.__MusoqReadFresh(r.Payload);
                                            __op21Scope.Dispose();
                                            long __op22InputRows = 0L;
                                            long __op22OutputRows = 0L;
                                            var __op22Scope = profileRecorder?.BeginOperatorValue(__op22Handle) ?? OperatorProfileValueScope.None;
                                            try
                                            {
                                                if (fRows != null)
                                                {
                                                    token.ThrowIfCancellationRequested();
                                                    var f = fRows;
                                                    __op22InputRows++;
                                                    __op22OutputRows++;
                                                    __op23OutputRows += 1;
                                                    yield return new ResultRow0(rId, (global::Musoq.Runtime.Helpers.SafeArrayAccess.GetArrayElement(((Musoq.Generated.Interpreters.Scalar[])f.P.Items), 1))?.V ?? default(byte));
                                                }
                                            }
                                            finally
                                            {
                                                __op22Scope.AddInputRows(__op22InputRows);
                                                __op22Scope.AddOutputRows(__op22OutputRows);
                                                __op22Scope.Dispose();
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
                                    __op19InputRows++;
                                    __op19OutputRows++;
                                    int rId = r.Id;
                                    var __op21Scope = profileRecorder?.BeginOperatorValue(__op21Handle) ?? OperatorProfileValueScope.None;
                                    var _interpreter_Frame = new Musoq.Generated.Interpreters.Frame();
                                    var fRows = _interpreter_Frame.__MusoqReadFresh(r.Payload);
                                    __op21Scope.Dispose();
                                    long __op22InputRows = 0L;
                                    long __op22OutputRows = 0L;
                                    var __op22Scope = profileRecorder?.BeginOperatorValue(__op22Handle) ?? OperatorProfileValueScope.None;
                                    try
                                    {
                                        if (fRows != null)
                                        {
                                            token.ThrowIfCancellationRequested();
                                            var f = fRows;
                                            __op22InputRows++;
                                            __op22OutputRows++;
                                            __op23OutputRows += 1;
                                            yield return new ResultRow0(rId, (global::Musoq.Runtime.Helpers.SafeArrayAccess.GetArrayElement(((Musoq.Generated.Interpreters.Scalar[])f.P.Items), 1))?.V ?? default(byte));
                                        }
                                    }
                                    finally
                                    {
                                        __op22Scope.AddInputRows(__op22InputRows);
                                        __op22Scope.AddOutputRows(__op22OutputRows);
                                        __op22Scope.Dispose();
                                    }
                                }
                            }
                        }
                        finally
                        {
                            __op19Scope.AddInputRows(__op19InputRows);
                            __op19Scope.AddOutputRows(__op19OutputRows);
                            __op19Scope.Dispose();
                        }
                    }
                    finally
                    {
                        var __op24Scope = profileRecorder?.BeginOperatorValue(__op24Handle) ?? OperatorProfileValueScope.None;
                        OnPhaseChanged("compiled:cte0", QueryPhase.End);
                        __op24Scope.Dispose();
                    }
                }
                finally
                {
                    if (__op23OutputRows > 0L)
                        profileRecorder?.AddOperatorOutputRows(__op23Handle, __op23OutputRows);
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

        private IEnumerable<ResultRow0> ComputeRows_compiled_0_Profiled(QueryRunContext queryContext, QueryProfileRecorder profileRecorder)
        {
            return ProfiledOperatorEnumerable<ResultRow0>.Create(ComputeShapeRows_compiled_0_Profiled(queryContext, profileRecorder), profileRecorder, profileRecorder?.GetCurrentOperatorScopeDepth() ?? 0);
        }

        private IEnumerable<ResultRow0> ComputeRows_compiled_0(QueryRunContext queryContext)
        {
            return ComputeShapeRows_compiled_0(queryContext);
        }

        private sealed class ResultRow0 : Row
        {
            public int Id { get; }
            public byte Observed { get; }

            public ResultRow0(int __value0, byte __value1)
            {
                Id = __value0;
                Observed = __value1;
            }

            public override int Count => 2;

            public override void VisitColumns<TVisitor>(ref TVisitor visitor)
            {
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(0, this.Id, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(1, this.Observed, ref visitor);
            }

            public override T GetValue<T>(int columnIndex) => columnIndex switch
            {
                0 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.Id),
                1 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, byte>(this.Observed),
                _ => throw new ArgumentOutOfRangeException(nameof(columnIndex))};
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
    /// Generated interpreter for binary schema 'Scalar'.
    /// </summary>
    [global::System.Text.Json.Serialization.JsonConverter(typeof(global::Musoq.Plugins.JsonPayloadConverterFactory))]
    public sealed class Scalar : BytesInterpreterBase<Scalar>, IBytesInterpreterStatus<Scalar>, IParserCompletionLayoutSource, global::Musoq.Plugins.IJsonPayload
    {
        public byte V { get; set; }

        private static readonly global::Musoq.Schema.Interpreters.ParserCompletionLayout __musoqCompletionLayout = new(new string[] { "V" });
        global::Musoq.Schema.Interpreters.ParserCompletionLayout global::Musoq.Schema.Interpreters.IParserCompletionLayoutSource.CompletionLayout => __musoqCompletionLayout;

        private System.Collections.Generic.IReadOnlySet<string>? __completedFieldNames;
        public bool IsFieldComplete(string name) => __completedFieldNames?.Contains(name) ?? true;
        protected override void AttachPartialFieldNames(Scalar value, System.Collections.Generic.IReadOnlySet<string> completedFields)
        {
            value.__completedFieldNames = completedFields;
        }

        public void WriteJson(global::System.Text.Json.Utf8JsonWriter writer, global::System.Text.Json.JsonSerializerOptions? options = null)
        {
            writer.WriteStartObject();
            if (IsFieldComplete("V"))
            {
                writer.WritePropertyName("V");
                var fieldValue = this.V;
                global::Musoq.Plugins.JsonPayloadWriter.Write(writer, in fieldValue, options);
            }

            writer.WriteEndObject();
        }

        public override string SchemaName => "Scalar";

        public override Scalar InterpretAt(ReadOnlySpan<byte> data, int offset) => ((global::Musoq.Schema.Interpreters.IBytesInterpreterStatus<Scalar>)this).ReadAt(data, offset).GetValueOrThrow();
        global::Musoq.Schema.Interpreters.ParseAttempt<Scalar> global::Musoq.Schema.Interpreters.IBytesInterpreterStatus<Scalar>.ReadAt(ReadOnlySpan<byte> data, int offset)
        {
            Scalar? __parsedValue = null;
            try
            {
                if (base.InitializeParsePositionStatus(data, offset)is { } __musoqReadFailure0)
                {
                    return global::Musoq.Schema.Interpreters.ParseAttempt<Scalar>.Failed(__parsedValue, __musoqReadFailure0);
                }

                SetCurrentField(null);
                __parsedValue = new Scalar();
                RecordParsedValue(__parsedValue);
                SetCurrentField("V");
                if (base.PrepareByteInputStatus(data, 1)is { } __musoqReadFailure1)
                {
                    return global::Musoq.Schema.Interpreters.ParseAttempt<Scalar>.Failed(__parsedValue, __musoqReadFailure1);
                }

                var _field1_V = base.TakePreparedBytes(data, 1)[0];
                __parsedValue.V = _field1_V;
                base.RecordParsedFieldSlot(0);
                return global::Musoq.Schema.Interpreters.ParseAttempt<Scalar>.Success(__parsedValue);
            }
            catch (global::Musoq.Schema.Interpreters.ParseException __parseFailure)
            {
                return global::Musoq.Schema.Interpreters.ParseAttempt<Scalar>.Failed(__parsedValue, global::Musoq.Schema.Interpreters.ParseFailure.FromException(__parseFailure));
            }
        }
    }

    /// <summary>
    /// Generated interpreter for binary schema 'Pair'.
    /// This is a generic schema with type parameters: T.
    /// </summary>
    [global::System.Text.Json.Serialization.JsonConverter(typeof(global::Musoq.Plugins.JsonPayloadConverterFactory))]
    public sealed class Pair<T> : BytesInterpreterBase<Pair<T>>, IBytesInterpreterStatus<Pair<T>>, IParserCompletionLayoutSource, global::Musoq.Plugins.IJsonPayload where T : IBytesInterpreter<T>, new()
    {
        public T[] Items { get; set; }

        private static readonly global::Musoq.Schema.Interpreters.ParserCompletionLayout __musoqCompletionLayout = new(new string[] { "Items" });
        global::Musoq.Schema.Interpreters.ParserCompletionLayout global::Musoq.Schema.Interpreters.IParserCompletionLayoutSource.CompletionLayout => __musoqCompletionLayout;

        private System.Collections.Generic.IReadOnlySet<string>? __completedFieldNames;
        public bool IsFieldComplete(string name) => __completedFieldNames?.Contains(name) ?? true;
        protected override void AttachPartialFieldNames(Pair<T> value, System.Collections.Generic.IReadOnlySet<string> completedFields)
        {
            value.__completedFieldNames = completedFields;
        }

        public void WriteJson(global::System.Text.Json.Utf8JsonWriter writer, global::System.Text.Json.JsonSerializerOptions? options = null)
        {
            writer.WriteStartObject();
            if (IsFieldComplete("Items"))
            {
                writer.WritePropertyName("Items");
                var fieldValue = this.Items;
                global::Musoq.Plugins.JsonPayloadWriter.Write(writer, in fieldValue, options);
            }

            writer.WriteEndObject();
        }

        public override string SchemaName => "Pair";

        internal readonly record struct ParentContext();
        private readonly ParentContext __parentContext;
        private readonly System.Func<Pair<T>, Pair<T>.ParentContext, T>? __factory0;
        public Pair()
        {
        }

        internal Pair(ParentContext parentContext, System.Func<Pair<T>, Pair<T>.ParentContext, T>? __factory0 = null)
        {
            __parentContext = parentContext;
            this.__factory0 = __factory0;
        }

        public override Pair<T> InterpretAt(ReadOnlySpan<byte> data, int offset) => ((global::Musoq.Schema.Interpreters.IBytesInterpreterStatus<Pair<T>>)this).ReadAt(data, offset).GetValueOrThrow();
        global::Musoq.Schema.Interpreters.ParseAttempt<Pair<T>> global::Musoq.Schema.Interpreters.IBytesInterpreterStatus<Pair<T>>.ReadAt(ReadOnlySpan<byte> data, int offset)
        {
            Pair<T>? __parsedValue = null;
            try
            {
                if (base.InitializeParsePositionStatus(data, offset)is { } __musoqReadFailure0)
                {
                    return global::Musoq.Schema.Interpreters.ParseAttempt<Pair<T>>.Failed(__parsedValue, __musoqReadFailure0);
                }

                SetCurrentField(null);
                __parsedValue = new Pair<T>();
                RecordParsedValue(__parsedValue);
                SetCurrentField("Items");
                var __field5_Items_count = 2;
                var _field5_Items = __field5_Items_count == 0 ? System.Array.Empty<T>() : global::System.GC.AllocateArray<T>(__field5_Items_count);
                for (int __field5_Items_i = 0; __field5_Items_i < __field5_Items_count; __field5_Items_i++)
                {
                    var ___field5_Items_elem_interpreter = (__factory0 is null ? new T() : __factory0.Invoke(__parsedValue, __parentContext));
                    var __musoqReadResult1 = base.InterpretNestedStatus(___field5_Items_elem_interpreter, data, "Items");
                    if (!__musoqReadResult1.Succeeded)
                    {
                        return global::Musoq.Schema.Interpreters.ParseAttempt<Pair<T>>.Failed(__parsedValue, __musoqReadResult1.Failure!);
                    }

                    var __field5_Items_elem = __musoqReadResult1.Value!;
                    _field5_Items[__field5_Items_i] = __field5_Items_elem;
                }

                __parsedValue.Items = _field5_Items;
                base.RecordParsedFieldSlot(0);
                return global::Musoq.Schema.Interpreters.ParseAttempt<Pair<T>>.Success(__parsedValue);
            }
            catch (global::Musoq.Schema.Interpreters.ParseException __parseFailure)
            {
                return global::Musoq.Schema.Interpreters.ParseAttempt<Pair<T>>.Failed(__parsedValue, global::Musoq.Schema.Interpreters.ParseFailure.FromException(__parseFailure));
            }
        }
    }

    /// <summary>
    /// Generated interpreter for binary schema 'Frame'.
    /// </summary>
    [global::System.Text.Json.Serialization.JsonConverter(typeof(global::Musoq.Plugins.JsonPayloadConverterFactory))]
    public sealed class Frame : BytesInterpreterBase<Frame>, IBytesInterpreterStatus<Frame>, IParserCompletionLayoutSource, global::Musoq.Plugins.IJsonPayload
    {
        public Pair<Scalar> P { get; set; }

        private static readonly global::Musoq.Schema.Interpreters.ParserCompletionLayout __musoqCompletionLayout = new(new string[] { "P" });
        global::Musoq.Schema.Interpreters.ParserCompletionLayout global::Musoq.Schema.Interpreters.IParserCompletionLayoutSource.CompletionLayout => __musoqCompletionLayout;

        private System.Collections.Generic.IReadOnlySet<string>? __completedFieldNames;
        public bool IsFieldComplete(string name) => __completedFieldNames?.Contains(name) ?? true;
        protected override void AttachPartialFieldNames(Frame value, System.Collections.Generic.IReadOnlySet<string> completedFields)
        {
            value.__completedFieldNames = completedFields;
        }

        public void WriteJson(global::System.Text.Json.Utf8JsonWriter writer, global::System.Text.Json.JsonSerializerOptions? options = null)
        {
            writer.WriteStartObject();
            if (IsFieldComplete("P"))
            {
                writer.WritePropertyName("P");
                var fieldValue = this.P;
                global::Musoq.Plugins.JsonPayloadWriter.Write(writer, in fieldValue, options);
            }

            writer.WriteEndObject();
        }

        public override string SchemaName => "Frame";

        public override Frame InterpretAt(ReadOnlySpan<byte> data, int offset) => ((global::Musoq.Schema.Interpreters.IBytesInterpreterStatus<Frame>)this).ReadAt(data, offset).GetValueOrThrow();
        global::Musoq.Schema.Interpreters.ParseAttempt<Frame> global::Musoq.Schema.Interpreters.IBytesInterpreterStatus<Frame>.ReadAt(ReadOnlySpan<byte> data, int offset) => __MusoqReadCore(data, offset, null);
        internal Frame __MusoqReadFresh(ReadOnlySpan<byte> data, int offset = 0)
        {
            var value = __MusoqReadCore(data, offset, (Frame)this).GetValueOrThrow();
            ParsePosition = 0;
            BitOffset = 0;
            SetCurrentField(null);
            return value;
        }

        private global::Musoq.Schema.Interpreters.ParseAttempt<Frame> __MusoqReadCore(ReadOnlySpan<byte> data, int offset, Frame? __destination)
        {
            Frame? __parsedValue = null;
            try
            {
                if (base.InitializeParsePositionStatus(data, offset)is { } __musoqReadFailure0)
                {
                    return global::Musoq.Schema.Interpreters.ParseAttempt<Frame>.Failed(__parsedValue, __musoqReadFailure0);
                }

                SetCurrentField(null);
                __parsedValue = __destination ?? new Frame();
                RecordParsedValue(__parsedValue);
                SetCurrentField("P");
                var __field1_P_interpreter = new Pair<Scalar>(new Pair<Scalar>.ParentContext(), static (_, _) => new Scalar());
                var __musoqReadResult1 = base.InterpretNestedStatus(__field1_P_interpreter, data, "P");
                if (!__musoqReadResult1.Succeeded)
                {
                    return global::Musoq.Schema.Interpreters.ParseAttempt<Frame>.Failed(__parsedValue, __musoqReadResult1.Failure!);
                }

                var _field1_P = __musoqReadResult1.Value!;
                __parsedValue.P = _field1_P;
                base.RecordParsedFieldSlot(0);
                return global::Musoq.Schema.Interpreters.ParseAttempt<Frame>.Success(__parsedValue);
            }
            catch (global::Musoq.Schema.Interpreters.ParseException __parseFailure)
            {
                return global::Musoq.Schema.Interpreters.ParseAttempt<Frame>.Failed(__parsedValue, global::Musoq.Schema.Interpreters.ParseFailure.FromException(__parseFailure));
            }
        }
    }
}
