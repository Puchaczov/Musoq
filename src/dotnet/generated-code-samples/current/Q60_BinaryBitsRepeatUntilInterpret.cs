// === Parsed Query ===
/*
binary BitsRepeatPacket {
                Flags: bits[1] repeat until Flags = 0
            };
            select
                f.Value as FlagValue
            from #test.files() file
            cross apply Interpret<BitsRepeatPacket>(file.Content) p
            cross apply p.Flags f
*/

// === Logical Plan ===
/*
MultiStatement
  Project [file.Content as file.Content, p.Flags as p.Flags]
    Apply [Cross]
      SchemaScan [#test.files() as file]
      InterpretSource [#BitsRepeatPacket(file.Content) as p]
  Project [filep.file.Content as file.Content, filep.p.Flags as p.Flags, f.Value as f.Value]
    Apply [Cross]
      CteRef [filep as filep]
      PropertySource [filep.p.Flags as f] [apply: Cross] [type: Byte[]]
  Project [f.Value as FlagValue]
    CteRef [filepf as filepf]
*/

// === Physical Plan ===
/*
PhysicalMultiStatement
  PhysicalProject [p.Flags as p.Flags]
    PhysicalNestedLoopApply [Cross]
      PhysicalSchemaScan [#test.files() as file]
      PhysicalInterpretSource [#BitsRepeatPacket(file.Content) as p]
  PhysicalProject [f.Value as f.Value]
    PhysicalNestedLoopApply [Cross]
      PhysicalCteRef [filep as filep]
      PhysicalPropertySource [filep.p.Flags as f] [apply: Cross] [type: Byte[]]
  PhysicalProject [f.Value as FlagValue]
    PhysicalCteRef [filepf as filepf]
*/

// === Execution Plan ===
/*
ExecutionPlan [compiled]
  Shapes
    SourceEntity [file: BinaryEntity]
      Content: byte[] <- property Content
    SourceEntity [p: object]
      Flags: byte[] <- property Flags
    Generated [Statement0Row0]
      p.Flags: byte[] <- field p_Flags
    TableRow [filep]
      p.Flags: byte[] <- field p_Flags
    SourceEntity [f: byte]
      Value: byte <- direct scalar value
    Generated [ResultRow0]
      FlagValue: byte <- field FlagValue

  Body
    PhaseBoundary [Begin]
    PhaseBoundary [From]
    SourceScan [file: BinaryEntity] -> statement0_fileRows
    CreateTable [statement0: Statement0Row0]
    ChunkedForEach [file in statement0_fileRows]
      InterpretSource [BitsRepeatPacket.Interpret(file.Content) -> statement0_pRows]
      ScalarForEach [p in statement0_pRows]
        AppendRow [statement0 <- Statement0Row0(p.Flags: p.Flags)]
    StoreTable [statement0 -> _cteRowResults.Slot0: List<Statement0Row0>]
    PhaseBoundary [Select]
    PhaseBoundary [Begin:cte1]
    CreateShapeRows [result: ResultRow0 from ResultRow0]
    ForEach [filep in _cteRowResults.Slot0]
      EnumerableSource [filep.p.Flags -> fRows]
      ForEach [f in fRows]
        AppendShape [result <- ResultRow0(FlagValue: f.Value)]
    PhaseBoundary [End:cte1]
    ReturnRows [result: ResultRow0 <- ResultRow0]
*/

// === Generated C# ===

// === SyntaxTree:  ===
namespace GeneratedSample_Q60_BinaryBitsRepeatUntilInterpret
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
        private static readonly Column[] __columns_compiled_result_2 = new Column[]
        {
            new Column("FlagValue", typeof(byte), 0)
        };
        private static readonly Column[] __columns_compiled_statement0_1 = new Column[]
        {
            new Column("p.Flags", typeof(byte[]), 0)
        };
        private static readonly IReadOnlyCollection<ISchemaColumn> __schemaColumns_compiled_file_0 = Array.AsReadOnly(new ISchemaColumn[] { new Column("Content", typeof(byte[]), 0) });
        public ILogger Logger { get; set; }
        public IReadOnlyList<ScriptParameterContract> ParameterContracts { get; } = Array.Empty<ScriptParameterContract>();
        public IReadOnlyList<ScriptParameterDefinition> ParameterDefinitions { get; } = Array.Empty<ScriptParameterDefinition>();
        public ISchemaProvider Provider { get; set; }
        public ResultColumns ResultColumns { get; } = new ResultColumns(__columns_compiled_result_2);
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
                OnPhaseChanged("compiled", QueryPhase.From);
                _cteRowResults.Slot0 = BuildCte0(provider, sourceRuntimeSettingsBySourceContextId, sourceExecutionPlans, logger, token, __musoqProgressContext, OnDataSourceProgress, OnQueryProgress, OnPhaseChanged, _cteRowResults);
                OnPhaseChanged("compiled", QueryPhase.Select);
                OnPhaseChanged("compiled:cte1", QueryPhase.Begin);
                try
                {
                    var __storedTable0Rows = _cteRowResults.Slot0;
                    for (int __storedTable0Index = 0; __storedTable0Index < __storedTable0Rows.Count; ++__storedTable0Index)
                    {
                        if ((__storedTable0Index & 1023) == 0)
                        {
                            token.ThrowIfCancellationRequested();
                        }

                        Statement0Row0 filep = __storedTable0Rows[__storedTable0Index];
                        var fRows = (IEnumerable<byte>)filep.p_Flags ?? Array.Empty<byte>();
                        var fIndexRows = fRows;
                        if (fIndexRows is byte[] fIndexArray)
                            for (int fIndex = 0, fIndexCount = fIndexArray.Length; fIndex < fIndexCount; ++fIndex)
                            {
                                if ((fIndex & 1023) == 0)
                                {
                                    token.ThrowIfCancellationRequested();
                                }

                                byte f = fIndexArray[fIndex];
                                yield return new ResultRow0(f);
                            }
                        else if (fIndexRows is List<byte> fIndexConcreteList)
                            for (int fIndex = 0, fIndexCount = fIndexConcreteList.Count; fIndex < fIndexCount; ++fIndex)
                            {
                                if ((fIndex & 1023) == 0)
                                {
                                    token.ThrowIfCancellationRequested();
                                }

                                byte f = fIndexConcreteList[fIndex];
                                yield return new ResultRow0(f);
                            }
                        else
                        {
                            int fIndex = 0;
                            foreach (var f in fIndexRows)
                            {
                                token.ThrowIfCancellationRequested();
                                yield return new ResultRow0(f);
                                ++fIndex;
                            }
                        }
                    }
                }
                finally
                {
                    OnPhaseChanged("compiled:cte1", QueryPhase.End);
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

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        private static List<Statement0Row0> BuildCte0(Musoq.Schema.ISchemaProvider provider, IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> sourceRuntimeSettingsBySourceContextId, IReadOnlyDictionary<string, SourceExecutionPlan> sourceExecutionPlans, Microsoft.Extensions.Logging.ILogger logger, CancellationToken token, QueryRunContext? __musoqProgressContext, Musoq.Schema.DataSourceEventHandler OnDataSourceProgress, Musoq.Runtime.QueryProgressEventHandler OnQueryProgress, Action<string, QueryPhase> OnPhaseChanged, CteRowResults _cteRowResults)
        {
            var __statement0_fileSchema = provider.GetSchema("#test");
            var statement0_fileRowsSource = SourceInvocation<Musoq.Evaluator.Tests.BinaryOrTextualEvaluatorTestBase.BinaryEntity>.Open(__statement0_fileSchema, "files", new SourceExecutionContext("file:1", sourceExecutionPlans["file:1"], token, __schemaColumns_compiled_file_0, sourceRuntimeSettingsBySourceContextId["file:1"], logger, OnDataSourceProgress) { WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["file:1"].Identity) }, global::Musoq.Schema.SourceArguments.Empty);
            var statement0_fileRows = __musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Evaluator.Tests.BinaryOrTextualEvaluatorTestBase.BinaryEntity>(statement0_fileRowsSource.Chunks, __musoqProgressContext, "file:1") : statement0_fileRowsSource.Chunks;
            var statement0 = new List<Statement0Row0>();
            foreach (var fileChunk in statement0_fileRows)
            {
                if (fileChunk is global::Musoq.Schema.DataSources.RowChunk<Musoq.Evaluator.Tests.BinaryOrTextualEvaluatorTestBase.BinaryEntity> fileChunkView)
                {
                    if (fileChunkView.Source is Musoq.Evaluator.Tests.BinaryOrTextualEvaluatorTestBase.BinaryEntity[] fileChunkViewArray)
                    {
                        int fileChunkViewOffset = fileChunkView.Offset;
                        for (int fileIndex = 0, fileIndexCount = fileChunkView.Count; fileIndex < fileIndexCount; ++fileIndex)
                        {
                            if ((fileIndex & 1023) == 0)
                            {
                                token.ThrowIfCancellationRequested();
                            }

                            var file = fileChunkViewArray[fileChunkViewOffset + fileIndex];
                            var _interpreter_BitsRepeatPacket = new Musoq.Generated.Interpreters.BitsRepeatPacket();
                            var statement0_pRows = _interpreter_BitsRepeatPacket.Interpret(file.Content);
                            if (statement0_pRows != null)
                            {
                                token.ThrowIfCancellationRequested();
                                var p = statement0_pRows;
                                statement0.Add(new Statement0Row0(p.Flags));
                            }
                        }

                        continue;
                    }

                    if (fileChunkView.Source is List<Musoq.Evaluator.Tests.BinaryOrTextualEvaluatorTestBase.BinaryEntity> fileChunkViewList)
                    {
                        int fileChunkViewOffset = fileChunkView.Offset;
                        for (int fileIndex = 0, fileIndexCount = fileChunkView.Count; fileIndex < fileIndexCount; ++fileIndex)
                        {
                            if ((fileIndex & 1023) == 0)
                            {
                                token.ThrowIfCancellationRequested();
                            }

                            var file = fileChunkViewList[fileChunkViewOffset + fileIndex];
                            var _interpreter_BitsRepeatPacket = new Musoq.Generated.Interpreters.BitsRepeatPacket();
                            var statement0_pRows = _interpreter_BitsRepeatPacket.Interpret(file.Content);
                            if (statement0_pRows != null)
                            {
                                token.ThrowIfCancellationRequested();
                                var p = statement0_pRows;
                                statement0.Add(new Statement0Row0(p.Flags));
                            }
                        }

                        continue;
                    }
                }

                for (int fileIndex = 0, fileIndexCount = fileChunk.Count; fileIndex < fileIndexCount; ++fileIndex)
                {
                    if ((fileIndex & 1023) == 0)
                    {
                        token.ThrowIfCancellationRequested();
                    }

                    var file = fileChunk[fileIndex];
                    var _interpreter_BitsRepeatPacket = new Musoq.Generated.Interpreters.BitsRepeatPacket();
                    var statement0_pRows = _interpreter_BitsRepeatPacket.Interpret(file.Content);
                    if (statement0_pRows != null)
                    {
                        token.ThrowIfCancellationRequested();
                        var p = statement0_pRows;
                        statement0.Add(new Statement0Row0(p.Flags));
                    }
                }
            }

            return statement0;
        }

        private sealed class CteRowResults
        {
            public List<Statement0Row0> Slot0;
        }

        private sealed class ResultRow0 : Row
        {
            public ResultRow0(byte __value0)
            {
                FlagValue = __value0;
            }

            public override int Count => 1;
            public byte FlagValue { get; private set; }

            public override void AssignValue<T>(int columnNumber, T value)
            {
                global::Musoq.Runtime.Tables.TypedColumnRead.Discard<T>(columnNumber switch
                {
                    0 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, byte>(this.FlagValue = global::Musoq.Runtime.Tables.TypedColumnRead.Read<byte, T>(value)),
                    _ => throw new ArgumentOutOfRangeException(nameof(columnNumber))});
            }

            public override T GetValue<T>(int columnIndex) => columnIndex switch
            {
                0 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, byte>(this.FlagValue),
                _ => throw new ArgumentOutOfRangeException(nameof(columnIndex))};
            public override bool HasColumn(string name) => name switch
            {
                "FlagValue" => true,
                _ => false
            };
            public override void VisitColumns<TVisitor>(ref TVisitor visitor)
            {
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(0, this.FlagValue, ref visitor);
            }
        }

        private sealed class Statement0Row0
        {
            public Statement0Row0(byte[] __value0)
            {
                p_Flags = __value0;
            }

            public byte[] p_Flags { get; }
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
    /// Generated interpreter for binary schema 'BitsRepeatPacket'.
    /// </summary>
    [global::System.Text.Json.Serialization.JsonConverter(typeof(global::Musoq.Plugins.JsonPayloadConverterFactory))]
    public sealed class BitsRepeatPacket : BytesInterpreterBase<BitsRepeatPacket>, IBytesInterpreterStatus<BitsRepeatPacket>, IParserCompletionLayoutSource, global::Musoq.Plugins.IJsonPayload
    {
        public byte[] Flags { get; set; }

        private static readonly global::Musoq.Schema.Interpreters.ParserCompletionLayout __musoqCompletionLayout = new(new string[] { "Flags" });
        global::Musoq.Schema.Interpreters.ParserCompletionLayout global::Musoq.Schema.Interpreters.IParserCompletionLayoutSource.CompletionLayout => __musoqCompletionLayout;

        private System.Collections.Generic.IReadOnlySet<string>? __completedFieldNames;
        public bool IsFieldComplete(string name) => __completedFieldNames?.Contains(name) ?? true;
        protected override void AttachPartialFieldNames(BitsRepeatPacket value, System.Collections.Generic.IReadOnlySet<string> completedFields)
        {
            value.__completedFieldNames = completedFields;
        }

        public void WriteJson(global::System.Text.Json.Utf8JsonWriter writer, global::System.Text.Json.JsonSerializerOptions? options = null)
        {
            writer.WriteStartObject();
            if (IsFieldComplete("Flags"))
            {
                writer.WritePropertyName("Flags");
                var fieldValue = this.Flags;
                global::Musoq.Plugins.JsonPayloadWriter.Write(writer, in fieldValue, options);
            }

            writer.WriteEndObject();
        }

        public override string SchemaName => "BitsRepeatPacket";

        public override BitsRepeatPacket InterpretAt(ReadOnlySpan<byte> data, int offset) => ((global::Musoq.Schema.Interpreters.IBytesInterpreterStatus<BitsRepeatPacket>)this).ReadAt(data, offset).GetValueOrThrow();
        global::Musoq.Schema.Interpreters.ParseAttempt<BitsRepeatPacket> global::Musoq.Schema.Interpreters.IBytesInterpreterStatus<BitsRepeatPacket>.ReadAt(ReadOnlySpan<byte> data, int offset)
        {
            BitsRepeatPacket? __parsedValue = null;
            try
            {
                if (base.InitializeParsePositionStatus(data, offset)is { } __musoqReadFailure0)
                {
                    return global::Musoq.Schema.Interpreters.ParseAttempt<BitsRepeatPacket>.Failed(__parsedValue, __musoqReadFailure0);
                }

                SetCurrentField(null);
                __parsedValue = new BitsRepeatPacket();
                RecordParsedValue(__parsedValue);
                SetCurrentField("Flags");
                var __field5_Flags_list = new System.Collections.Generic.List<byte>();
                byte __field5_Flags_lastElem;
                var __field5_Flags_iteration = 0;
                do
                {
                    if (base.CheckRepeatIterationStatus("Flags", __field5_Flags_iteration++, 10000)is { } __musoqReadFailure1)
                    {
                        return global::Musoq.Schema.Interpreters.ParseAttempt<BitsRepeatPacket>.Failed(__parsedValue, __musoqReadFailure1);
                    }

                    if (base.PrepareBitsStatus(data, 1)is { } __musoqReadFailure2)
                    {
                        return global::Musoq.Schema.Interpreters.ParseAttempt<BitsRepeatPacket>.Failed(__parsedValue, __musoqReadFailure2);
                    }

                    var __field5_Flags_lastElem_value = (byte)ReadBits(data, 1);
                    __field5_Flags_lastElem = __field5_Flags_lastElem_value;
                    __field5_Flags_list.Add(__field5_Flags_lastElem);
                }
                while (((__field5_Flags_lastElem == 0)) != true);
                var _field5_Flags = __field5_Flags_list.ToArray();
                __parsedValue.Flags = _field5_Flags;
                base.RecordParsedFieldSlot(0);
                return global::Musoq.Schema.Interpreters.ParseAttempt<BitsRepeatPacket>.Success(__parsedValue);
            }
            catch (global::Musoq.Schema.Interpreters.ParseException __parseFailure)
            {
                return global::Musoq.Schema.Interpreters.ParseAttempt<BitsRepeatPacket>.Failed(__parsedValue, global::Musoq.Schema.Interpreters.ParseFailure.FromException(__parseFailure));
            }
        }
    }
}
