// === Parsed Query ===
/*
binary Frame { N: byte, A: short be, B: int le, V: float le, W: double be }; select r.Id as Id, f.A + f.B + f.V + f.W as Observed from perf.rows() r cross apply Interpret<Frame>(r.Payload) f
*/

// === Logical Plan ===
/*
MultiStatement
  Project [r.Id as r.Id, r.Payload as r.Payload, f.A as f.A, f.B as f.B, f.V as f.V, f.W as f.W]
    Apply [Cross]
      SchemaScan [#perf.rows() as r]
      InterpretSource [#Frame(r.Payload) as f]
  Project [r.Id as Id, (((f.A + f.B) + f.V) + f.W) as Observed]
    CteRef [rf as rf]
*/

// === Physical Plan ===
/*
PhysicalMultiStatement
  PhysicalProject [r.Id as r.Id, f.A as f.A, f.B as f.B, f.V as f.V, f.W as f.W]
    PhysicalNestedLoopApply [Cross]
      PhysicalSchemaScan [#perf.rows() as r]
      PhysicalInterpretSource [#Frame(r.Payload) as f] [fresh binary result] [reusable scalar reader]
  PhysicalProject [r.Id as Id, (((f.A + f.B) + f.V) + f.W) as Observed]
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
      N: byte <- property N
      A: short <- property A
      B: int <- property B
      V: float <- property V
      W: double <- property W
    Generated [ResultRow0]
      Id: int <- field Id
      Observed: double <- field Observed

  Body
    PhaseBoundary [Begin]
    PhaseBoundary [From]
    PhaseBoundary [Begin:cte0]
    PhaseBoundary [Select]
    SourceScan [r: PerformanceRow] -> rRows
    Let [fRowsReaderBuffer: object = NULL]
    BeginResult [result: ResultRow0 from ResultRow0]
    ChunkedForEach [r in rRows]
      Let [rId: int = r.Id]
      InterpretSource [Frame.Interpret(r.Payload) -> fRows]
      Assign [fRowsReaderBuffer = fRows]
      ScalarForEach [f in fRows]
        EmitRow [result <- ResultRow0(Id: rId, Observed: (((f.A + f.B) + f.V) + f.W))]
    PhaseBoundary [End:cte0]
    CompleteResult [result: ResultRow0 <- ResultRow0]
*/

// === Generated C# ===

// === SyntaxTree:  ===
namespace Sample_EP_Binary_Feature_Primitives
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
        private static readonly IReadOnlyCollection<ISchemaColumn> __schemaColumns_compiled_r_0 = Array.AsReadOnly(new ISchemaColumn[] { new Column("Id", typeof(int), 0), new Column("Payload", typeof(byte[]), 1) });
        private static readonly Column[] __columns_compiled_result_1 = new Column[]
        {
            new Column("Id", typeof(int), 0),
            new Column("Observed", typeof(double), 1)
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

        public event QueryPhaseEventHandler PhaseChanged;
        public event DataSourceEventHandler DataSourceProgress;
        public event QueryProgressEventHandler QueryProgress;
        public IEnumerable<IReadOnlyRow> Stream(QueryRunContext queryContext)
        {
            return ComputeRows_compiled_0(queryContext);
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
                    Musoq.Generated.Interpreters.Frame fRowsReaderBuffer = null;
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
                                    var _interpreter_Frame = (fRowsReaderBuffer ?? new Musoq.Generated.Interpreters.Frame());
                                    var fRows = _interpreter_Frame.__MusoqReadFresh(r.Payload);
                                    fRowsReaderBuffer = fRows;
                                    if (fRows != null)
                                    {
                                        token.ThrowIfCancellationRequested();
                                        var f = fRows;
                                        yield return new ResultRow0(rId, (((f.A + f.B) + f.V) + f.W));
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
                                    var _interpreter_Frame = (fRowsReaderBuffer ?? new Musoq.Generated.Interpreters.Frame());
                                    var fRows = _interpreter_Frame.__MusoqReadFresh(r.Payload);
                                    fRowsReaderBuffer = fRows;
                                    if (fRows != null)
                                    {
                                        token.ThrowIfCancellationRequested();
                                        var f = fRows;
                                        yield return new ResultRow0(rId, (((f.A + f.B) + f.V) + f.W));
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
                            var _interpreter_Frame = (fRowsReaderBuffer ?? new Musoq.Generated.Interpreters.Frame());
                            var fRows = _interpreter_Frame.__MusoqReadFresh(r.Payload);
                            fRowsReaderBuffer = fRows;
                            if (fRows != null)
                            {
                                token.ThrowIfCancellationRequested();
                                var f = fRows;
                                yield return new ResultRow0(rId, (((f.A + f.B) + f.V) + f.W));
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

        private IEnumerable<ResultRow0> ComputeRows_compiled_0(QueryRunContext queryContext)
        {
            return ComputeShapeRows_compiled_0(queryContext);
        }

        private sealed class ResultRow0 : Row
        {
            public int Id { get; }
            public double Observed { get; }

            public ResultRow0(int __value0, double __value1)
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
                1 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, double>(this.Observed),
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
    /// Generated interpreter for binary schema 'Frame'.
    /// </summary>
    [global::System.Text.Json.Serialization.JsonConverter(typeof(global::Musoq.Plugins.JsonPayloadConverterFactory))]
    public sealed class Frame : BytesInterpreterBase<Frame>, IBytesInterpreterStatus<Frame>, IParserCompletionLayoutSource, global::Musoq.Plugins.IJsonPayload
    {
        public byte N { get; set; }
        public short A { get; set; }
        public int B { get; set; }
        public float V { get; set; }
        public double W { get; set; }

        private static readonly global::Musoq.Schema.Interpreters.ParserCompletionLayout __musoqCompletionLayout = new(new string[] { "N", "A", "B", "V", "W" });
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
            if (IsFieldComplete("N"))
            {
                writer.WritePropertyName("N");
                var fieldValue = this.N;
                global::Musoq.Plugins.JsonPayloadWriter.Write(writer, in fieldValue, options);
            }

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

            if (IsFieldComplete("V"))
            {
                writer.WritePropertyName("V");
                var fieldValue = this.V;
                global::Musoq.Plugins.JsonPayloadWriter.Write(writer, in fieldValue, options);
            }

            if (IsFieldComplete("W"))
            {
                writer.WritePropertyName("W");
                var fieldValue = this.W;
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
                SetCurrentField("N");
                if (base.PrepareByteInputStatus(data, 1)is { } __musoqReadFailure1)
                {
                    return global::Musoq.Schema.Interpreters.ParseAttempt<Frame>.Failed(__parsedValue, __musoqReadFailure1);
                }

                var _field1_N = base.TakePreparedBytes(data, 1)[0];
                __parsedValue.N = _field1_N;
                base.RecordParsedFieldSlot(0);
                SetCurrentField("A");
                if (base.PrepareByteInputStatus(data, 2)is { } __musoqReadFailure2)
                {
                    return global::Musoq.Schema.Interpreters.ParseAttempt<Frame>.Failed(__parsedValue, __musoqReadFailure2);
                }

                var _field1_A = global::System.Buffers.Binary.BinaryPrimitives.ReadInt16BigEndian(base.TakePreparedBytes(data, 2));
                __parsedValue.A = _field1_A;
                base.RecordParsedFieldSlot(1);
                SetCurrentField("B");
                if (base.PrepareByteInputStatus(data, 4)is { } __musoqReadFailure3)
                {
                    return global::Musoq.Schema.Interpreters.ParseAttempt<Frame>.Failed(__parsedValue, __musoqReadFailure3);
                }

                var _field1_B = global::System.Buffers.Binary.BinaryPrimitives.ReadInt32LittleEndian(base.TakePreparedBytes(data, 4));
                __parsedValue.B = _field1_B;
                base.RecordParsedFieldSlot(2);
                SetCurrentField("V");
                if (base.PrepareByteInputStatus(data, 4)is { } __musoqReadFailure4)
                {
                    return global::Musoq.Schema.Interpreters.ParseAttempt<Frame>.Failed(__parsedValue, __musoqReadFailure4);
                }

                var _field1_V = global::System.Buffers.Binary.BinaryPrimitives.ReadSingleLittleEndian(base.TakePreparedBytes(data, 4));
                __parsedValue.V = _field1_V;
                base.RecordParsedFieldSlot(3);
                SetCurrentField("W");
                if (base.PrepareByteInputStatus(data, 8)is { } __musoqReadFailure5)
                {
                    return global::Musoq.Schema.Interpreters.ParseAttempt<Frame>.Failed(__parsedValue, __musoqReadFailure5);
                }

                var _field1_W = global::System.Buffers.Binary.BinaryPrimitives.ReadDoubleBigEndian(base.TakePreparedBytes(data, 8));
                __parsedValue.W = _field1_W;
                base.RecordParsedFieldSlot(4);
                return global::Musoq.Schema.Interpreters.ParseAttempt<Frame>.Success(__parsedValue);
            }
            catch (global::Musoq.Schema.Interpreters.ParseException __parseFailure)
            {
                return global::Musoq.Schema.Interpreters.ParseAttempt<Frame>.Failed(__parsedValue, global::Musoq.Schema.Interpreters.ParseFailure.FromException(__parseFailure));
            }
        }
    }
}
