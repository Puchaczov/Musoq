// === Parsed Query ===
/*
binary Body { A: byte, B: byte };
                    binary Frame {
                        ExactLength: byte,
                        Exact: substream[ExactLength] as Body exact,
                        LaxLength: byte,
                        Lax: substream[LaxLength] as Body lax,
                        InlineLength: byte,
                        Inline: substream[InlineLength] as { A: byte, B: byte }
                    };
                    select f.Exact.A, f.Exact.B, f.Lax.A, f.Lax.B, f.Inline.A, f.Inline.B
                    from #test.files() src
                    cross apply Interpret<Frame>(src.Content) f
*/

// === Logical Plan ===
/*
MultiStatement
  Project [src.Content as src.Content, f.Exact as f.Exact, f.Lax as f.Lax, f.Inline as f.Inline]
    Apply [Cross]
      SchemaScan [#test.files() as src]
      InterpretSource [#Frame(src.Content) as f]
  Project [f.Exact.A as f.Exact.A, f.Exact.B as f.Exact.B, f.Lax.A as f.Lax.A, f.Lax.B as f.Lax.B, f.Inline.A as f.Inline.A, f.Inline.B as f.Inline.B]
    CteRef [srcf as srcf]
*/

// === Physical Plan ===
/*
PhysicalMultiStatement
  PhysicalProject [f.Exact as f.Exact, f.Lax as f.Lax, f.Inline as f.Inline]
    PhysicalNestedLoopApply [Cross]
      PhysicalSchemaScan [#test.files() as src]
      PhysicalInterpretSource [#Frame(src.Content) as f]
  PhysicalProject [f.Exact.A as f.Exact.A, f.Exact.B as f.Exact.B, f.Lax.A as f.Lax.A, f.Lax.B as f.Lax.B, f.Inline.A as f.Inline.A, f.Inline.B as f.Inline.B]
    PhysicalCteRef [srcf as srcf]
*/

// === Execution Plan ===
/*
ExecutionPlan [compiled]
  Shapes
    SourceEntity [src: BinaryEntity]
      Content: byte[] <- property Content
    SourceEntity [f: object]
      ExactLength: byte <- property ExactLength
      Exact: object <- property Exact
      Exact.A: byte <- nested property Exact.A
      Exact.B: byte <- nested property Exact.B
      LaxLength: byte <- property LaxLength
      Lax: object <- property Lax
      Lax.A: byte <- nested property Lax.A
      Lax.B: byte <- nested property Lax.B
      InlineLength: byte <- property InlineLength
      Inline: object <- property Inline
    Generated [ResultRow0]
      f.Exact.A: byte <- field f_Exact_A
      f.Exact.B: byte <- field f_Exact_B
      f.Lax.A: byte <- field f_Lax_A
      f.Lax.B: byte <- field f_Lax_B
      f.Inline.A: byte <- field f_Inline_A
      f.Inline.B: byte <- field f_Inline_B

  Body
    PhaseBoundary [Begin]
    PhaseBoundary [From]
    PhaseBoundary [Begin:cte0]
    PhaseBoundary [Select]
    SourceScan [src: BinaryEntity] -> srcRows
    CreateShapeRows [result: ResultRow0 from ResultRow0]
    ChunkedForEach [src in srcRows]
      InterpretSource [Frame.Interpret(src.Content) -> fRows]
      ScalarForEach [f in fRows]
        AppendShape [result <- ResultRow0(f.Exact.A: f.Exact.A, f.Exact.B: f.Exact.B, f.Lax.A: f.Lax.A, f.Lax.B: f.Lax.B, f.Inline.A: f.Inline.A, f.Inline.B: f.Inline.B)]
    PhaseBoundary [End:cte0]
    ReturnRows [result: ResultRow0 <- ResultRow0]
*/

// === Generated C# ===

// === SyntaxTree:  ===
namespace GeneratedSample_Q309_SpecBinaryStructuredSubstreams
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
            new Column("f.Exact.A", typeof(byte), 0),
            new Column("f.Exact.B", typeof(byte), 1),
            new Column("f.Lax.A", typeof(byte), 2),
            new Column("f.Lax.B", typeof(byte), 3),
            new Column("f.Inline.A", typeof(byte), 4),
            new Column("f.Inline.B", typeof(byte), 5)
        };
        private static readonly IReadOnlyCollection<ISchemaColumn> __schemaColumns_compiled_src_0 = Array.AsReadOnly(new ISchemaColumn[] { new Column("Content", typeof(byte[]), 0) });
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
                    var __srcSchema = provider.GetSchema("#test");
                    var srcRowsSource = SourceInvocation<Musoq.Evaluator.Tests.BinaryOrTextualEvaluatorTestBase.BinaryEntity>.Open(__srcSchema, "files", new SourceExecutionContext("src:1", sourceExecutionPlans["src:1"], token, __schemaColumns_compiled_src_0, sourceRuntimeSettingsBySourceContextId["src:1"], logger, OnDataSourceProgress) { WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["src:1"].Identity) }, global::Musoq.Schema.SourceArguments.Empty);
                    var srcRows = __musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Evaluator.Tests.BinaryOrTextualEvaluatorTestBase.BinaryEntity>(srcRowsSource.Chunks, __musoqProgressContext, "src:1") : srcRowsSource.Chunks;
                    foreach (var srcChunk in srcRows)
                    {
                        if (srcChunk is global::Musoq.Schema.DataSources.RowChunk<Musoq.Evaluator.Tests.BinaryOrTextualEvaluatorTestBase.BinaryEntity> srcChunkView)
                        {
                            if (srcChunkView.Source is Musoq.Evaluator.Tests.BinaryOrTextualEvaluatorTestBase.BinaryEntity[] srcChunkViewArray)
                            {
                                int srcChunkViewOffset = srcChunkView.Offset;
                                for (int srcIndex = 0, srcIndexCount = srcChunkView.Count; srcIndex < srcIndexCount; ++srcIndex)
                                {
                                    if ((srcIndex & 1023) == 0)
                                    {
                                        token.ThrowIfCancellationRequested();
                                    }

                                    var src = srcChunkViewArray[srcChunkViewOffset + srcIndex];
                                    var _interpreter_Frame = new Musoq.Generated.Interpreters.Frame();
                                    var fRows = _interpreter_Frame.Interpret(src.Content);
                                    if (fRows != null)
                                    {
                                        token.ThrowIfCancellationRequested();
                                        var f = fRows;
                                        yield return new ResultRow0(f.Exact.A, f.Exact.B, f.Lax.A, f.Lax.B, ((Musoq.Generated.Interpreters.Inline_Inline)f.Inline).A, ((Musoq.Generated.Interpreters.Inline_Inline)f.Inline).B);
                                    }
                                }

                                continue;
                            }

                            if (srcChunkView.Source is List<Musoq.Evaluator.Tests.BinaryOrTextualEvaluatorTestBase.BinaryEntity> srcChunkViewList)
                            {
                                int srcChunkViewOffset = srcChunkView.Offset;
                                for (int srcIndex = 0, srcIndexCount = srcChunkView.Count; srcIndex < srcIndexCount; ++srcIndex)
                                {
                                    if ((srcIndex & 1023) == 0)
                                    {
                                        token.ThrowIfCancellationRequested();
                                    }

                                    var src = srcChunkViewList[srcChunkViewOffset + srcIndex];
                                    var _interpreter_Frame = new Musoq.Generated.Interpreters.Frame();
                                    var fRows = _interpreter_Frame.Interpret(src.Content);
                                    if (fRows != null)
                                    {
                                        token.ThrowIfCancellationRequested();
                                        var f = fRows;
                                        yield return new ResultRow0(f.Exact.A, f.Exact.B, f.Lax.A, f.Lax.B, ((Musoq.Generated.Interpreters.Inline_Inline)f.Inline).A, ((Musoq.Generated.Interpreters.Inline_Inline)f.Inline).B);
                                    }
                                }

                                continue;
                            }
                        }

                        for (int srcIndex = 0, srcIndexCount = srcChunk.Count; srcIndex < srcIndexCount; ++srcIndex)
                        {
                            if ((srcIndex & 1023) == 0)
                            {
                                token.ThrowIfCancellationRequested();
                            }

                            var src = srcChunk[srcIndex];
                            var _interpreter_Frame = new Musoq.Generated.Interpreters.Frame();
                            var fRows = _interpreter_Frame.Interpret(src.Content);
                            if (fRows != null)
                            {
                                token.ThrowIfCancellationRequested();
                                var f = fRows;
                                yield return new ResultRow0(f.Exact.A, f.Exact.B, f.Lax.A, f.Lax.B, ((Musoq.Generated.Interpreters.Inline_Inline)f.Inline).A, ((Musoq.Generated.Interpreters.Inline_Inline)f.Inline).B);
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
            public ResultRow0(byte __value0, byte __value1, byte __value2, byte __value3, byte __value4, byte __value5)
            {
                f_Exact_A = __value0;
                f_Exact_B = __value1;
                f_Lax_A = __value2;
                f_Lax_B = __value3;
                f_Inline_A = __value4;
                f_Inline_B = __value5;
            }

            public override int Count => 6;
            public byte f_Exact_A { get; private set; }
            public byte f_Exact_B { get; private set; }
            public byte f_Inline_A { get; private set; }
            public byte f_Inline_B { get; private set; }
            public byte f_Lax_A { get; private set; }
            public byte f_Lax_B { get; private set; }

            public override void AssignValue<T>(int columnNumber, T value)
            {
                global::Musoq.Runtime.Tables.TypedColumnRead.Discard<T>(columnNumber switch
                {
                    0 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, byte>(this.f_Exact_A = global::Musoq.Runtime.Tables.TypedColumnRead.Read<byte, T>(value)),
                    1 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, byte>(this.f_Exact_B = global::Musoq.Runtime.Tables.TypedColumnRead.Read<byte, T>(value)),
                    2 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, byte>(this.f_Lax_A = global::Musoq.Runtime.Tables.TypedColumnRead.Read<byte, T>(value)),
                    3 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, byte>(this.f_Lax_B = global::Musoq.Runtime.Tables.TypedColumnRead.Read<byte, T>(value)),
                    4 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, byte>(this.f_Inline_A = global::Musoq.Runtime.Tables.TypedColumnRead.Read<byte, T>(value)),
                    5 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, byte>(this.f_Inline_B = global::Musoq.Runtime.Tables.TypedColumnRead.Read<byte, T>(value)),
                    _ => throw new ArgumentOutOfRangeException(nameof(columnNumber))});
            }

            public override T GetValue<T>(int columnIndex) => columnIndex switch
            {
                0 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, byte>(this.f_Exact_A),
                1 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, byte>(this.f_Exact_B),
                2 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, byte>(this.f_Lax_A),
                3 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, byte>(this.f_Lax_B),
                4 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, byte>(this.f_Inline_A),
                5 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, byte>(this.f_Inline_B),
                _ => throw new ArgumentOutOfRangeException(nameof(columnIndex))};
            public override bool HasColumn(string name) => name switch
            {
                "f.Exact.A" => true,
                "f_Exact_A" => true,
                "f.Exact.B" => true,
                "f_Exact_B" => true,
                "f.Lax.A" => true,
                "f_Lax_A" => true,
                "f.Lax.B" => true,
                "f_Lax_B" => true,
                "f.Inline.A" => true,
                "f_Inline_A" => true,
                "f.Inline.B" => true,
                "f_Inline_B" => true,
                _ => false
            };
            public override void VisitColumns<TVisitor>(ref TVisitor visitor)
            {
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(0, this.f_Exact_A, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(1, this.f_Exact_B, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(2, this.f_Lax_A, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(3, this.f_Lax_B, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(4, this.f_Inline_A, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(5, this.f_Inline_B, ref visitor);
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
    /// Generated interpreter for binary schema 'Body'.
    /// </summary>
    [global::System.Text.Json.Serialization.JsonConverter(typeof(global::Musoq.Plugins.JsonPayloadConverterFactory))]
    public sealed class Body : BytesInterpreterBase<Body>, IBytesInterpreterStatus<Body>, IParserCompletionLayoutSource, global::Musoq.Plugins.IJsonPayload
    {
        public byte A { get; set; }
        public byte B { get; set; }

        private static readonly global::Musoq.Schema.Interpreters.ParserCompletionLayout __musoqCompletionLayout = new(new string[] { "A", "B" });
        global::Musoq.Schema.Interpreters.ParserCompletionLayout global::Musoq.Schema.Interpreters.IParserCompletionLayoutSource.CompletionLayout => __musoqCompletionLayout;

        private System.Collections.Generic.IReadOnlySet<string>? __completedFieldNames;
        public bool IsFieldComplete(string name) => __completedFieldNames?.Contains(name) ?? true;
        protected override void AttachPartialFieldNames(Body value, System.Collections.Generic.IReadOnlySet<string> completedFields)
        {
            value.__completedFieldNames = completedFields;
        }

        public void WriteJson(global::System.Text.Json.Utf8JsonWriter writer, global::System.Text.Json.JsonSerializerOptions? options = null)
        {
            writer.WriteStartObject();
            if (IsFieldComplete("A"))
            {
                writer.WritePropertyName("A");
                var fieldValue = this.A;
                global::Musoq.Plugins.JsonPayloadWriter.Write(writer, in fieldValue, options);
            }

            if (IsFieldComplete("B"))
            {
                writer.WritePropertyName("B");
                var fieldValue = this.B;
                global::Musoq.Plugins.JsonPayloadWriter.Write(writer, in fieldValue, options);
            }

            writer.WriteEndObject();
        }

        public override string SchemaName => "Body";

        public override Body InterpretAt(ReadOnlySpan<byte> data, int offset) => ((global::Musoq.Schema.Interpreters.IBytesInterpreterStatus<Body>)this).ReadAt(data, offset).GetValueOrThrow();
        global::Musoq.Schema.Interpreters.ParseAttempt<Body> global::Musoq.Schema.Interpreters.IBytesInterpreterStatus<Body>.ReadAt(ReadOnlySpan<byte> data, int offset)
        {
            Body? __parsedValue = null;
            try
            {
                if (base.InitializeParsePositionStatus(data, offset)is { } __musoqReadFailure0)
                {
                    return global::Musoq.Schema.Interpreters.ParseAttempt<Body>.Failed(__parsedValue, __musoqReadFailure0);
                }

                SetCurrentField(null);
                __parsedValue = new Body();
                RecordParsedValue(__parsedValue);
                SetCurrentField("A");
                if (base.PrepareByteInputStatus(data, 1)is { } __musoqReadFailure1)
                {
                    return global::Musoq.Schema.Interpreters.ParseAttempt<Body>.Failed(__parsedValue, __musoqReadFailure1);
                }

                var _field1_A = base.TakePreparedBytes(data, 1)[0];
                __parsedValue.A = _field1_A;
                base.RecordParsedFieldSlot(0);
                SetCurrentField("B");
                if (base.PrepareByteInputStatus(data, 1)is { } __musoqReadFailure2)
                {
                    return global::Musoq.Schema.Interpreters.ParseAttempt<Body>.Failed(__parsedValue, __musoqReadFailure2);
                }

                var _field1_B = base.TakePreparedBytes(data, 1)[0];
                __parsedValue.B = _field1_B;
                base.RecordParsedFieldSlot(1);
                return global::Musoq.Schema.Interpreters.ParseAttempt<Body>.Success(__parsedValue);
            }
            catch (global::Musoq.Schema.Interpreters.ParseException __parseFailure)
            {
                return global::Musoq.Schema.Interpreters.ParseAttempt<Body>.Failed(__parsedValue, global::Musoq.Schema.Interpreters.ParseFailure.FromException(__parseFailure));
            }
        }
    }

    /// <summary>
    /// Generated interpreter for binary schema 'Frame'.
    /// </summary>
    [global::System.Text.Json.Serialization.JsonConverter(typeof(global::Musoq.Plugins.JsonPayloadConverterFactory))]
    public sealed class Frame : BytesInterpreterBase<Frame>, IBytesInterpreterStatus<Frame>, IParserCompletionLayoutSource, global::Musoq.Plugins.IJsonPayload
    {
        public byte ExactLength { get; set; }
        public Body Exact { get; set; }
        public byte LaxLength { get; set; }
        public Body Lax { get; set; }
        public byte InlineLength { get; set; }
        public Inline_Inline Inline { get; set; }

        private static readonly global::Musoq.Schema.Interpreters.ParserCompletionLayout __musoqCompletionLayout = new(new string[] { "ExactLength", "Exact", "LaxLength", "Lax", "InlineLength", "Inline" });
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
            if (IsFieldComplete("ExactLength"))
            {
                writer.WritePropertyName("ExactLength");
                var fieldValue = this.ExactLength;
                global::Musoq.Plugins.JsonPayloadWriter.Write(writer, in fieldValue, options);
            }

            if (IsFieldComplete("Exact"))
            {
                writer.WritePropertyName("Exact");
                var fieldValue = this.Exact;
                global::Musoq.Plugins.JsonPayloadWriter.Write(writer, in fieldValue, options);
            }

            if (IsFieldComplete("LaxLength"))
            {
                writer.WritePropertyName("LaxLength");
                var fieldValue = this.LaxLength;
                global::Musoq.Plugins.JsonPayloadWriter.Write(writer, in fieldValue, options);
            }

            if (IsFieldComplete("Lax"))
            {
                writer.WritePropertyName("Lax");
                var fieldValue = this.Lax;
                global::Musoq.Plugins.JsonPayloadWriter.Write(writer, in fieldValue, options);
            }

            if (IsFieldComplete("InlineLength"))
            {
                writer.WritePropertyName("InlineLength");
                var fieldValue = this.InlineLength;
                global::Musoq.Plugins.JsonPayloadWriter.Write(writer, in fieldValue, options);
            }

            if (IsFieldComplete("Inline"))
            {
                writer.WritePropertyName("Inline");
                var fieldValue = this.Inline;
                global::Musoq.Plugins.JsonPayloadWriter.Write(writer, in fieldValue, options);
            }

            writer.WriteEndObject();
        }

        public override string SchemaName => "Frame";

        public override Frame InterpretAt(ReadOnlySpan<byte> data, int offset) => ((global::Musoq.Schema.Interpreters.IBytesInterpreterStatus<Frame>)this).ReadAt(data, offset).GetValueOrThrow();
        global::Musoq.Schema.Interpreters.ParseAttempt<Frame> global::Musoq.Schema.Interpreters.IBytesInterpreterStatus<Frame>.ReadAt(ReadOnlySpan<byte> data, int offset)
        {
            Frame? __parsedValue = null;
            try
            {
                if (base.InitializeParsePositionStatus(data, offset)is { } __musoqReadFailure0)
                {
                    return global::Musoq.Schema.Interpreters.ParseAttempt<Frame>.Failed(__parsedValue, __musoqReadFailure0);
                }

                SetCurrentField(null);
                __parsedValue = new Frame();
                RecordParsedValue(__parsedValue);
                SetCurrentField("ExactLength");
                if (base.PrepareByteInputStatus(data, 1)is { } __musoqReadFailure1)
                {
                    return global::Musoq.Schema.Interpreters.ParseAttempt<Frame>.Failed(__parsedValue, __musoqReadFailure1);
                }

                var _field11_ExactLength = base.TakePreparedBytes(data, 1)[0];
                __parsedValue.ExactLength = _field11_ExactLength;
                base.RecordParsedFieldSlot(0);
                SetCurrentField("Exact");
                var __musoqReadResult2 = base.ResolveSizeValueStatus<byte>((byte?)(_field11_ExactLength), ParseErrorCode.InvalidSize);
                if (!__musoqReadResult2.Succeeded)
                {
                    return global::Musoq.Schema.Interpreters.ParseAttempt<Frame>.Failed(__parsedValue, __musoqReadResult2.Failure!);
                }

                var __field5_Exact_substreamLength = __musoqReadResult2.Value!;
                if (base.PrepareSubstreamStatus(data, __field5_Exact_substreamLength)is { } __musoqReadFailure3)
                {
                    return global::Musoq.Schema.Interpreters.ParseAttempt<Frame>.Failed(__parsedValue, __musoqReadFailure3);
                }

                var __field5_Exact_substreamSlice = data.Slice(ParsePosition, __field5_Exact_substreamLength);
                var __field5_Exact_substreamStart = ParsePosition;
                var __field5_Exact_substreamInterpreter = new Body();
                var __musoqReadResult4 = base.InterpretNestedAtStatus(__field5_Exact_substreamInterpreter, __field5_Exact_substreamSlice, 0, "Exact");
                if (!__musoqReadResult4.Succeeded)
                {
                    return global::Musoq.Schema.Interpreters.ParseAttempt<Frame>.Failed(__parsedValue, __musoqReadResult4.Failure!);
                }

                var _field5_Exact = __musoqReadResult4.Value!;
                if (base.CheckSubstreamConsumptionStatus("Exact", __field5_Exact_substreamLength, __field5_Exact_substreamInterpreter)is { } __musoqReadFailure5)
                {
                    return global::Musoq.Schema.Interpreters.ParseAttempt<Frame>.Failed(__parsedValue, __musoqReadFailure5);
                }

                ParsePosition = __field5_Exact_substreamStart + __field5_Exact_substreamLength;
                BitOffset = 0;
                __parsedValue.Exact = _field5_Exact;
                base.RecordParsedFieldSlot(1);
                SetCurrentField("LaxLength");
                if (base.PrepareByteInputStatus(data, 1)is { } __musoqReadFailure6)
                {
                    return global::Musoq.Schema.Interpreters.ParseAttempt<Frame>.Failed(__parsedValue, __musoqReadFailure6);
                }

                var _field9_LaxLength = base.TakePreparedBytes(data, 1)[0];
                __parsedValue.LaxLength = _field9_LaxLength;
                base.RecordParsedFieldSlot(2);
                SetCurrentField("Lax");
                var __musoqReadResult7 = base.ResolveSizeValueStatus<byte>((byte?)(_field9_LaxLength), ParseErrorCode.InvalidSize);
                if (!__musoqReadResult7.Succeeded)
                {
                    return global::Musoq.Schema.Interpreters.ParseAttempt<Frame>.Failed(__parsedValue, __musoqReadResult7.Failure!);
                }

                var __field3_Lax_substreamLength = __musoqReadResult7.Value!;
                if (base.PrepareSubstreamStatus(data, __field3_Lax_substreamLength)is { } __musoqReadFailure8)
                {
                    return global::Musoq.Schema.Interpreters.ParseAttempt<Frame>.Failed(__parsedValue, __musoqReadFailure8);
                }

                var __field3_Lax_substreamSlice = data.Slice(ParsePosition, __field3_Lax_substreamLength);
                var __field3_Lax_substreamStart = ParsePosition;
                var __field3_Lax_substreamInterpreter = new Body();
                var __musoqReadResult9 = base.InterpretNestedAtStatus(__field3_Lax_substreamInterpreter, __field3_Lax_substreamSlice, 0, "Lax");
                if (!__musoqReadResult9.Succeeded)
                {
                    return global::Musoq.Schema.Interpreters.ParseAttempt<Frame>.Failed(__parsedValue, __musoqReadResult9.Failure!);
                }

                var _field3_Lax = __musoqReadResult9.Value!;
                ParsePosition = __field3_Lax_substreamStart + __field3_Lax_substreamLength;
                BitOffset = 0;
                __parsedValue.Lax = _field3_Lax;
                base.RecordParsedFieldSlot(3);
                SetCurrentField("InlineLength");
                if (base.PrepareByteInputStatus(data, 1)is { } __musoqReadFailure10)
                {
                    return global::Musoq.Schema.Interpreters.ParseAttempt<Frame>.Failed(__parsedValue, __musoqReadFailure10);
                }

                var _field12_InlineLength = base.TakePreparedBytes(data, 1)[0];
                __parsedValue.InlineLength = _field12_InlineLength;
                base.RecordParsedFieldSlot(4);
                SetCurrentField("Inline");
                var __musoqReadResult11 = base.ResolveSizeValueStatus<byte>((byte?)(_field12_InlineLength), ParseErrorCode.InvalidSize);
                if (!__musoqReadResult11.Succeeded)
                {
                    return global::Musoq.Schema.Interpreters.ParseAttempt<Frame>.Failed(__parsedValue, __musoqReadResult11.Failure!);
                }

                var __field6_Inline_substreamLength = __musoqReadResult11.Value!;
                if (base.PrepareSubstreamStatus(data, __field6_Inline_substreamLength)is { } __musoqReadFailure12)
                {
                    return global::Musoq.Schema.Interpreters.ParseAttempt<Frame>.Failed(__parsedValue, __musoqReadFailure12);
                }

                var __field6_Inline_substreamSlice = data.Slice(ParsePosition, __field6_Inline_substreamLength);
                var __field6_Inline_substreamStart = ParsePosition;
                var __field6_Inline_substreamInterpreter = new Inline_Inline();
                var __musoqReadResult13 = base.InterpretNestedAtStatus(__field6_Inline_substreamInterpreter, __field6_Inline_substreamSlice, 0, "Inline");
                if (!__musoqReadResult13.Succeeded)
                {
                    return global::Musoq.Schema.Interpreters.ParseAttempt<Frame>.Failed(__parsedValue, __musoqReadResult13.Failure!);
                }

                var _field6_Inline = __musoqReadResult13.Value!;
                if (base.CheckSubstreamConsumptionStatus("Inline", __field6_Inline_substreamLength, __field6_Inline_substreamInterpreter)is { } __musoqReadFailure14)
                {
                    return global::Musoq.Schema.Interpreters.ParseAttempt<Frame>.Failed(__parsedValue, __musoqReadFailure14);
                }

                ParsePosition = __field6_Inline_substreamStart + __field6_Inline_substreamLength;
                BitOffset = 0;
                __parsedValue.Inline = _field6_Inline;
                base.RecordParsedFieldSlot(5);
                return global::Musoq.Schema.Interpreters.ParseAttempt<Frame>.Success(__parsedValue);
            }
            catch (global::Musoq.Schema.Interpreters.ParseException __parseFailure)
            {
                return global::Musoq.Schema.Interpreters.ParseAttempt<Frame>.Failed(__parsedValue, global::Musoq.Schema.Interpreters.ParseFailure.FromException(__parseFailure));
            }
        }
    }

    /// <summary>
    /// Generated nested interpreter for inline schema 'Inline_Inline'.
    /// </summary>
    [global::System.Text.Json.Serialization.JsonConverter(typeof(global::Musoq.Plugins.JsonPayloadConverterFactory))]
    public sealed class Inline_Inline : BytesInterpreterBase<Inline_Inline>, IBytesInterpreterStatus<Inline_Inline>, IParserCompletionLayoutSource, global::Musoq.Plugins.IJsonPayload
    {
        public byte A { get; set; }
        public byte B { get; set; }

        private static readonly global::Musoq.Schema.Interpreters.ParserCompletionLayout __musoqCompletionLayout = new(new string[] { "A", "B" });
        global::Musoq.Schema.Interpreters.ParserCompletionLayout global::Musoq.Schema.Interpreters.IParserCompletionLayoutSource.CompletionLayout => __musoqCompletionLayout;

        private System.Collections.Generic.IReadOnlySet<string>? __completedFieldNames;
        public bool IsFieldComplete(string name) => __completedFieldNames?.Contains(name) ?? true;
        protected override void AttachPartialFieldNames(Inline_Inline value, System.Collections.Generic.IReadOnlySet<string> completedFields)
        {
            value.__completedFieldNames = completedFields;
        }

        public void WriteJson(global::System.Text.Json.Utf8JsonWriter writer, global::System.Text.Json.JsonSerializerOptions? options = null)
        {
            writer.WriteStartObject();
            if (IsFieldComplete("A"))
            {
                writer.WritePropertyName("A");
                var fieldValue = this.A;
                global::Musoq.Plugins.JsonPayloadWriter.Write(writer, in fieldValue, options);
            }

            if (IsFieldComplete("B"))
            {
                writer.WritePropertyName("B");
                var fieldValue = this.B;
                global::Musoq.Plugins.JsonPayloadWriter.Write(writer, in fieldValue, options);
            }

            writer.WriteEndObject();
        }

        public override string SchemaName => "Inline_Inline";

        public override Inline_Inline InterpretAt(ReadOnlySpan<byte> data, int offset) => ((global::Musoq.Schema.Interpreters.IBytesInterpreterStatus<Inline_Inline>)this).ReadAt(data, offset).GetValueOrThrow();
        global::Musoq.Schema.Interpreters.ParseAttempt<Inline_Inline> global::Musoq.Schema.Interpreters.IBytesInterpreterStatus<Inline_Inline>.ReadAt(ReadOnlySpan<byte> data, int offset)
        {
            Inline_Inline? __parsedValue = null;
            try
            {
                if (base.InitializeParsePositionStatus(data, offset)is { } __musoqReadFailure0)
                {
                    return global::Musoq.Schema.Interpreters.ParseAttempt<Inline_Inline>.Failed(__parsedValue, __musoqReadFailure0);
                }

                SetCurrentField(null);
                __parsedValue = new Inline_Inline();
                RecordParsedValue(__parsedValue);
                SetCurrentField("A");
                if (base.PrepareByteInputStatus(data, 1)is { } __musoqReadFailure1)
                {
                    return global::Musoq.Schema.Interpreters.ParseAttempt<Inline_Inline>.Failed(__parsedValue, __musoqReadFailure1);
                }

                var _field1_A = base.TakePreparedBytes(data, 1)[0];
                __parsedValue.A = _field1_A;
                base.RecordParsedFieldSlot(0);
                SetCurrentField("B");
                if (base.PrepareByteInputStatus(data, 1)is { } __musoqReadFailure2)
                {
                    return global::Musoq.Schema.Interpreters.ParseAttempt<Inline_Inline>.Failed(__parsedValue, __musoqReadFailure2);
                }

                var _field1_B = base.TakePreparedBytes(data, 1)[0];
                __parsedValue.B = _field1_B;
                base.RecordParsedFieldSlot(1);
                return global::Musoq.Schema.Interpreters.ParseAttempt<Inline_Inline>.Success(__parsedValue);
            }
            catch (global::Musoq.Schema.Interpreters.ParseException __parseFailure)
            {
                return global::Musoq.Schema.Interpreters.ParseAttempt<Inline_Inline>.Failed(__parsedValue, global::Musoq.Schema.Interpreters.ParseFailure.FromException(__parseFailure));
            }
        }
    }
}
