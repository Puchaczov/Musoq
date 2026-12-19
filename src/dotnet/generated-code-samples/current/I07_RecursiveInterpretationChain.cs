// === Parsed Query ===
/*
binary SampleWindow { Bytes: byte[4] } binary SampleAdvance { Used: int le } with recursive offs (Bytes, Off, Used) as (select f.Content, 0, 0 from #test.files() f union all select o.Bytes, o.Off + o.Used, p.Used from offs o cross apply InterpretAt<SampleWindow>(o.Bytes, o.Off + o.Used) h cross apply Interpret<SampleAdvance>(h.Bytes) p where o.Off + o.Used < Length(o.Bytes)) select o.Off, o.Used from offs o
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
          Project [o.Bytes as o.Bytes, o.Off as o.Off, o.Used as o.Used, h.Bytes as h.Bytes]
            Apply [Cross]
              CteRef [offs as o]
              InterpretSource [#SampleWindow(o.Bytes, (o.Off + o.Used)) as h]
          Project [oh.o.Bytes as o.Bytes, oh.o.Off as o.Off, oh.o.Used as o.Used, oh.h.Bytes as h.Bytes, p.Used as p.Used]
            Apply [Cross]
              CteRef [oh as oh]
              InterpretSource [#SampleAdvance(oh.h.Bytes) as p]
          Project [o.Bytes as Bytes, (o.Off + o.Used) as o.Off + o.Used, p.Used as Used]
            Filter [((o.Off + o.Used) < Length(o.Bytes))]
              CteRef [ohp as ohp]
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
          PhysicalProject [o.Bytes as Bytes, (o.Off + o.Used) as o.Off + o.Used, p.Used as Used]
            PhysicalFilter [((o.Off + o.Used) < Length(o.Bytes))]
              PhysicalNestedLoopApply [Cross]
                PhysicalNestedLoopApply [Cross] [guards: PreApplyRight: ((o.Off + o.Used) < Length(o.Bytes))]
                  PhysicalCteRef [offs as o]
                  PhysicalInterpretSource [#SampleWindow(o.Bytes, (o.Off + o.Used)) as h] [fresh binary result]
                PhysicalInterpretSource [#SampleAdvance(h.Bytes) as p] [fresh binary result]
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
    SourceEntity [h: object]
      Bytes: byte[] <- property Bytes
    SourceEntity [p: object]
      Used: int <- property Used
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
          InterpretSource [SampleWindow.InterpretAt(o.Bytes, (o.Off + o.Used)) -> cte0NextFrontier_hRows]
          ScalarForEach [h in cte0NextFrontier_hRows]
            InterpretSource [SampleAdvance.Interpret(h.Bytes) -> cte0NextFrontier_pRows]
            ScalarForEach [p in cte0NextFrontier_pRows]
              RecursiveAppend [cte0NextFrontier <- Cte0Row0(Bytes: o.Bytes, Off: (o.Off + o.Used), Used: p.Used); identity none; guard cte0.Count + cte0NextFrontier.Count < 10000000]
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
namespace GeneratedSample_I07_RecursiveInterpretationChain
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

                            var _interpreter_SampleWindow = new Musoq.Generated.Interpreters.SampleWindow();
                            var cte0NextFrontier_hRows = _interpreter_SampleWindow.__MusoqReadFresh(o.Bytes, (o.Off + o.Used));
                            if (cte0NextFrontier_hRows != null)
                            {
                                token.ThrowIfCancellationRequested();
                                var h = cte0NextFrontier_hRows;
                                var _interpreter_SampleAdvance = new Musoq.Generated.Interpreters.SampleAdvance();
                                var cte0NextFrontier_pRows = _interpreter_SampleAdvance.__MusoqReadFresh(h.Bytes);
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

                                    cte0NextFrontier.Add(new Cte0Row0(o.Bytes, (o.Off + o.Used), p.Used));
                                }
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
    /// Generated interpreter for binary schema 'SampleWindow'.
    /// </summary>
    [global::System.Text.Json.Serialization.JsonConverter(typeof(global::Musoq.Plugins.JsonPayloadConverterFactory))]
    public sealed class SampleWindow : BytesInterpreterBase<SampleWindow>, IBytesInterpreterStatus<SampleWindow>, IParserCompletionLayoutSource, global::Musoq.Plugins.IJsonPayload
    {
        public byte[] Bytes { get; set; }

        private static readonly global::Musoq.Schema.Interpreters.ParserCompletionLayout __musoqCompletionLayout = new(new string[] { "Bytes" });
        global::Musoq.Schema.Interpreters.ParserCompletionLayout global::Musoq.Schema.Interpreters.IParserCompletionLayoutSource.CompletionLayout => __musoqCompletionLayout;

        private System.Collections.Generic.IReadOnlySet<string>? __completedFieldNames;
        public bool IsFieldComplete(string name) => __completedFieldNames?.Contains(name) ?? true;
        protected override void AttachPartialFieldNames(SampleWindow value, System.Collections.Generic.IReadOnlySet<string> completedFields)
        {
            value.__completedFieldNames = completedFields;
        }

        public void WriteJson(global::System.Text.Json.Utf8JsonWriter writer, global::System.Text.Json.JsonSerializerOptions? options = null)
        {
            writer.WriteStartObject();
            if (IsFieldComplete("Bytes"))
            {
                writer.WritePropertyName("Bytes");
                var fieldValue = this.Bytes;
                global::Musoq.Plugins.JsonPayloadWriter.Write(writer, in fieldValue, options);
            }

            writer.WriteEndObject();
        }

        public override string SchemaName => "SampleWindow";

        public override SampleWindow InterpretAt(ReadOnlySpan<byte> data, int offset) => ((global::Musoq.Schema.Interpreters.IBytesInterpreterStatus<SampleWindow>)this).ReadAt(data, offset).GetValueOrThrow();
        global::Musoq.Schema.Interpreters.ParseAttempt<SampleWindow> global::Musoq.Schema.Interpreters.IBytesInterpreterStatus<SampleWindow>.ReadAt(ReadOnlySpan<byte> data, int offset) => __MusoqReadCore(data, offset, null);
        internal SampleWindow __MusoqReadFresh(ReadOnlySpan<byte> data, int offset = 0)
        {
            var value = __MusoqReadCore(data, offset, (SampleWindow)this).GetValueOrThrow();
            ParsePosition = 0;
            BitOffset = 0;
            SetCurrentField(null);
            return value;
        }

        private global::Musoq.Schema.Interpreters.ParseAttempt<SampleWindow> __MusoqReadCore(ReadOnlySpan<byte> data, int offset, SampleWindow? __destination)
        {
            SampleWindow? __parsedValue = null;
            try
            {
                if (base.InitializeParsePositionStatus(data, offset)is { } __musoqReadFailure0)
                {
                    return global::Musoq.Schema.Interpreters.ParseAttempt<SampleWindow>.Failed(__parsedValue, __musoqReadFailure0);
                }

                SetCurrentField(null);
                __parsedValue = __destination ?? new SampleWindow();
                RecordParsedValue(__parsedValue);
                SetCurrentField("Bytes");
                var __musoqReadSize1 = 4;
                if (base.PrepareByteArrayStatus(data, __musoqReadSize1)is { } __musoqReadFailure2)
                {
                    return global::Musoq.Schema.Interpreters.ParseAttempt<SampleWindow>.Failed(__parsedValue, __musoqReadFailure2);
                }

                var _field5_Bytes = base.ReadPreparedByteArray(data, __musoqReadSize1);
                __parsedValue.Bytes = _field5_Bytes;
                base.RecordParsedFieldSlot(0);
                return global::Musoq.Schema.Interpreters.ParseAttempt<SampleWindow>.Success(__parsedValue);
            }
            catch (global::Musoq.Schema.Interpreters.ParseException __parseFailure)
            {
                return global::Musoq.Schema.Interpreters.ParseAttempt<SampleWindow>.Failed(__parsedValue, global::Musoq.Schema.Interpreters.ParseFailure.FromException(__parseFailure));
            }
        }
    }

    /// <summary>
    /// Generated interpreter for binary schema 'SampleAdvance'.
    /// </summary>
    [global::System.Text.Json.Serialization.JsonConverter(typeof(global::Musoq.Plugins.JsonPayloadConverterFactory))]
    public sealed class SampleAdvance : BytesInterpreterBase<SampleAdvance>, IBytesInterpreterStatus<SampleAdvance>, IParserCompletionLayoutSource, global::Musoq.Plugins.IJsonPayload
    {
        public int Used { get; set; }

        private static readonly global::Musoq.Schema.Interpreters.ParserCompletionLayout __musoqCompletionLayout = new(new string[] { "Used" });
        global::Musoq.Schema.Interpreters.ParserCompletionLayout global::Musoq.Schema.Interpreters.IParserCompletionLayoutSource.CompletionLayout => __musoqCompletionLayout;

        private System.Collections.Generic.IReadOnlySet<string>? __completedFieldNames;
        public bool IsFieldComplete(string name) => __completedFieldNames?.Contains(name) ?? true;
        protected override void AttachPartialFieldNames(SampleAdvance value, System.Collections.Generic.IReadOnlySet<string> completedFields)
        {
            value.__completedFieldNames = completedFields;
        }

        public void WriteJson(global::System.Text.Json.Utf8JsonWriter writer, global::System.Text.Json.JsonSerializerOptions? options = null)
        {
            writer.WriteStartObject();
            if (IsFieldComplete("Used"))
            {
                writer.WritePropertyName("Used");
                var fieldValue = this.Used;
                global::Musoq.Plugins.JsonPayloadWriter.Write(writer, in fieldValue, options);
            }

            writer.WriteEndObject();
        }

        public override string SchemaName => "SampleAdvance";

        public override SampleAdvance InterpretAt(ReadOnlySpan<byte> data, int offset) => ((global::Musoq.Schema.Interpreters.IBytesInterpreterStatus<SampleAdvance>)this).ReadAt(data, offset).GetValueOrThrow();
        global::Musoq.Schema.Interpreters.ParseAttempt<SampleAdvance> global::Musoq.Schema.Interpreters.IBytesInterpreterStatus<SampleAdvance>.ReadAt(ReadOnlySpan<byte> data, int offset) => __MusoqReadCore(data, offset, null);
        internal SampleAdvance __MusoqReadFresh(ReadOnlySpan<byte> data, int offset = 0)
        {
            var value = __MusoqReadCore(data, offset, (SampleAdvance)this).GetValueOrThrow();
            ParsePosition = 0;
            BitOffset = 0;
            SetCurrentField(null);
            return value;
        }

        private global::Musoq.Schema.Interpreters.ParseAttempt<SampleAdvance> __MusoqReadCore(ReadOnlySpan<byte> data, int offset, SampleAdvance? __destination)
        {
            SampleAdvance? __parsedValue = null;
            try
            {
                if (base.InitializeParsePositionStatus(data, offset)is { } __musoqReadFailure0)
                {
                    return global::Musoq.Schema.Interpreters.ParseAttempt<SampleAdvance>.Failed(__parsedValue, __musoqReadFailure0);
                }

                SetCurrentField(null);
                __parsedValue = __destination ?? new SampleAdvance();
                RecordParsedValue(__parsedValue);
                SetCurrentField("Used");
                if (base.PrepareByteInputStatus(data, 4)is { } __musoqReadFailure1)
                {
                    return global::Musoq.Schema.Interpreters.ParseAttempt<SampleAdvance>.Failed(__parsedValue, __musoqReadFailure1);
                }

                var _field4_Used = global::System.Buffers.Binary.BinaryPrimitives.ReadInt32LittleEndian(base.TakePreparedBytes(data, 4));
                __parsedValue.Used = _field4_Used;
                base.RecordParsedFieldSlot(0);
                return global::Musoq.Schema.Interpreters.ParseAttempt<SampleAdvance>.Success(__parsedValue);
            }
            catch (global::Musoq.Schema.Interpreters.ParseException __parseFailure)
            {
                return global::Musoq.Schema.Interpreters.ParseAttempt<SampleAdvance>.Failed(__parsedValue, global::Musoq.Schema.Interpreters.ParseFailure.FromException(__parseFailure));
            }
        }
    }
}
