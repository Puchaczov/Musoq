// === Parsed Query ===
/*
text Valid { Prefix: literal 'INFO|', Message: rest }; select r.Id as Id, p.Message as Message
from bench.rows() r
outer apply TryParse<Valid>(case when r.Id % 2 = 0 then r.Text else 'bad' end) p
order by r.Id
*/

// === Logical Plan ===
/*
MultiStatement
  Project [r.Id as r.Id, r.Text as r.Text, p.Message as p.Message]
    Apply [Outer]
      SchemaScan [#bench.rows() as r]
      InterpretSource [#Valid(CASE WHEN ((r.Id % 2) = 0) THEN r.Text ELSE 'bad' END) as p]
  Sort [r.Id]
    Project [r.Id as Id, p.Message as Message]
      CteRef [rp as rp]
*/

// === Physical Plan ===
/*
PhysicalSort [r.Id]
  PhysicalProject [r.Id as Id, p.Message as Message]
    PhysicalNestedLoopApply [Outer]
      PhysicalSchemaScan [#bench.rows() as r]
      PhysicalInterpretSource [#Valid(CASE WHEN ((r.Id % 2) = 0) THEN r.Text ELSE 'bad' END) as p] [fresh text result]
*/

// === Execution Plan ===
/*
ExecutionPlan [compiled]
  Shapes
    SourceEntity [r: FixtureRow]
      Id: int <- property Id
      Text: string <- property Text
    SourceEntity [p: object]
      Prefix: string <- property Prefix
      Message: string <- property Message
    Generated [ResultRow0]
      Id: int <- field Id
      Message: string <- field Message

  Body
    PhaseBoundary [Begin]
    PhaseBoundary [From]
    SourceScan [r: FixtureRow] -> rRows
    CreateShapeRows [result: ResultShape0 from ResultRow0]
    PhaseBoundary [Select]
    ChunkedForEach [r in rRows]
      Let [rId: int = r.Id]
      InterpretSource [Valid.TryParse(CASE WHEN ((r.Id % 2) = 0) THEN r.Text ELSE 'bad' END) -> pRows]
      Let [pHasMatch: bool = FALSE]
      ScalarForEach [p in pRows]
        Assign [pHasMatch = TRUE]
        AppendShape [result <- ResultShape0(Id: rId, Message: p.Message)]
      If [NOT pHasMatch]
        AppendShape [result <- ResultShape0(Id: rId, Message: NULL)]
    SortOwnedBuffer [result by Id ASC, stable sequence __musoqSequence] (adaptive)
    CompleteResult [resultSorted: ResultShape0 from owned buffer result]
*/

// === Generated C# ===

// === SyntaxTree:  ===
namespace GeneratedSample_B32_TryParse_BenchmarkStream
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
        private static readonly IReadOnlyCollection<ISchemaColumn> __schemaColumns_compiled_r_0 = Array.AsReadOnly(new ISchemaColumn[] { new Column("Id", typeof(int), 0), new Column("Text", typeof(string), 1) });
        private static readonly Column[] __columns_compiled_result_1 = new Column[]
        {
            new Column("Id", typeof(int), 0),
            new Column("Message", typeof(string), 1)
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

        private IEnumerable<ResultShape0> ComputeShapeRows_compiled_0(QueryRunContext queryContext)
        {
            var provider = queryContext.Provider!;
            var sourceRuntimeSettingsBySourceContextId = queryContext.SourceRuntimeSettingsBySourceContextId;
            var sourceExecutionPlans = queryContext.SourceExecutionPlans;
            var logger = queryContext.Logger!;
            var token = queryContext.CancellationToken;
            var __musoqProgressContext = global::Musoq.Runtime.TolerantInterpretation.Bind(queryContext);
            Action<string, QueryPhase> OnPhaseChanged = queryContext.NotifyPhaseChanged;
            DataSourceEventHandler OnDataSourceProgress = queryContext.NotifyDataSourceProgress;
            QueryProgressEventHandler OnQueryProgress = queryContext.QueryProgress;
            try
            {
                ScriptParameterBinder.ValidateNoParameters(queryContext.TypedParameters);
                OnPhaseChanged("compiled", QueryPhase.Begin);
                OnPhaseChanged("compiled", QueryPhase.From);
                var __rSchema = provider.GetSchema("#bench");
                var rRowsSource = SourceInvocation<Musoq.Benchmarks.Scenarios.FixtureRow>.Open(__rSchema, "rows", new SourceExecutionContext("r:1", sourceExecutionPlans["r:1"], token, __schemaColumns_compiled_r_0, sourceRuntimeSettingsBySourceContextId["r:1"], logger, OnDataSourceProgress) { WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["r:1"].Identity) }, global::Musoq.Schema.SourceArguments.Empty);
                var rRows = __musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Benchmarks.Scenarios.FixtureRow>(rRowsSource.Chunks, __musoqProgressContext, "r:1") : rRowsSource.Chunks;
                var result = new List<ResultShape0>();
                OnPhaseChanged("compiled", QueryPhase.Select);
                foreach (var rChunk in rRows)
                {
                    if (rChunk is global::Musoq.Schema.DataSources.RowChunk<Musoq.Benchmarks.Scenarios.FixtureRow> rChunkView)
                    {
                        if (rChunkView.Source is Musoq.Benchmarks.Scenarios.FixtureRow[] rChunkViewArray)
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
                                var _interpreter_Valid = new Musoq.Generated.Interpreters.Valid().__MusoqOwnTextRow();
                                Musoq.Generated.Interpreters.Valid? pRows = null;
                                try
                                {
                                    pRows = global::Musoq.Runtime.TolerantInterpretation.TryParse(_interpreter_Valid, (((r.Id % ((int?)2).GetValueOrDefault()) == 0) ? (string)r.Text : (string)"bad"), __musoqProgressContext, "Valid");
                                }
                                catch (global::Musoq.Schema.Interpreters.ParseException)
                                {
                                    pRows = null;
                                }

                                bool pHasMatch = false;
                                if (pRows != null)
                                {
                                    token.ThrowIfCancellationRequested();
                                    var p = pRows;
                                    pHasMatch = true;
                                    result.Add(new ResultShape0(rId, p.Message) { __musoqSequence = result.Count });
                                }

                                if ((!pHasMatch))
                                {
                                    result.Add(new ResultShape0(rId, null) { __musoqSequence = result.Count });
                                }
                            }

                            continue;
                        }

                        if (rChunkView.Source is List<Musoq.Benchmarks.Scenarios.FixtureRow> rChunkViewList)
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
                                var _interpreter_Valid = new Musoq.Generated.Interpreters.Valid().__MusoqOwnTextRow();
                                Musoq.Generated.Interpreters.Valid? pRows = null;
                                try
                                {
                                    pRows = global::Musoq.Runtime.TolerantInterpretation.TryParse(_interpreter_Valid, (((r.Id % ((int?)2).GetValueOrDefault()) == 0) ? (string)r.Text : (string)"bad"), __musoqProgressContext, "Valid");
                                }
                                catch (global::Musoq.Schema.Interpreters.ParseException)
                                {
                                    pRows = null;
                                }

                                bool pHasMatch = false;
                                if (pRows != null)
                                {
                                    token.ThrowIfCancellationRequested();
                                    var p = pRows;
                                    pHasMatch = true;
                                    result.Add(new ResultShape0(rId, p.Message) { __musoqSequence = result.Count });
                                }

                                if ((!pHasMatch))
                                {
                                    result.Add(new ResultShape0(rId, null) { __musoqSequence = result.Count });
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
                        var _interpreter_Valid = new Musoq.Generated.Interpreters.Valid().__MusoqOwnTextRow();
                        Musoq.Generated.Interpreters.Valid? pRows = null;
                        try
                        {
                            pRows = global::Musoq.Runtime.TolerantInterpretation.TryParse(_interpreter_Valid, (((r.Id % ((int?)2).GetValueOrDefault()) == 0) ? (string)r.Text : (string)"bad"), __musoqProgressContext, "Valid");
                        }
                        catch (global::Musoq.Schema.Interpreters.ParseException)
                        {
                            pRows = null;
                        }

                        bool pHasMatch = false;
                        if (pRows != null)
                        {
                            token.ThrowIfCancellationRequested();
                            var p = pRows;
                            pHasMatch = true;
                            result.Add(new ResultShape0(rId, p.Message) { __musoqSequence = result.Count });
                        }

                        if ((!pHasMatch))
                        {
                            result.Add(new ResultShape0(rId, null) { __musoqSequence = result.Count });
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

        private IEnumerable<ResultShape0> ComputeRows_compiled_0(QueryRunContext queryContext)
        {
            return ComputeShapeRows_compiled_0(queryContext);
        }

        private sealed class ResultShape0 : Row
        {
            public ResultShape0(int Id, string Message)
            {
                this.Id = Id;
                this.Message = Message;
            }

            public int Id { get; }
            public string Message { get; }
            public override int Count => 2;

            public override void VisitColumns<TVisitor>(ref TVisitor visitor)
            {
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(0, this.Id, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(1, this.Message, ref visitor);
            }

            public override T GetValue<T>(int columnIndex) => columnIndex switch
            {
                0 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.Id),
                1 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, string>(this.Message),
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
    /// Generated interpreter for text schema 'Valid'.
    /// </summary>
    [global::System.Text.Json.Serialization.JsonConverter(typeof(global::Musoq.Plugins.JsonPayloadConverterFactory))]
    public sealed class Valid : TextInterpreterBase<Valid>, ITextInterpreterStatus<Valid>, IParserCompletionLayoutSource, global::Musoq.Plugins.IJsonPayload
    {
        public string? Prefix { get; set; }
        public string? Message { get; set; }

        private static readonly global::Musoq.Schema.Interpreters.ParserCompletionLayout __musoqCompletionLayout = new(new string[] { "Prefix", "Message" });
        global::Musoq.Schema.Interpreters.ParserCompletionLayout global::Musoq.Schema.Interpreters.IParserCompletionLayoutSource.CompletionLayout => __musoqCompletionLayout;

        private System.Collections.Generic.IReadOnlySet<string>? __completedFieldNames;
        public bool IsFieldComplete(string name) => __completedFieldNames?.Contains(name) ?? true;
        protected override void AttachPartialFieldNames(Valid value, System.Collections.Generic.IReadOnlySet<string> completedFields)
        {
            value.__completedFieldNames = completedFields;
        }

        public void WriteJson(global::System.Text.Json.Utf8JsonWriter writer, global::System.Text.Json.JsonSerializerOptions? options = null)
        {
            writer.WriteStartObject();
            if (IsFieldComplete("Prefix"))
            {
                writer.WritePropertyName("Prefix");
                var fieldValue = this.Prefix;
                global::Musoq.Plugins.JsonPayloadWriter.Write(writer, in fieldValue, options);
            }

            if (IsFieldComplete("Message"))
            {
                writer.WritePropertyName("Message");
                var fieldValue = this.Message;
                global::Musoq.Plugins.JsonPayloadWriter.Write(writer, in fieldValue, options);
            }

            writer.WriteEndObject();
        }

        public override string SchemaName => "Valid";

        private bool __musoqOwnText;
        internal Valid __MusoqOwnTextRow()
        {
            __musoqOwnText = true;
            return (Valid)this;
        }

        public override Valid ParseAt(ReadOnlySpan<char> data, int offset)
        {
            var input = new global::Musoq.Schema.Interpreters.TextParseInput(data);
            return ((global::Musoq.Schema.Interpreters.ITextInterpreterStatus<Valid>)this).ReadAt(ref input, offset).GetValueOrThrow();
        }

        global::Musoq.Schema.Interpreters.ParseAttempt<Valid> global::Musoq.Schema.Interpreters.ITextInterpreterStatus<Valid>.ReadAt(ref global::Musoq.Schema.Interpreters.TextParseInput __musoqTextInput, int offset)
        {
            var data = __musoqTextInput.Text;
            Valid? __parsedValue = null;
            try
            {
                ParsePosition = offset;
                SetCurrentField(null);
                __parsedValue = __musoqOwnText ? (Valid)this : new Valid();
                RecordParsedValue(__parsedValue);
                SetCurrentField("Prefix");
                var __musoqReadResult0 = base.ExpectLiteralStatus(ref __musoqTextInput, "INFO|", fieldName: "Prefix");
                if (!__musoqReadResult0.Succeeded)
                {
                    return global::Musoq.Schema.Interpreters.ParseAttempt<Valid>.Failed(__parsedValue, __musoqReadResult0.Failure!);
                }

                var _field6_Prefix = __musoqReadResult0.Value!;
                __parsedValue.Prefix = _field6_Prefix;
                base.RecordParsedFieldSlot(0);
                SetCurrentField("Message");
                var __musoqReadResult1 = base.ReadRestStatus(data, fieldName: "Message");
                if (!__musoqReadResult1.Succeeded)
                {
                    return global::Musoq.Schema.Interpreters.ParseAttempt<Valid>.Failed(__parsedValue, __musoqReadResult1.Failure!);
                }

                var _field7_Message = __musoqReadResult1.Value!;
                __parsedValue.Message = _field7_Message;
                base.RecordParsedFieldSlot(1);
                if (__musoqOwnText)
                {
                    __musoqOwnText = false;
                    ParsePosition = 0;
                    SetCurrentField(null);
                }

                return global::Musoq.Schema.Interpreters.ParseAttempt<Valid>.Success(__parsedValue);
            }
            catch (global::Musoq.Schema.Interpreters.ParseException __parseFailure)
            {
                return global::Musoq.Schema.Interpreters.ParseAttempt<Valid>.Failed(__parsedValue, global::Musoq.Schema.Interpreters.ParseFailure.FromException(__parseFailure));
            }
        }
    }
}
