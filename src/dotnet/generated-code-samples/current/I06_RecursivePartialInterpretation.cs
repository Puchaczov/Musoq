// === Parsed Query ===
/*
binary SampleBlock { ValueCount: byte, Values: byte[ValueCount] } binary SampleBatch { Blocks: SampleBlock[2] } with recursive offs (Bytes, Off, Used) as (select f.Content, 0, 0 from #test.files() f union all select o.Bytes, o.Off + o.Used, p.BytesConsumed from offs o cross apply PartialInterpret<SampleBatch>(FromBase64(ToBase64(o.Bytes, o.Off + o.Used, Length(o.Bytes) - o.Off - o.Used))) p where o.Off + o.Used < Length(o.Bytes)) select o.Off, o.Used from offs o
*/

// === Logical Plan ===
/*
Cte
  Definition [offs]
    RecursiveCte [offs] [All]
      Anchor
        MultiStatement
          Project [f.Content as Bytes, 0 as Off, 0 as Used]
            SchemaScan [#test.files() as f]
      RecursiveMember
        MultiStatement
          Project [o.Bytes as o.Bytes, o.Off as o.Off, o.Used as o.Used, p.BytesConsumed as p.BytesConsumed]
            Apply [Cross]
              CteRef [offs as o]
              InterpretSource [#SampleBatch(FromBase64(ToBase64(o.Bytes, (o.Off + o.Used), ((Length(o.Bytes) - o.Off) - o.Used)))) as p]
          Project [o.Bytes as Bytes, (o.Off + o.Used) as o.Off + o.Used, p.BytesConsumed as BytesConsumed]
            Filter [((o.Off + o.Used) < Length(o.Bytes))]
              CteRef [op as op]
  Query
    MultiStatement
      Project [o.Off as Off, o.Used as Used]
        CteRef [offs as o]
*/

// === Physical Plan ===
/*
PhysicalCte
  Definition [offs]
    PhysicalRecursiveCte [offs] [All]
      Anchor
        PhysicalMultiStatement
          PhysicalProject [f.Content as Bytes, 0 as Off, 0 as Used]
            PhysicalSchemaScan [#test.files() as f]
      RecursiveMember
        PhysicalMultiStatement
          PhysicalProject [o.Bytes as o.Bytes, o.Off as o.Off, o.Used as o.Used, p.BytesConsumed as p.BytesConsumed]
            PhysicalNestedLoopApply [Cross] [guards: PreApplyRight: ((o.Off + o.Used) < Length(o.Bytes))]
              PhysicalCteRef [offs as o]
              PhysicalInterpretSource [#SampleBatch(FromBase64(ToBase64(o.Bytes, (o.Off + o.Used), ((Length(o.Bytes) - o.Off) - o.Used)))) as p]
          PhysicalProject [o.Bytes as Bytes, (o.Off + o.Used) as o.Off + o.Used, p.BytesConsumed as BytesConsumed]
            PhysicalFilter [((o.Off + o.Used) < Length(o.Bytes))]
              PhysicalCteRef [op as op]
  Query
    PhysicalMultiStatement
      PhysicalProject [o.Off as Off, o.Used as Used]
        PhysicalCteRef [offs as o]
*/

// === Execution Plan ===
/*
ExecutionPlan [compiled]
  Shapes
    SourceEntity [f: BinaryEntity]
      Content: byte[] <- property Content
    Generated [Cte0Row0]
      Bytes: byte[] <- field Bytes
      Off: int <- field Off
      Used: int <- field Used
    TableRow [o]
      Bytes: byte[] <- field Bytes
      Off: int <- field Off
      Used: int <- field Used
    SourceEntity [p: object]
      ParsedFields: object <- property ParsedFields
      ErrorField: string <- property ErrorField
      ErrorMessage: string <- property ErrorMessage
      BytesConsumed: int <- property BytesConsumed
      CompletedFields: IReadOnlySet<string> <- property CompletedFields
      IsSuccess: bool <- property IsSuccess
      BitOffset: int <- property BitOffset
    TableRow [o]
      Bytes: byte[] <- field Bytes
      Off: int <- field Off
      Used: int <- field Used
    Generated [ResultRow0]
      Off: int <- field Off
      Used: int <- field Used

  Body
    PhaseBoundary [Begin]
    PhaseBoundary [Begin:cte0]
    PhaseBoundary [From:cte0]
    RecursiveCte [offs; result cte0; frontiers cte0CurrentFrontier, cte0NextFrontier; identity none; max iterations 1000; max rows 10000000; max snapshot rows 10000000]
      Anchor
        SourceScan [f: BinaryEntity] -> cte0CurrentFrontier_fRows
        ChunkedForEach [f in cte0CurrentFrontier_fRows]
          RecursiveAppend [cte0CurrentFrontier <- Cte0Row0(Bytes: f.Content, Off: 0, Used: 0); identity none; guard cte0.Count + cte0CurrentFrontier.Count < 10000000]
      RecursiveMember
        ForEach [o in cte0CurrentFrontier]
          CreateObject [__compiled5LibraryBase0: LibraryBase]
          ContinueIf [NOT (((o.Off + o.Used) < Length(o.Bytes)) = TRUE)]
          InterpretSource [SampleBatch.PartialInterpret(OwnedBufferSnapshot(o.Bytes, (o.Off + o.Used), ((Length(o.Bytes) - o.Off) - o.Used); maximum-read=512)) -> cte0NextFrontier_pRows]
          ScalarForEach [p in cte0NextFrontier_pRows]
            RecursiveAppend [cte0NextFrontier <- Cte0Row0(Bytes: o.Bytes, Off: (o.Off + o.Used), Used: p.BytesConsumed); identity none; guard cte0.Count + cte0NextFrontier.Count < 10000000]
    PhaseBoundary [Where:cte0]
    PhaseBoundary [Select:cte0]
    StoreTable [cte0 -> _cteRowResults.Slot0: List<Cte0Row0>]
    PhaseBoundary [End:cte0]
    CreateShapeRows [result: ResultRow0 from ResultRow0]
    PhaseBoundary [From]
    ForEach [o in _cteRowResults.Slot0]
      AppendShape [result <- ResultRow0(Off: o.Off, Used: o.Used)]
    PhaseBoundary [Select]
    ReturnRows [result: ResultRow0 <- ResultRow0]
*/

// === Generated C# ===

// === SyntaxTree:  ===
namespace GeneratedSample_I06_RecursivePartialInterpretation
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
            new Column("Off", typeof(int), 0),
            new Column("Used", typeof(int), 1)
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
                var _cteRowResults = new CteRowResults();
                var __musoqExecutionState = ExecutionState.Capture(queryContext.TypedParameters);
                ScriptParameterBinder.ValidateNoUnknownParameters(__musoqExecutionState, Array.Empty<string>());
                OnPhaseChanged("compiled", QueryPhase.Begin);
                OnPhaseChanged("compiled:cte0", QueryPhase.Begin);
                try
                {
                    OnPhaseChanged("compiled:cte0", QueryPhase.From);
                    var cte0 = new List<Cte0Row0>();
                    var cte0CurrentFrontier = new List<Cte0Row0>();
                    var cte0NextFrontier = new List<Cte0Row0>();
                    int __cte0Iteration = 0;
                    int __cte0CancellationCounter = 0;
                    var __cte0CurrentFrontier_fSchema = provider.GetSchema("#test");
                    var cte0CurrentFrontier_fRowsSource = SourceInvocation<Musoq.Evaluator.Tests.BinaryOrTextualEvaluatorTestBase.BinaryEntity>.Open(__cte0CurrentFrontier_fSchema, "files", new SourceExecutionContext("f:1", sourceExecutionPlans["f:1"], token, __schemaColumns_compiled_f_0, sourceRuntimeSettingsBySourceContextId["f:1"], logger, OnDataSourceProgress) { WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["f:1"].Identity) }, global::Musoq.Schema.SourceArguments.Empty);
                    var cte0CurrentFrontier_fRows = __musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Evaluator.Tests.BinaryOrTextualEvaluatorTestBase.BinaryEntity>(cte0CurrentFrontier_fRowsSource.Chunks, __musoqProgressContext, "f:1") : cte0CurrentFrontier_fRowsSource.Chunks;
                    foreach (var fChunk in cte0CurrentFrontier_fRows)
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
                                    if (cte0.Count + cte0CurrentFrontier.Count >= 10000000)
                                    {
                                        throw new global::Musoq.Runtime.Exceptions.RecursiveCteLimitExceededException("offs", global::Musoq.Abstractions.Diagnostics.DiagnosticCode.MQ7008_RecursiveCteRowLimitExceeded, 10000000);
                                    }

                                    cte0CurrentFrontier.Add(new Cte0Row0(f.Content, 0, 0));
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
                                    if (cte0.Count + cte0CurrentFrontier.Count >= 10000000)
                                    {
                                        throw new global::Musoq.Runtime.Exceptions.RecursiveCteLimitExceededException("offs", global::Musoq.Abstractions.Diagnostics.DiagnosticCode.MQ7008_RecursiveCteRowLimitExceeded, 10000000);
                                    }

                                    cte0CurrentFrontier.Add(new Cte0Row0(f.Content, 0, 0));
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
                            if (cte0.Count + cte0CurrentFrontier.Count >= 10000000)
                            {
                                throw new global::Musoq.Runtime.Exceptions.RecursiveCteLimitExceededException("offs", global::Musoq.Abstractions.Diagnostics.DiagnosticCode.MQ7008_RecursiveCteRowLimitExceeded, 10000000);
                            }

                            cte0CurrentFrontier.Add(new Cte0Row0(f.Content, 0, 0));
                        }
                    }

                    cte0.AddRange(cte0CurrentFrontier);
                    while (cte0CurrentFrontier.Count > 0)
                    {
                        if ((__cte0Iteration & 63) == 0)
                        {
                            token.ThrowIfCancellationRequested();
                        }

                        if (__cte0Iteration >= 1000)
                        {
                            throw new global::Musoq.Runtime.Exceptions.RecursiveCteLimitExceededException("offs", global::Musoq.Abstractions.Diagnostics.DiagnosticCode.MQ7007_RecursiveCteIterationLimitExceeded, 1000);
                        }

                        __cte0Iteration++;
                        cte0NextFrontier.Clear();
                        for (int cte0CurrentFrontierIndex = 0; cte0CurrentFrontierIndex < cte0CurrentFrontier.Count; ++cte0CurrentFrontierIndex)
                        {
                            if (cte0CurrentFrontierIndex != 0 && (cte0CurrentFrontierIndex & 1023) == 0)
                            {
                                token.ThrowIfCancellationRequested();
                            }

                            Cte0Row0 o = (Cte0Row0)cte0CurrentFrontier[cte0CurrentFrontierIndex];
                            var __compiled5LibraryBase0 = new Musoq.Plugins.LibraryBase();
                            if ((!(Operators.SqlCompare<int, int?>((o.Off + o.Used), (int?)__compiled5LibraryBase0.Length<byte>(o.Bytes), (int __sqlLeft, int? __sqlRight) => (__sqlLeft < __sqlRight)) == true)))
                            {
                                continue;
                            }

                            var _interpreter_SampleBatch = new Musoq.Generated.Interpreters.SampleBatch();
                            var cte0NextFrontier_pRows = _interpreter_SampleBatch.PartialInterpret(__ByteBuffer_CF7FBB2C5E625F0B(o.Bytes, (o.Off + o.Used), (int?)((int?)((int?)__compiled5LibraryBase0.Length<byte>(o.Bytes) - o.Off) - o.Used)));
                            if (cte0NextFrontier_pRows != null)
                            {
                                token.ThrowIfCancellationRequested();
                                var p = cte0NextFrontier_pRows;
                                ++__cte0CancellationCounter;
                                if ((__cte0CancellationCounter & 1023) == 0)
                                {
                                    token.ThrowIfCancellationRequested();
                                }

                                if (cte0.Count + cte0NextFrontier.Count >= 10000000)
                                {
                                    throw new global::Musoq.Runtime.Exceptions.RecursiveCteLimitExceededException("offs", global::Musoq.Abstractions.Diagnostics.DiagnosticCode.MQ7008_RecursiveCteRowLimitExceeded, 10000000);
                                }

                                cte0NextFrontier.Add(new Cte0Row0(o.Bytes, (o.Off + o.Used), p.BytesConsumed));
                            }
                        }

                        cte0.AddRange(cte0NextFrontier);
                        var __cte0FrontierSwap = cte0CurrentFrontier;
                        cte0CurrentFrontier = cte0NextFrontier;
                        cte0NextFrontier = __cte0FrontierSwap;
                    }

                    OnPhaseChanged("compiled:cte0", QueryPhase.Where);
                    OnPhaseChanged("compiled:cte0", QueryPhase.Select);
                    _cteRowResults.Slot0 = cte0;
                }
                finally
                {
                    OnPhaseChanged("compiled:cte0", QueryPhase.End);
                }

                OnPhaseChanged("compiled", QueryPhase.From);
                var __storedTable0Rows = _cteRowResults.Slot0;
                for (int __storedTable0Index = 0; __storedTable0Index < __storedTable0Rows.Count; ++__storedTable0Index)
                {
                    if ((__storedTable0Index & 1023) == 0)
                    {
                        token.ThrowIfCancellationRequested();
                    }

                    Cte0Row0 o = __storedTable0Rows[__storedTable0Index];
                    yield return new ResultRow0(o.Off, o.Used);
                }

                OnPhaseChanged("compiled", QueryPhase.Select);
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

        private static byte[] __ByteBuffer_CF7FBB2C5E625F0B(byte[] __bufferArg0, int __bufferArg1, int? __bufferArg2)
        {
            bool __null = __bufferArg0 is null;
            int __offset = 0;
            int __length = __bufferArg0?.Length ?? 0;
            {
                int? __start = (int?)__bufferArg1;
                int? __count = (int?)__bufferArg2;
                if (__null || !__start.HasValue || !__count.HasValue)
                {
                    __null = true;
                    __length = 0;
                }
                else
                {
                    int __s = __start.GetValueOrDefault();
                    int __c = __count.GetValueOrDefault();
                    if (__s < 0 || __c < 0 || __s > __length - __c)
                    {
                        var __original = global::Musoq.Plugins.ByteBufferSnapshot.Copy(__bufferArg0, __offset, __length, __length);
                        _ = global::Musoq.Plugins.ByteBufferSnapshot.Copy(__original, __s, __c, 0);
                    }

                    __offset += __s;
                    __length = __c;
                }
            }

            if (__length == 0)
                __null = true;
            if (__null)
                return null;
            int __available = global::System.Math.Min(__length, 512);
            var __result = __available == 0 ? global::System.Array.Empty<byte>() : global::Musoq.Plugins.ByteBufferSnapshot.Copy(__bufferArg0, __offset, __available, __available);
            return __result;
        }

        private readonly struct Cte0Row0
        {
            public Cte0Row0(byte[] Bytes, int Off, int Used)
            {
                this.Bytes = Bytes;
                this.Off = Off;
                this.Used = Used;
            }

            public byte[] Bytes { get; }
            public int Off { get; }
            public int Used { get; }
        }

        private sealed class CteRowResults
        {
            public List<Cte0Row0> Slot0;
        }

        private sealed class ResultRow0 : Row
        {
            public ResultRow0(int __value0, int __value1)
            {
                Off = __value0;
                Used = __value1;
            }

            public override int Count => 2;
            public int Off { get; private set; }
            public int Used { get; private set; }

            public override void AssignValue<T>(int columnNumber, T value)
            {
                global::Musoq.Runtime.Tables.TypedColumnRead.Discard<T>(columnNumber switch
                {
                    0 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.Off = global::Musoq.Runtime.Tables.TypedColumnRead.Read<int, T>(value)),
                    1 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.Used = global::Musoq.Runtime.Tables.TypedColumnRead.Read<int, T>(value)),
                    _ => throw new ArgumentOutOfRangeException(nameof(columnNumber))});
            }

            public override T GetValue<T>(int columnIndex) => columnIndex switch
            {
                0 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.Off),
                1 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.Used),
                _ => throw new ArgumentOutOfRangeException(nameof(columnIndex))};
            public override bool HasColumn(string name) => name switch
            {
                "Off" => true,
                "Used" => true,
                _ => false
            };
            public override void VisitColumns<TVisitor>(ref TVisitor visitor)
            {
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(0, this.Off, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(1, this.Used, ref visitor);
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
    /// Generated interpreter for binary schema 'SampleBlock'.
    /// </summary>
    [global::System.Text.Json.Serialization.JsonConverter(typeof(global::Musoq.Plugins.JsonPayloadConverterFactory))]
    public sealed class SampleBlock : BytesInterpreterBase<SampleBlock>, IBytesInterpreterStatus<SampleBlock>, IParserCompletionLayoutSource, global::Musoq.Plugins.IJsonPayload
    {
        public byte ValueCount { get; set; }
        public byte[] Values { get; set; }

        private static readonly global::Musoq.Schema.Interpreters.ParserCompletionLayout __musoqCompletionLayout = new(new string[] { "ValueCount", "Values" });
        global::Musoq.Schema.Interpreters.ParserCompletionLayout global::Musoq.Schema.Interpreters.IParserCompletionLayoutSource.CompletionLayout => __musoqCompletionLayout;

        private System.Collections.Generic.IReadOnlySet<string>? __completedFieldNames;
        public bool IsFieldComplete(string name) => __completedFieldNames?.Contains(name) ?? true;
        protected override void AttachPartialFieldNames(SampleBlock value, System.Collections.Generic.IReadOnlySet<string> completedFields)
        {
            value.__completedFieldNames = completedFields;
        }

        public void WriteJson(global::System.Text.Json.Utf8JsonWriter writer, global::System.Text.Json.JsonSerializerOptions? options = null)
        {
            writer.WriteStartObject();
            if (IsFieldComplete("ValueCount"))
            {
                writer.WritePropertyName("ValueCount");
                var fieldValue = this.ValueCount;
                global::Musoq.Plugins.JsonPayloadWriter.Write(writer, in fieldValue, options);
            }

            if (IsFieldComplete("Values"))
            {
                writer.WritePropertyName("Values");
                var fieldValue = this.Values;
                global::Musoq.Plugins.JsonPayloadWriter.Write(writer, in fieldValue, options);
            }

            writer.WriteEndObject();
        }

        public override string SchemaName => "SampleBlock";

        public override SampleBlock InterpretAt(ReadOnlySpan<byte> data, int offset) => ((global::Musoq.Schema.Interpreters.IBytesInterpreterStatus<SampleBlock>)this).ReadAt(data, offset).GetValueOrThrow();
        global::Musoq.Schema.Interpreters.ParseAttempt<SampleBlock> global::Musoq.Schema.Interpreters.IBytesInterpreterStatus<SampleBlock>.ReadAt(ReadOnlySpan<byte> data, int offset)
        {
            SampleBlock? __parsedValue = null;
            try
            {
                if (base.InitializeParsePositionStatus(data, offset)is { } __musoqReadFailure0)
                {
                    return global::Musoq.Schema.Interpreters.ParseAttempt<SampleBlock>.Failed(__parsedValue, __musoqReadFailure0);
                }

                SetCurrentField(null);
                __parsedValue = new SampleBlock();
                RecordParsedValue(__parsedValue);
                SetCurrentField("ValueCount");
                if (base.PrepareByteInputStatus(data, 1)is { } __musoqReadFailure1)
                {
                    return global::Musoq.Schema.Interpreters.ParseAttempt<SampleBlock>.Failed(__parsedValue, __musoqReadFailure1);
                }

                var _field10_ValueCount = base.TakePreparedBytes(data, 1)[0];
                __parsedValue.ValueCount = _field10_ValueCount;
                base.RecordParsedFieldSlot(0);
                SetCurrentField("Values");
                var __musoqReadResult3 = base.ResolveSizeValueStatus<byte>((byte?)(_field10_ValueCount), ParseErrorCode.InvalidSize);
                if (!__musoqReadResult3.Succeeded)
                {
                    return global::Musoq.Schema.Interpreters.ParseAttempt<SampleBlock>.Failed(__parsedValue, __musoqReadResult3.Failure!);
                }

                var __musoqReadSize2 = __musoqReadResult3.Value!;
                if (base.PrepareByteArrayStatus(data, __musoqReadSize2)is { } __musoqReadFailure4)
                {
                    return global::Musoq.Schema.Interpreters.ParseAttempt<SampleBlock>.Failed(__parsedValue, __musoqReadFailure4);
                }

                var _field6_Values = base.ReadPreparedByteArray(data, __musoqReadSize2);
                __parsedValue.Values = _field6_Values;
                base.RecordParsedFieldSlot(1);
                return global::Musoq.Schema.Interpreters.ParseAttempt<SampleBlock>.Success(__parsedValue);
            }
            catch (global::Musoq.Schema.Interpreters.ParseException __parseFailure)
            {
                return global::Musoq.Schema.Interpreters.ParseAttempt<SampleBlock>.Failed(__parsedValue, global::Musoq.Schema.Interpreters.ParseFailure.FromException(__parseFailure));
            }
        }
    }

    /// <summary>
    /// Generated interpreter for binary schema 'SampleBatch'.
    /// </summary>
    [global::System.Text.Json.Serialization.JsonConverter(typeof(global::Musoq.Plugins.JsonPayloadConverterFactory))]
    public sealed class SampleBatch : BytesInterpreterBase<SampleBatch>, IBytesInterpreterStatus<SampleBatch>, IParserCompletionLayoutSource, global::Musoq.Plugins.IJsonPayload
    {
        public SampleBlock[] Blocks { get; set; }

        private static readonly global::Musoq.Schema.Interpreters.ParserCompletionLayout __musoqCompletionLayout = new(new string[] { "Blocks" });
        global::Musoq.Schema.Interpreters.ParserCompletionLayout global::Musoq.Schema.Interpreters.IParserCompletionLayoutSource.CompletionLayout => __musoqCompletionLayout;

        private System.Collections.Generic.IReadOnlySet<string>? __completedFieldNames;
        public bool IsFieldComplete(string name) => __completedFieldNames?.Contains(name) ?? true;
        protected override void AttachPartialFieldNames(SampleBatch value, System.Collections.Generic.IReadOnlySet<string> completedFields)
        {
            value.__completedFieldNames = completedFields;
        }

        public void WriteJson(global::System.Text.Json.Utf8JsonWriter writer, global::System.Text.Json.JsonSerializerOptions? options = null)
        {
            writer.WriteStartObject();
            if (IsFieldComplete("Blocks"))
            {
                writer.WritePropertyName("Blocks");
                var fieldValue = this.Blocks;
                global::Musoq.Plugins.JsonPayloadWriter.Write(writer, in fieldValue, options);
            }

            writer.WriteEndObject();
        }

        public override string SchemaName => "SampleBatch";

        public override SampleBatch InterpretAt(ReadOnlySpan<byte> data, int offset) => ((global::Musoq.Schema.Interpreters.IBytesInterpreterStatus<SampleBatch>)this).ReadAt(data, offset).GetValueOrThrow();
        global::Musoq.Schema.Interpreters.ParseAttempt<SampleBatch> global::Musoq.Schema.Interpreters.IBytesInterpreterStatus<SampleBatch>.ReadAt(ReadOnlySpan<byte> data, int offset)
        {
            SampleBatch? __parsedValue = null;
            try
            {
                if (base.InitializeParsePositionStatus(data, offset)is { } __musoqReadFailure0)
                {
                    return global::Musoq.Schema.Interpreters.ParseAttempt<SampleBatch>.Failed(__parsedValue, __musoqReadFailure0);
                }

                SetCurrentField(null);
                __parsedValue = new SampleBatch();
                RecordParsedValue(__parsedValue);
                SetCurrentField("Blocks");
                var __field6_Blocks_count = 2;
                var __field6_Blocks_list = __field6_Blocks_count == 0 ? null : new System.Collections.Generic.List<SampleBlock>();
                for (int __field6_Blocks_i = 0; __field6_Blocks_i < __field6_Blocks_count; __field6_Blocks_i++)
                {
                    var ___field6_Blocks_elem_interpreter = new SampleBlock();
                    var __musoqReadResult1 = base.InterpretNestedStatus(___field6_Blocks_elem_interpreter, data, "Blocks");
                    if (!__musoqReadResult1.Succeeded)
                    {
                        return global::Musoq.Schema.Interpreters.ParseAttempt<SampleBatch>.Failed(__parsedValue, __musoqReadResult1.Failure!);
                    }

                    var __field6_Blocks_elem = __musoqReadResult1.Value!;
                    __field6_Blocks_list!.Add(__field6_Blocks_elem);
                }

                var _field6_Blocks = __field6_Blocks_list?.ToArray() ?? System.Array.Empty<SampleBlock>();
                __parsedValue.Blocks = _field6_Blocks;
                base.RecordParsedFieldSlot(0);
                return global::Musoq.Schema.Interpreters.ParseAttempt<SampleBatch>.Success(__parsedValue);
            }
            catch (global::Musoq.Schema.Interpreters.ParseException __parseFailure)
            {
                return global::Musoq.Schema.Interpreters.ParseAttempt<SampleBatch>.Failed(__parsedValue, global::Musoq.Schema.Interpreters.ParseFailure.FromException(__parseFailure));
            }
        }
    }
}
