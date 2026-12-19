// === Parsed Query ===
/*
binary TlvRecord {
                Type: byte,
                Length: byte,
                Value: byte[Length]
            };
            select
                t.Type,
                t.Length
            from #test.files() f
            cross apply Interpret<TlvRecord>(f.Content) t
*/

// === Logical Plan ===
/*
MultiStatement
  Project [f.Content as f.Content, t.Type as t.Type, t.Length as t.Length]
    Apply [Cross]
      SchemaScan [#test.files() as f]
      InterpretSource [#TlvRecord(f.Content) as t]
  Project [t.Type as Type, t.Length as Length]
    CteRef [ft as ft]
*/

// === Physical Plan ===
/*
PhysicalMultiStatement
  PhysicalProject [t.Type as t.Type, t.Length as t.Length]
    PhysicalNestedLoopApply [Cross]
      PhysicalSchemaScan [#test.files() as f]
      PhysicalInterpretSource [#TlvRecord(f.Content) as t] [fresh binary result] [byte fields: Value=Discard]
  PhysicalProject [t.Type as Type, t.Length as Length]
    PhysicalCteRef [ft as ft]
*/

// === Execution Plan ===
/*
ExecutionPlan [compiled]
  Shapes
    SourceEntity [f: BinaryEntity]
      Content: byte[] <- property Content
    SourceEntity [t: object]
      Type: byte <- property Type
      Length: byte <- property Length
      Value: byte[] <- property Value
    Generated [ResultRow0]
      Type: byte <- field Type
      Length: byte <- field Length

  Body
    PhaseBoundary [Begin]
    PhaseBoundary [From]
    PhaseBoundary [Begin:cte0]
    PhaseBoundary [Select]
    SourceScan [f: BinaryEntity] -> fRows
    CreateShapeRows [result: ResultRow0 from ResultRow0]
    ChunkedForEach [f in fRows]
      InterpretSource [TlvRecord.Interpret(f.Content) -> tRows]
      ScalarForEach [t in tRows]
        AppendShape [result <- ResultRow0(Type: t.Type, Length: t.Length)]
    PhaseBoundary [End:cte0]
    ReturnRows [result: ResultRow0 <- ResultRow0]
*/

// === Generated C# ===

// === SyntaxTree:  ===
namespace GeneratedSample_Q16_BinaryInterpret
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
            new Column("Type", typeof(byte), 0),
            new Column("Length", typeof(byte), 1)
        };
        private static readonly IReadOnlyCollection<ISchemaColumn> __schemaColumns_compiled_f_0 = Array.AsReadOnly(new ISchemaColumn[] { new Column("Content", typeof(byte[]), 0) });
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
                OnPhaseChanged("compiled:cte0", QueryPhase.Begin);
                try
                {
                    OnPhaseChanged("compiled", QueryPhase.Select);
                    var __fSchema = provider.GetSchema("#test");
                    var fRowsSource = SourceInvocation<Musoq.Evaluator.Tests.BinaryOrTextualEvaluatorTestBase.BinaryEntity>.Open(__fSchema, "files", new SourceExecutionContext("f:1", sourceExecutionPlans["f:1"], token, __schemaColumns_compiled_f_0, sourceRuntimeSettingsBySourceContextId["f:1"], logger, OnDataSourceProgress) { WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["f:1"].Identity) }, global::Musoq.Schema.SourceArguments.Empty);
                    var fRows = __musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Evaluator.Tests.BinaryOrTextualEvaluatorTestBase.BinaryEntity>(fRowsSource.Chunks, __musoqProgressContext, "f:1") : fRowsSource.Chunks;
                    foreach (var fChunk in fRows)
                    {
                        if (fChunk is global::Musoq.Schema.DataSources.RowChunk<Musoq.Evaluator.Tests.BinaryOrTextualEvaluatorTestBase.BinaryEntity> fChunkView)
                        {
                            if (fChunkView.Source is Musoq.Evaluator.Tests.BinaryOrTextualEvaluatorTestBase.BinaryEntity[] fChunkViewArray)
                            {
                                int fChunkViewOffset = fChunkView.Offset;
                                for (int fIndex = 0, fIndexCount = fChunkView.Count; fIndex < fIndexCount; ++fIndex)
                                {
                                    if ((fIndex & 1023) == 0)
                                    {
                                        token.ThrowIfCancellationRequested();
                                    }

                                    var f = fChunkViewArray[fChunkViewOffset + fIndex];
                                    var _interpreter_TlvRecord = new Musoq.Generated.Interpreters.__MusoqFieldReader0.TlvRecord();
                                    var tRows = _interpreter_TlvRecord.__MusoqReadFresh(f.Content);
                                    if (tRows != null)
                                    {
                                        token.ThrowIfCancellationRequested();
                                        var t = tRows;
                                        yield return new ResultRow0(t.Type, t.Length);
                                    }
                                }

                                continue;
                            }

                            if (fChunkView.Source is List<Musoq.Evaluator.Tests.BinaryOrTextualEvaluatorTestBase.BinaryEntity> fChunkViewList)
                            {
                                int fChunkViewOffset = fChunkView.Offset;
                                for (int fIndex = 0, fIndexCount = fChunkView.Count; fIndex < fIndexCount; ++fIndex)
                                {
                                    if ((fIndex & 1023) == 0)
                                    {
                                        token.ThrowIfCancellationRequested();
                                    }

                                    var f = fChunkViewList[fChunkViewOffset + fIndex];
                                    var _interpreter_TlvRecord = new Musoq.Generated.Interpreters.__MusoqFieldReader0.TlvRecord();
                                    var tRows = _interpreter_TlvRecord.__MusoqReadFresh(f.Content);
                                    if (tRows != null)
                                    {
                                        token.ThrowIfCancellationRequested();
                                        var t = tRows;
                                        yield return new ResultRow0(t.Type, t.Length);
                                    }
                                }

                                continue;
                            }
                        }

                        for (int fIndex = 0, fIndexCount = fChunk.Count; fIndex < fIndexCount; ++fIndex)
                        {
                            if ((fIndex & 1023) == 0)
                            {
                                token.ThrowIfCancellationRequested();
                            }

                            var f = fChunk[fIndex];
                            var _interpreter_TlvRecord = new Musoq.Generated.Interpreters.__MusoqFieldReader0.TlvRecord();
                            var tRows = _interpreter_TlvRecord.__MusoqReadFresh(f.Content);
                            if (tRows != null)
                            {
                                token.ThrowIfCancellationRequested();
                                var t = tRows;
                                yield return new ResultRow0(t.Type, t.Length);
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
            public ResultRow0(byte __value0, byte __value1)
            {
                Type = __value0;
                Length = __value1;
            }

            public override int Count => 2;
            public byte Length { get; private set; }
            public byte Type { get; private set; }

            public override void AssignValue<T>(int columnNumber, T value)
            {
                global::Musoq.Runtime.Tables.TypedColumnRead.Discard<T>(columnNumber switch
                {
                    0 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, byte>(this.Type = global::Musoq.Runtime.Tables.TypedColumnRead.Read<byte, T>(value)),
                    1 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, byte>(this.Length = global::Musoq.Runtime.Tables.TypedColumnRead.Read<byte, T>(value)),
                    _ => throw new ArgumentOutOfRangeException(nameof(columnNumber))});
            }

            public override T GetValue<T>(int columnIndex) => columnIndex switch
            {
                0 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, byte>(this.Type),
                1 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, byte>(this.Length),
                _ => throw new ArgumentOutOfRangeException(nameof(columnIndex))};
            public override bool HasColumn(string name) => name switch
            {
                "Type" => true,
                "Length" => true,
                _ => false
            };
            public override void VisitColumns<TVisitor>(ref TVisitor visitor)
            {
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(0, this.Type, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(1, this.Length, ref visitor);
            }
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
    /// Generated interpreter for binary schema 'TlvRecord'.
    /// </summary>
    [global::System.Text.Json.Serialization.JsonConverter(typeof(global::Musoq.Plugins.JsonPayloadConverterFactory))]
    public sealed class TlvRecord : BytesInterpreterBase<TlvRecord>, IBytesInterpreterStatus<TlvRecord>, IParserCompletionLayoutSource, global::Musoq.Plugins.IJsonPayload
    {
        public byte Type { get; set; }
        public byte Length { get; set; }
        public byte[] Value { get; set; }

        private static readonly global::Musoq.Schema.Interpreters.ParserCompletionLayout __musoqCompletionLayout = new(new string[] { "Type", "Length", "Value" });
        global::Musoq.Schema.Interpreters.ParserCompletionLayout global::Musoq.Schema.Interpreters.IParserCompletionLayoutSource.CompletionLayout => __musoqCompletionLayout;

        private System.Collections.Generic.IReadOnlySet<string>? __completedFieldNames;
        public bool IsFieldComplete(string name) => __completedFieldNames?.Contains(name) ?? true;
        protected override void AttachPartialFieldNames(TlvRecord value, System.Collections.Generic.IReadOnlySet<string> completedFields)
        {
            value.__completedFieldNames = completedFields;
        }

        public void WriteJson(global::System.Text.Json.Utf8JsonWriter writer, global::System.Text.Json.JsonSerializerOptions? options = null)
        {
            writer.WriteStartObject();
            if (IsFieldComplete("Type"))
            {
                writer.WritePropertyName("Type");
                var fieldValue = this.Type;
                global::Musoq.Plugins.JsonPayloadWriter.Write(writer, in fieldValue, options);
            }

            if (IsFieldComplete("Length"))
            {
                writer.WritePropertyName("Length");
                var fieldValue = this.Length;
                global::Musoq.Plugins.JsonPayloadWriter.Write(writer, in fieldValue, options);
            }

            if (IsFieldComplete("Value"))
            {
                writer.WritePropertyName("Value");
                var fieldValue = this.Value;
                global::Musoq.Plugins.JsonPayloadWriter.Write(writer, in fieldValue, options);
            }

            writer.WriteEndObject();
        }

        public override string SchemaName => "TlvRecord";

        public override TlvRecord InterpretAt(ReadOnlySpan<byte> data, int offset) => ((global::Musoq.Schema.Interpreters.IBytesInterpreterStatus<TlvRecord>)this).ReadAt(data, offset).GetValueOrThrow();
        global::Musoq.Schema.Interpreters.ParseAttempt<TlvRecord> global::Musoq.Schema.Interpreters.IBytesInterpreterStatus<TlvRecord>.ReadAt(ReadOnlySpan<byte> data, int offset)
        {
            TlvRecord? __parsedValue = null;
            try
            {
                if (base.InitializeParsePositionStatus(data, offset)is { } __musoqReadFailure0)
                {
                    return global::Musoq.Schema.Interpreters.ParseAttempt<TlvRecord>.Failed(__parsedValue, __musoqReadFailure0);
                }

                SetCurrentField(null);
                __parsedValue = new TlvRecord();
                RecordParsedValue(__parsedValue);
                SetCurrentField("Type");
                if (base.PrepareByteInputStatus(data, 1)is { } __musoqReadFailure1)
                {
                    return global::Musoq.Schema.Interpreters.ParseAttempt<TlvRecord>.Failed(__parsedValue, __musoqReadFailure1);
                }

                var _field4_Type = base.TakePreparedBytes(data, 1)[0];
                __parsedValue.Type = _field4_Type;
                base.RecordParsedFieldSlot(0);
                SetCurrentField("Length");
                if (base.PrepareByteInputStatus(data, 1)is { } __musoqReadFailure2)
                {
                    return global::Musoq.Schema.Interpreters.ParseAttempt<TlvRecord>.Failed(__parsedValue, __musoqReadFailure2);
                }

                var _field6_Length = base.TakePreparedBytes(data, 1)[0];
                __parsedValue.Length = _field6_Length;
                base.RecordParsedFieldSlot(1);
                SetCurrentField("Value");
                var __musoqReadResult4 = base.ResolveSizeValueStatus<byte>((byte?)(_field6_Length), ParseErrorCode.InvalidSize);
                if (!__musoqReadResult4.Succeeded)
                {
                    return global::Musoq.Schema.Interpreters.ParseAttempt<TlvRecord>.Failed(__parsedValue, __musoqReadResult4.Failure!);
                }

                var __musoqReadSize3 = __musoqReadResult4.Value!;
                if (base.PrepareByteArrayStatus(data, __musoqReadSize3)is { } __musoqReadFailure5)
                {
                    return global::Musoq.Schema.Interpreters.ParseAttempt<TlvRecord>.Failed(__parsedValue, __musoqReadFailure5);
                }

                var _field5_Value = base.ReadPreparedByteArray(data, __musoqReadSize3);
                __parsedValue.Value = _field5_Value;
                base.RecordParsedFieldSlot(2);
                return global::Musoq.Schema.Interpreters.ParseAttempt<TlvRecord>.Success(__parsedValue);
            }
            catch (global::Musoq.Schema.Interpreters.ParseException __parseFailure)
            {
                return global::Musoq.Schema.Interpreters.ParseAttempt<TlvRecord>.Failed(__parsedValue, global::Musoq.Schema.Interpreters.ParseFailure.FromException(__parseFailure));
            }
        }
    }

    internal static class __MusoqFieldReader0
    {
        /// <summary>
        /// Generated interpreter for binary schema 'TlvRecord'.
        /// </summary>
        [global::System.Text.Json.Serialization.JsonConverter(typeof(global::Musoq.Plugins.JsonPayloadConverterFactory))]
        public sealed class TlvRecord : BytesInterpreterBase<TlvRecord>, IBytesInterpreterStatus<TlvRecord>, IParserCompletionLayoutSource, global::Musoq.Plugins.IJsonPayload
        {
            public byte Type { get; set; }
            public byte Length { get; set; }
            public byte[] Value { get; set; }

            private static readonly global::Musoq.Schema.Interpreters.ParserCompletionLayout __musoqCompletionLayout = new(new string[] { "Type", "Length", "Value" });
            global::Musoq.Schema.Interpreters.ParserCompletionLayout global::Musoq.Schema.Interpreters.IParserCompletionLayoutSource.CompletionLayout => __musoqCompletionLayout;

            private System.Collections.Generic.IReadOnlySet<string>? __completedFieldNames;
            public bool IsFieldComplete(string name) => __completedFieldNames?.Contains(name) ?? true;
            protected override void AttachPartialFieldNames(TlvRecord value, System.Collections.Generic.IReadOnlySet<string> completedFields)
            {
                value.__completedFieldNames = completedFields;
            }

            public void WriteJson(global::System.Text.Json.Utf8JsonWriter writer, global::System.Text.Json.JsonSerializerOptions? options = null)
            {
                writer.WriteStartObject();
                if (IsFieldComplete("Type"))
                {
                    writer.WritePropertyName("Type");
                    var fieldValue = this.Type;
                    global::Musoq.Plugins.JsonPayloadWriter.Write(writer, in fieldValue, options);
                }

                if (IsFieldComplete("Length"))
                {
                    writer.WritePropertyName("Length");
                    var fieldValue = this.Length;
                    global::Musoq.Plugins.JsonPayloadWriter.Write(writer, in fieldValue, options);
                }

                if (IsFieldComplete("Value"))
                {
                    writer.WritePropertyName("Value");
                    var fieldValue = this.Value;
                    global::Musoq.Plugins.JsonPayloadWriter.Write(writer, in fieldValue, options);
                }

                writer.WriteEndObject();
            }

            public override string SchemaName => "TlvRecord";

            public override TlvRecord InterpretAt(ReadOnlySpan<byte> data, int offset) => ((global::Musoq.Schema.Interpreters.IBytesInterpreterStatus<TlvRecord>)this).ReadAt(data, offset).GetValueOrThrow();
            global::Musoq.Schema.Interpreters.ParseAttempt<TlvRecord> global::Musoq.Schema.Interpreters.IBytesInterpreterStatus<TlvRecord>.ReadAt(ReadOnlySpan<byte> data, int offset) => __MusoqReadCore(data, offset, null);
            internal TlvRecord __MusoqReadFresh(ReadOnlySpan<byte> data, int offset = 0)
            {
                var value = __MusoqReadCore(data, offset, (TlvRecord)this).GetValueOrThrow();
                ParsePosition = 0;
                BitOffset = 0;
                SetCurrentField(null);
                return value;
            }

            private global::Musoq.Schema.Interpreters.ParseAttempt<TlvRecord> __MusoqReadCore(ReadOnlySpan<byte> data, int offset, TlvRecord? __destination)
            {
                TlvRecord? __parsedValue = null;
                try
                {
                    if (base.InitializeParsePositionStatus(data, offset)is { } __musoqReadFailure0)
                    {
                        return global::Musoq.Schema.Interpreters.ParseAttempt<TlvRecord>.Failed(__parsedValue, __musoqReadFailure0);
                    }

                    SetCurrentField(null);
                    __parsedValue = __destination ?? new TlvRecord();
                    RecordParsedValue(__parsedValue);
                    SetCurrentField("Type");
                    if (base.PrepareByteInputStatus(data, 1)is { } __musoqReadFailure1)
                    {
                        return global::Musoq.Schema.Interpreters.ParseAttempt<TlvRecord>.Failed(__parsedValue, __musoqReadFailure1);
                    }

                    var _field4_Type = base.TakePreparedBytes(data, 1)[0];
                    __parsedValue.Type = _field4_Type;
                    base.RecordParsedFieldSlot(0);
                    SetCurrentField("Length");
                    if (base.PrepareByteInputStatus(data, 1)is { } __musoqReadFailure2)
                    {
                        return global::Musoq.Schema.Interpreters.ParseAttempt<TlvRecord>.Failed(__parsedValue, __musoqReadFailure2);
                    }

                    var _field6_Length = base.TakePreparedBytes(data, 1)[0];
                    __parsedValue.Length = _field6_Length;
                    base.RecordParsedFieldSlot(1);
                    SetCurrentField("Value");
                    var __musoqReadResult4 = base.ResolveSizeValueStatus<byte>((byte?)(_field6_Length), ParseErrorCode.InvalidSize);
                    if (!__musoqReadResult4.Succeeded)
                    {
                        return global::Musoq.Schema.Interpreters.ParseAttempt<TlvRecord>.Failed(__parsedValue, __musoqReadResult4.Failure!);
                    }

                    var __musoqReadSize3 = __musoqReadResult4.Value!;
                    if (base.PrepareByteArrayStatus(data, __musoqReadSize3)is { } __musoqReadFailure5)
                    {
                        return global::Musoq.Schema.Interpreters.ParseAttempt<TlvRecord>.Failed(__parsedValue, __musoqReadFailure5);
                    }

                    base.TakePreparedBytes(data, __musoqReadSize3);
                    base.RecordParsedFieldSlot(2);
                    return global::Musoq.Schema.Interpreters.ParseAttempt<TlvRecord>.Success(__parsedValue);
                }
                catch (global::Musoq.Schema.Interpreters.ParseException __parseFailure)
                {
                    return global::Musoq.Schema.Interpreters.ParseAttempt<TlvRecord>.Failed(__parsedValue, global::Musoq.Schema.Interpreters.ParseFailure.FromException(__parseFailure));
                }
            }
        }
    }
}
