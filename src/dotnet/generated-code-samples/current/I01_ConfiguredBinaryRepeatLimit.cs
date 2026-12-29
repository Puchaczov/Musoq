// === Parsed Query ===
/*
binary Item { X: byte } binary Packet { Records: Item repeat until eof } select Count(r.X) as N from #test.files() f cross apply Interpret<Packet>(f.Content) p cross apply p.Records r
*/

// === Logical Plan ===
/*
MultiStatement
  Project [f.Content as f.Content, p.Records as p.Records]
    Apply [Cross]
      SchemaScan [#test.files() as f]
      InterpretSource [#Packet(f.Content) as p]
  Project [fp.f.Content as f.Content, fp.p.Records as p.Records, r.X as r.X]
    Apply [Cross]
      CteRef [fp as fp]
      PropertySource [fp.p.Records as r] [apply: Cross] [type: Object[]]
  Project [1 as 1, AggRef(fpr.Count(r.X)) as fpr.Count(r.X)]
    Aggregate [keys: 1] [aggs: Count(X)]
      CteRef [fpr as fpr]
  Project [fpr.Count(r.X) as N]
    CteRef [fprScore as fprScore]
*/

// === Physical Plan ===
/*
PhysicalMultiStatement
  PhysicalProject [p.Records as p.Records]
    PhysicalNestedLoopApply [Cross]
      PhysicalSchemaScan [#test.files() as f]
      PhysicalInterpretSource [#Packet(f.Content) as p] [reusable scalar reader] [owned binary batch] [byte fields: Records=Value]
  PhysicalProject [r.X as r.X]
    PhysicalNestedLoopApply [Cross]
      PhysicalCteRef [fp as fp]
      PhysicalPropertySource [fp.p.Records as r] [apply: Cross] [type: Object[]]
  PhysicalProject [AggRef(fpr.Count(r.X)) as fpr.Count(r.X)]
    PhysicalSingleKeyAggregate [key: 1 (Int16)] [aggs: Count(X)]
      PhysicalCteRef [fpr as fpr]
  PhysicalProject [fpr.Count(r.X) as N]
    PhysicalCteRef [fprScore as fprScore]
*/

// === Execution Plan ===
/*
ExecutionPlan [compiled]
  Shapes
    SourceEntity [f: BinaryEntity]
      Content: byte[] <- property Content
    SourceEntity [p: object]
      Records: object[] <- property Records
    Generated [Statement0Row0]
      p.Records: object[] <- field p_Records
    TableRow [fp]
      p.Records: object[] <- field p_Records
    SourceEntity [r: object]
      X: byte <- property X
    Generated [Statement1Row0]
      r.X: byte <- field r_X
    TableRow [fpr]
      r.X: byte <- field r_X
    AggregateGroup [Statement2AggregateGroup; keys: 0; typed aggs: 1]
    Generated [Statement2Row0]
      fpr.Count(r.X): long <- field fpr_Count_r_X_
    TableRow [fprScore]
      fpr.Count(r.X): long <- field fpr_Count_r_X_
    Generated [ResultRow0]
      N: long <- field N

  Body
    PhaseBoundary [Begin]
    PhaseBoundary [From]
    SourceScan [f: BinaryEntity] -> statement0_fRows
    Let [statement0_pRowsReaderBuffer: object = NULL]
    CreateTable [statement0: Statement0Row0]
    ChunkedForEach [f in statement0_fRows]
      InterpretSource [Packet.Interpret(f.Content) -> statement0_pRows]
      Assign [statement0_pRowsReaderBuffer = statement0_pRows]
      ScalarForEach [p in statement0_pRows]
        AppendRow [statement0 <- Statement0Row0(p.Records: p.Records)]
    StoreTable [statement0 -> _cteRowResults.Slot0: List<Statement0Row0>]
    CreateTable [statement1: Statement1Row0]
    ForEach [fp in _cteRowResults.Slot0]
      EnumerableSource [fp.p.Records -> statement1_rRows]
      ChunkedForEach [r in statement1_rRows]
        AppendRow [statement1 <- Statement1Row0(r.X: r.X)]
    StoreTable [statement1 -> _cteRowResults.Slot1: List<Statement1Row0>]
    CreateTable [statement2: Statement2Row0]
    CreateAggregateContext [statement2RootGroup, statement2Group, statement2GroupsToFinalize; typed: Statement2AggregateGroup]
    ForEach [fpr in _cteRowResults.Slot1]
      EnsureAggregateGroup [statement2Group; typed: Statement2AggregateGroup]
      Let [r_X: byte = fpr.r.X]
      TypedAggregateSet [Set(statement2Group.__agg0, r_X)]
    EnsureCapacity [statement2 <- statement2GroupsToFinalize.Count]
    ForEach [statement2FinalGroup in statement2GroupsToFinalize]
      AppendRow [statement2 <- Statement2Row0(fpr.Count(r.X): fpr.Count(r.X))]
    StoreTable [statement2 -> _cteRowResults.Slot2: List<Statement2Row0>]
    BeginResult [result: ResultRow0 from ResultRow0]
    PhaseBoundary [Select]
    ForEach [fprScore in _cteRowResults.Slot2]
      EmitRow [result <- ResultRow0(N: fprScore.fpr.Count(r.X))]
    CompleteResult [result: ResultRow0 <- ResultRow0]
*/

// === Generated C# ===

// === SyntaxTree:  ===
namespace GeneratedSample_I01_ConfiguredBinaryRepeatLimit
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
        private static readonly Column[] __columns_compiled_result_4 = new Column[]
        {
            new Column("N", typeof(long), 0)
        };
        private static readonly Column[] __columns_compiled_statement0_1 = new Column[]
        {
            new Column("p.Records", typeof(Musoq.Generated.Interpreters.Item[]), 0)
        };
        private static readonly Column[] __columns_compiled_statement1_2 = new Column[]
        {
            new Column("r.X", typeof(byte), 0)
        };
        private static readonly Column[] __columns_compiled_statement2_3 = new Column[]
        {
            new Column("fpr.Count(r.X)", typeof(long), 0)
        };
        private static readonly IReadOnlyCollection<ISchemaColumn> __schemaColumns_compiled_f_0 = Array.AsReadOnly(new ISchemaColumn[] { new Column("Content", typeof(byte[]), 0) });
        public ILogger Logger { get; set; }
        public IReadOnlyList<ScriptParameterContract> ParameterContracts { get; } = Array.Empty<ScriptParameterContract>();
        public IReadOnlyList<ScriptParameterDefinition> ParameterDefinitions { get; } = Array.Empty<ScriptParameterDefinition>();
        public ISchemaProvider Provider { get; set; }
        public ResultColumns ResultColumns { get; } = new ResultColumns(__columns_compiled_result_4);
        public IReadOnlyDictionary<string, SourceExecutionPlan> SourceExecutionPlans { get; set; }
        public IReadOnlyDictionary<string, IReadOnlyList<SourceRuntimeSettingDescription>> SourceRuntimeSettingDescriptionsBySourceContextId { get; set; }
        public IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> SourceRuntimeSettingsBySourceContextId { get; set; }
        public TypedParameterSnapshot TypedParameters { get; set; } = TypedParameterSnapshot.Empty;

        public event DataSourceEventHandler DataSourceProgress;
        public event QueryPhaseEventHandler PhaseChanged;
        public event QueryProgressEventHandler QueryProgress;
        public IEnumerable<IReadOnlyRow> Stream(QueryRunContext queryContext)
        {
            return ComputeRows_compiled_0(queryContext);
        }

        private IEnumerable<ResultRow0> ComputeRows_compiled_0(QueryRunContext queryContext)
        {
            return ComputeShapeRows_compiled_0(queryContext);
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
                var _cteRowResults = new CteRowResults();
                ScriptParameterBinder.ValidateNoParameters(queryContext.TypedParameters);
                OnPhaseChanged("compiled", QueryPhase.Begin);
                OnPhaseChanged("compiled", QueryPhase.From);
                _cteRowResults.Slot0 = BuildCte0(provider, sourceRuntimeSettingsBySourceContextId, sourceExecutionPlans, logger, token, __musoqProgressContext, OnDataSourceProgress, OnQueryProgress, OnPhaseChanged, _cteRowResults);
                _cteRowResults.Slot1 = BuildCte1(provider, sourceRuntimeSettingsBySourceContextId, sourceExecutionPlans, logger, token, __musoqProgressContext, OnDataSourceProgress, OnQueryProgress, OnPhaseChanged, _cteRowResults);
                _cteRowResults.Slot2 = BuildCte2(provider, sourceRuntimeSettingsBySourceContextId, sourceExecutionPlans, logger, token, __musoqProgressContext, OnDataSourceProgress, OnQueryProgress, OnPhaseChanged, _cteRowResults);
                OnPhaseChanged("compiled", QueryPhase.Select);
                var __storedTable2Rows = _cteRowResults.Slot2;
                for (int __storedTable2Index = 0; __storedTable2Index < __storedTable2Rows.Count; ++__storedTable2Index)
                {
                    if ((__storedTable2Index & 1023) == 0)
                    {
                        token.ThrowIfCancellationRequested();
                    }

                    Statement2Row0 fprScore = __storedTable2Rows[__storedTable2Index];
                    yield return new ResultRow0(fprScore.fpr_Count_r_X_);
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
        private static List<Statement0Row0> BuildCte0(Musoq.Schema.ISchemaProvider provider, IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> sourceRuntimeSettingsBySourceContextId, IReadOnlyDictionary<string, SourceExecutionPlan> sourceExecutionPlans, Microsoft.Extensions.Logging.ILogger logger, CancellationToken token, QueryRunContext? __musoqProgressContext, Musoq.Schema.DataSourceEventHandler OnDataSourceProgress, Musoq.Runtime.QueryProgressEventHandler OnQueryProgress, Action<string, QueryPhase> OnPhaseChanged, CteRowResults _cteRowResults)
        {
            var __statement0_fSchema = provider.GetSchema("#test");
            var statement0_fRowsSource = SourceInvocation<Musoq.Evaluator.Tests.BinaryOrTextualEvaluatorTestBase.BinaryEntity>.Open(__statement0_fSchema, "files", new SourceExecutionContext("f:1", sourceExecutionPlans["f:1"], token, __schemaColumns_compiled_f_0, sourceRuntimeSettingsBySourceContextId["f:1"], logger, OnDataSourceProgress) { WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["f:1"].Identity) }, global::Musoq.Schema.SourceArguments.Empty);
            var statement0_fRows = __musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Evaluator.Tests.BinaryOrTextualEvaluatorTestBase.BinaryEntity>(statement0_fRowsSource.Chunks, __musoqProgressContext, "f:1") : statement0_fRowsSource.Chunks;
            Musoq.Generated.Interpreters.__MusoqBatchReader0.Packet statement0_pRowsReaderBuffer = null;
            var statement0 = new List<Statement0Row0>();
            foreach (var fChunk in statement0_fRows)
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
                            var _interpreter_Packet = (statement0_pRowsReaderBuffer ?? new Musoq.Generated.Interpreters.__MusoqBatchReader0.Packet());
                            var statement0_pRows = _interpreter_Packet.Interpret(f.Content);
                            statement0_pRowsReaderBuffer = statement0_pRows;
                            if (statement0_pRows != null)
                            {
                                token.ThrowIfCancellationRequested();
                                var p = statement0_pRows;
                                statement0.Add(new Statement0Row0(p.Records));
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
                            var _interpreter_Packet = (statement0_pRowsReaderBuffer ?? new Musoq.Generated.Interpreters.__MusoqBatchReader0.Packet());
                            var statement0_pRows = _interpreter_Packet.Interpret(f.Content);
                            statement0_pRowsReaderBuffer = statement0_pRows;
                            if (statement0_pRows != null)
                            {
                                token.ThrowIfCancellationRequested();
                                var p = statement0_pRows;
                                statement0.Add(new Statement0Row0(p.Records));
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
                    var _interpreter_Packet = (statement0_pRowsReaderBuffer ?? new Musoq.Generated.Interpreters.__MusoqBatchReader0.Packet());
                    var statement0_pRows = _interpreter_Packet.Interpret(f.Content);
                    statement0_pRowsReaderBuffer = statement0_pRows;
                    if (statement0_pRows != null)
                    {
                        token.ThrowIfCancellationRequested();
                        var p = statement0_pRows;
                        statement0.Add(new Statement0Row0(p.Records));
                    }
                }
            }

            return statement0;
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        private static List<Statement1Row0> BuildCte1(Musoq.Schema.ISchemaProvider provider, IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> sourceRuntimeSettingsBySourceContextId, IReadOnlyDictionary<string, SourceExecutionPlan> sourceExecutionPlans, Microsoft.Extensions.Logging.ILogger logger, CancellationToken token, QueryRunContext? __musoqProgressContext, Musoq.Schema.DataSourceEventHandler OnDataSourceProgress, Musoq.Runtime.QueryProgressEventHandler OnQueryProgress, Action<string, QueryPhase> OnPhaseChanged, CteRowResults _cteRowResults)
        {
            var statement1 = new List<Statement1Row0>();
            var __storedTable0Rows = _cteRowResults.Slot0;
            for (int __storedTable0Index = 0; __storedTable0Index < __storedTable0Rows.Count; ++__storedTable0Index)
            {
                if ((__storedTable0Index & 1023) == 0)
                {
                    token.ThrowIfCancellationRequested();
                }

                Statement0Row0 fp = __storedTable0Rows[__storedTable0Index];
                var statement1_rRows = new global::Musoq.Runtime.Helpers.RecordApplyRows<Musoq.Generated.Interpreters.Item>(fp.p_Records);
                foreach (var rChunk in statement1_rRows)
                {
                    for (int rIndex = 0, rIndexCount = rChunk.Count; rIndex < rIndexCount; ++rIndex)
                    {
                        if ((rIndex & 1023) == 0)
                        {
                            token.ThrowIfCancellationRequested();
                        }

                        var r = rChunk[rIndex];
                        statement1.Add(new Statement1Row0(r.X));
                    }
                }
            }

            return statement1;
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        private static List<Statement2Row0> BuildCte2(Musoq.Schema.ISchemaProvider provider, IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> sourceRuntimeSettingsBySourceContextId, IReadOnlyDictionary<string, SourceExecutionPlan> sourceExecutionPlans, Microsoft.Extensions.Logging.ILogger logger, CancellationToken token, QueryRunContext? __musoqProgressContext, Musoq.Schema.DataSourceEventHandler OnDataSourceProgress, Musoq.Runtime.QueryProgressEventHandler OnQueryProgress, Action<string, QueryPhase> OnPhaseChanged, CteRowResults _cteRowResults)
        {
            var statement2 = new List<Statement2Row0>();
            var statement2GroupsToFinalize = new List<Statement2AggregateGroup>();
            Statement2AggregateGroup statement2Group = new Statement2AggregateGroup();
            statement2GroupsToFinalize.Add(statement2Group);
            var __storedTable1Rows = _cteRowResults.Slot1;
            for (int __storedTable1Index = 0; __storedTable1Index < __storedTable1Rows.Count; ++__storedTable1Index)
            {
                if ((__storedTable1Index & 1023) == 0)
                {
                    token.ThrowIfCancellationRequested();
                }

                Statement1Row0 fpr = __storedTable1Rows[__storedTable1Index];
                if (statement2Group == null)
                {
                    statement2Group = new Statement2AggregateGroup();
                    statement2GroupsToFinalize.Add(statement2Group);
                }

                byte r_X = fpr.r_X;
                if (((byte?)r_X).HasValue)
                {
                    statement2Group.__agg0.Count = checked(statement2Group.__agg0.Count + 1L);
                }
            }

            statement2.EnsureCapacity(statement2GroupsToFinalize.Count);
            foreach (var statement2FinalGroup in statement2GroupsToFinalize)
            {
                token.ThrowIfCancellationRequested();
                statement2.Add(new Statement2Row0(statement2FinalGroup.__agg0.Count));
            }

            return statement2;
        }

        private sealed class CteRowResults
        {
            public List<Statement0Row0> Slot0;
            public List<Statement1Row0> Slot1;
            public List<Statement2Row0> Slot2;
        }

        private sealed class ResultRow0 : Row
        {
            public ResultRow0(long __value0)
            {
                N = __value0;
            }

            public override int Count => 1;
            public long N { get; }

            public override T GetValue<T>(int columnIndex) => columnIndex switch
            {
                0 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, long>(this.N),
                _ => throw new ArgumentOutOfRangeException(nameof(columnIndex))};
            public override void VisitColumns<TVisitor>(ref TVisitor visitor)
            {
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(0, this.N, ref visitor);
            }
        }

        private sealed class Statement0Row0
        {
            public Statement0Row0(Musoq.Generated.Interpreters.Item[] __value0)
            {
                p_Records = __value0;
            }

            public Musoq.Generated.Interpreters.Item[] p_Records { get; }
        }

        private sealed class Statement1Row0
        {
            public Statement1Row0(byte __value0)
            {
                r_X = __value0;
            }

            public byte r_X { get; }
        }

        private sealed class Statement2AggregateGroup
        {
            public Musoq.Plugins.CountNullableAggregateKernel<byte>.State __agg0;
            public Statement2AggregateGroup()
            {
                Musoq.Plugins.CountNullableAggregateKernel<byte>.Reset(ref this.__agg0);
            }

            public void MergeFrom(Statement2AggregateGroup source)
            {
                Musoq.Plugins.CountNullableAggregateKernel<byte>.Merge(ref this.__agg0, in source.__agg0);
            }
        }

        private sealed class Statement2Row0
        {
            public Statement2Row0(long __value0)
            {
                fpr_Count_r_X_ = __value0;
            }

            public long fpr_Count_r_X_ { get; }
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
    /// Generated interpreter for binary schema 'Item'.
    /// </summary>
    [global::System.Text.Json.Serialization.JsonConverter(typeof(global::Musoq.Plugins.JsonPayloadConverterFactory))]
    public sealed class Item : BytesInterpreterBase<Item>, IBytesInterpreterStatus<Item>, IParserCompletionLayoutSource, global::Musoq.Plugins.IJsonPayload
    {
        public byte X { get; set; }

        private static readonly global::Musoq.Schema.Interpreters.ParserCompletionLayout __musoqCompletionLayout = new(new string[] { "X" });
        global::Musoq.Schema.Interpreters.ParserCompletionLayout global::Musoq.Schema.Interpreters.IParserCompletionLayoutSource.CompletionLayout => __musoqCompletionLayout;

        private System.Collections.Generic.IReadOnlySet<string>? __completedFieldNames;
        public bool IsFieldComplete(string name) => __completedFieldNames?.Contains(name) ?? true;
        protected override void AttachPartialFieldNames(Item value, System.Collections.Generic.IReadOnlySet<string> completedFields)
        {
            value.__completedFieldNames = completedFields;
        }

        public void WriteJson(global::System.Text.Json.Utf8JsonWriter writer, global::System.Text.Json.JsonSerializerOptions? options = null)
        {
            writer.WriteStartObject();
            if (IsFieldComplete("X"))
            {
                writer.WritePropertyName("X");
                var fieldValue = this.X;
                global::Musoq.Plugins.JsonPayloadWriter.Write(writer, in fieldValue, options);
            }

            writer.WriteEndObject();
        }

        public override string SchemaName => "Item";

        public override Item InterpretAt(ReadOnlySpan<byte> data, int offset) => ((global::Musoq.Schema.Interpreters.IBytesInterpreterStatus<Item>)this).ReadAt(data, offset).GetValueOrThrow();
        global::Musoq.Schema.Interpreters.ParseAttempt<Item> global::Musoq.Schema.Interpreters.IBytesInterpreterStatus<Item>.ReadAt(ReadOnlySpan<byte> data, int offset)
        {
            Item? __parsedValue = null;
            try
            {
                if (base.InitializeParsePositionStatus(data, offset)is { } __musoqReadFailure0)
                {
                    return global::Musoq.Schema.Interpreters.ParseAttempt<Item>.Failed(__parsedValue, __musoqReadFailure0);
                }

                SetCurrentField(null);
                __parsedValue = new Item();
                RecordParsedValue(__parsedValue);
                SetCurrentField("X");
                if (base.PrepareByteInputStatus(data, 1)is { } __musoqReadFailure1)
                {
                    return global::Musoq.Schema.Interpreters.ParseAttempt<Item>.Failed(__parsedValue, __musoqReadFailure1);
                }

                var _field1_X = base.TakePreparedBytes(data, 1)[0];
                __parsedValue.X = _field1_X;
                base.RecordParsedFieldSlot(0);
                return global::Musoq.Schema.Interpreters.ParseAttempt<Item>.Success(__parsedValue);
            }
            catch (global::Musoq.Schema.Interpreters.ParseException __parseFailure)
            {
                return global::Musoq.Schema.Interpreters.ParseAttempt<Item>.Failed(__parsedValue, global::Musoq.Schema.Interpreters.ParseFailure.FromException(__parseFailure));
            }
        }
    }

    /// <summary>
    /// Generated interpreter for binary schema 'Packet'.
    /// </summary>
    [global::System.Text.Json.Serialization.JsonConverter(typeof(global::Musoq.Plugins.JsonPayloadConverterFactory))]
    public sealed class Packet : BytesInterpreterBase<Packet>, IBytesInterpreterStatus<Packet>, IParserCompletionLayoutSource, global::Musoq.Plugins.IJsonPayload
    {
        public Item[] Records { get; set; }

        private static readonly global::Musoq.Schema.Interpreters.ParserCompletionLayout __musoqCompletionLayout = new(new string[] { "Records" });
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
            if (IsFieldComplete("Records"))
            {
                writer.WritePropertyName("Records");
                var fieldValue = this.Records;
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
                SetCurrentField("Records");
                var __field7_Records_list = new System.Collections.Generic.List<Item>();
                Item __field7_Records_lastElem;
                var __field7_Records_iteration = 0;
                while (!IsAtEnd(data))
                {
                    if (base.CheckRepeatIterationStatus("Records", __field7_Records_iteration++, 10000)is { } __musoqReadFailure1)
                    {
                        return global::Musoq.Schema.Interpreters.ParseAttempt<Packet>.Failed(__parsedValue, __musoqReadFailure1);
                    }

                    var __field7_Records_startPos = ParsePosition;
                    var __field7_Records_startBit = BitOffset;
                    var ___field7_Records_lastElem_value_interpreter = new Item();
                    var __musoqReadResult2 = base.InterpretNestedStatus(___field7_Records_lastElem_value_interpreter, data, "Records");
                    if (!__musoqReadResult2.Succeeded)
                    {
                        return global::Musoq.Schema.Interpreters.ParseAttempt<Packet>.Failed(__parsedValue, __musoqReadResult2.Failure!);
                    }

                    var __field7_Records_lastElem_value = __musoqReadResult2.Value!;
                    __field7_Records_lastElem = __field7_Records_lastElem_value;
                    __field7_Records_list.Add(__field7_Records_lastElem);
                    if (base.CheckRepeatProgressStatus("Records", __field7_Records_startPos, __field7_Records_startBit)is { } __musoqReadFailure3)
                    {
                        return global::Musoq.Schema.Interpreters.ParseAttempt<Packet>.Failed(__parsedValue, __musoqReadFailure3);
                    }
                }

                var _field7_Records = __field7_Records_list.ToArray();
                __parsedValue.Records = _field7_Records;
                base.RecordParsedFieldSlot(0);
                return global::Musoq.Schema.Interpreters.ParseAttempt<Packet>.Success(__parsedValue);
            }
            catch (global::Musoq.Schema.Interpreters.ParseException __parseFailure)
            {
                return global::Musoq.Schema.Interpreters.ParseAttempt<Packet>.Failed(__parsedValue, global::Musoq.Schema.Interpreters.ParseFailure.FromException(__parseFailure));
            }
        }
    }

    internal static class __MusoqBatchReader0
    {
        /// <summary>
        /// Generated interpreter for binary schema 'Packet'.
        /// </summary>
        [global::System.Text.Json.Serialization.JsonConverter(typeof(global::Musoq.Plugins.JsonPayloadConverterFactory))]
        public sealed class Packet : BytesInterpreterBase<Packet>, IBytesInterpreterStatus<Packet>, IParserCompletionLayoutSource, global::Musoq.Plugins.IJsonPayload
        {
            public Item[] Records { get; set; }

            private static readonly global::Musoq.Schema.Interpreters.ParserCompletionLayout __musoqCompletionLayout = new(new string[] { "Records" });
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
                if (IsFieldComplete("Records"))
                {
                    writer.WritePropertyName("Records");
                    var fieldValue = this.Records;
                    global::Musoq.Plugins.JsonPayloadWriter.Write(writer, in fieldValue, options);
                }

                writer.WriteEndObject();
            }

            public override string SchemaName => "Packet";

            private static int __MusoqCountRecords(ReadOnlySpan<byte> bytes)
            {
                var count = bytes.Length / 1;
                return count <= 10000 && bytes.Length % 1 == 0 ? count : -1;
            }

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
                    var __recordCount = __MusoqCountRecords(data.Slice(offset));
                    if (__recordCount >= 0)
                    {
                        var __remaining = data.Slice(offset);
                        var __records = new global::Musoq.Generated.Interpreters.Item[__recordCount];
                        for (var __index = 0; __index < __recordCount; __index++)
                        {
                            var __item = new global::Musoq.Generated.Interpreters.Item();
                            __item.X = __remaining.Slice(0, 1)[0];
                            __records[__index] = __item;
                            __remaining = __remaining.Slice(1);
                        }

                        ((Packet)this).Records = __records;
                        return global::Musoq.Schema.Interpreters.ParseAttempt<Packet>.Success((Packet)this);
                    }

                    __parsedValue = new Packet();
                    RecordParsedValue(__parsedValue);
                    SetCurrentField("Records");
                    var __field7_Records_list = new System.Collections.Generic.List<Item>();
                    Item __field7_Records_lastElem;
                    var __field7_Records_iteration = 0;
                    while (!IsAtEnd(data))
                    {
                        if (base.CheckRepeatIterationStatus("Records", __field7_Records_iteration++, 10000)is { } __musoqReadFailure1)
                        {
                            return global::Musoq.Schema.Interpreters.ParseAttempt<Packet>.Failed(__parsedValue, __musoqReadFailure1);
                        }

                        var __field7_Records_startPos = ParsePosition;
                        var __field7_Records_startBit = BitOffset;
                        var ___field7_Records_lastElem_value_interpreter = new Item();
                        var __musoqReadResult2 = base.InterpretNestedStatus(___field7_Records_lastElem_value_interpreter, data, "Records");
                        if (!__musoqReadResult2.Succeeded)
                        {
                            return global::Musoq.Schema.Interpreters.ParseAttempt<Packet>.Failed(__parsedValue, __musoqReadResult2.Failure!);
                        }

                        var __field7_Records_lastElem_value = __musoqReadResult2.Value!;
                        __field7_Records_lastElem = __field7_Records_lastElem_value;
                        __field7_Records_list.Add(__field7_Records_lastElem);
                        if (base.CheckRepeatProgressStatus("Records", __field7_Records_startPos, __field7_Records_startBit)is { } __musoqReadFailure3)
                        {
                            return global::Musoq.Schema.Interpreters.ParseAttempt<Packet>.Failed(__parsedValue, __musoqReadFailure3);
                        }
                    }

                    var _field7_Records = __field7_Records_list.ToArray();
                    __parsedValue.Records = _field7_Records;
                    base.RecordParsedFieldSlot(0);
                    return global::Musoq.Schema.Interpreters.ParseAttempt<Packet>.Success(__parsedValue);
                }
                catch (global::Musoq.Schema.Interpreters.ParseException __parseFailure)
                {
                    return global::Musoq.Schema.Interpreters.ParseAttempt<Packet>.Failed(__parsedValue, global::Musoq.Schema.Interpreters.ParseFailure.FromException(__parseFailure));
                }
            }
        }
    }
}
