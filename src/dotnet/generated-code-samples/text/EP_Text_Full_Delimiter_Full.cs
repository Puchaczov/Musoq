// === Parsed Query ===
/*
text Alert { Tag: until ':', Body: rest }; select r.Id as Id, p.Tag as Tag, p.Body as Body from perf.rows() r cross apply TryParse<Alert>(r.Text) p
*/

// === Logical Plan ===
/*
MultiStatement
  Project [r.Id as r.Id, r.Text as r.Text, p.Tag as p.Tag, p.Body as p.Body]
    Apply [Cross]
      SchemaScan [#perf.rows() as r]
      InterpretSource [#Alert(r.Text) as p]
  Project [r.Id as Id, p.Tag as Tag, p.Body as Body]
    CteRef [rp as rp]
*/

// === Physical Plan ===
/*
PhysicalMultiStatement
  PhysicalProject [r.Id as r.Id, p.Tag as p.Tag, p.Body as p.Body]
    PhysicalNestedLoopApply [Cross]
      PhysicalSchemaScan [#perf.rows() as r]
      PhysicalInterpretSource [#Alert(r.Text) as p] [reusable scalar reader]
  PhysicalProject [r.Id as Id, p.Tag as Tag, p.Body as Body]
    PhysicalCteRef [rp as rp]
*/

// === Execution Plan ===
/*
ExecutionPlan [compiled]
  Shapes
    SourceEntity [r: PerformanceRow]
      Id: int <- property Id
      Text: string <- property Text
    SourceEntity [p: object]
      Tag: string <- property Tag
      Body: string <- property Body
    Generated [ResultRow0]
      Id: int <- field Id
      Tag: string <- field Tag
      Body: string <- field Body

  Body
    PhaseBoundary [Begin]
    PhaseBoundary [From]
    PhaseBoundary [Begin:cte0]
    PhaseBoundary [Select]
    SourceScan [r: PerformanceRow] -> rRows
    Let [pRowsReaderBuffer: object = NULL]
    BeginResult [result: ResultRow0 from ResultRow0]
    ChunkedForEach [r in rRows]
      Let [rId: int = r.Id]
      InterpretSource [Alert.TryParse(r.Text) -> pRows]
      Assign [pRowsReaderBuffer = pRows]
      ScalarForEach [p in pRows]
        EmitRow [result <- ResultRow0(Id: rId, Tag: p.Tag, Body: p.Body)]
    PhaseBoundary [End:cte0]
    CompleteResult [result: ResultRow0 <- ResultRow0]
*/

// === Generated C# ===

// === SyntaxTree:  ===
namespace Sample_EP_Text_Full_Delimiter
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
            new Column("Tag", typeof(string), 1),
            new Column("Body", typeof(string), 2)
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
            var __musoqProgressContext = global::Musoq.Runtime.TolerantInterpretation.Bind(queryContext);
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
                    Musoq.Generated.Interpreters.Alert pRowsReaderBuffer = null;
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
                                    var _interpreter_Alert = (pRowsReaderBuffer ?? new Musoq.Generated.Interpreters.Alert()).__MusoqOwnTextRow();
                                    Musoq.Generated.Interpreters.Alert? pRows = null;
                                    try
                                    {
                                        pRows = _interpreter_Alert.__MusoqTryReadRow(r.Text, __musoqProgressContext);
                                    }
                                    catch (global::Musoq.Schema.Interpreters.ParseException)
                                    {
                                        pRows = null;
                                    }

                                    pRowsReaderBuffer = pRows;
                                    if (pRows != null)
                                    {
                                        token.ThrowIfCancellationRequested();
                                        var p = pRows;
                                        yield return new ResultRow0(rId, p.Tag, p.Body);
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
                                    var _interpreter_Alert = (pRowsReaderBuffer ?? new Musoq.Generated.Interpreters.Alert()).__MusoqOwnTextRow();
                                    Musoq.Generated.Interpreters.Alert? pRows = null;
                                    try
                                    {
                                        pRows = _interpreter_Alert.__MusoqTryReadRow(r.Text, __musoqProgressContext);
                                    }
                                    catch (global::Musoq.Schema.Interpreters.ParseException)
                                    {
                                        pRows = null;
                                    }

                                    pRowsReaderBuffer = pRows;
                                    if (pRows != null)
                                    {
                                        token.ThrowIfCancellationRequested();
                                        var p = pRows;
                                        yield return new ResultRow0(rId, p.Tag, p.Body);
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
                            var _interpreter_Alert = (pRowsReaderBuffer ?? new Musoq.Generated.Interpreters.Alert()).__MusoqOwnTextRow();
                            Musoq.Generated.Interpreters.Alert? pRows = null;
                            try
                            {
                                pRows = _interpreter_Alert.__MusoqTryReadRow(r.Text, __musoqProgressContext);
                            }
                            catch (global::Musoq.Schema.Interpreters.ParseException)
                            {
                                pRows = null;
                            }

                            pRowsReaderBuffer = pRows;
                            if (pRows != null)
                            {
                                token.ThrowIfCancellationRequested();
                                var p = pRows;
                                yield return new ResultRow0(rId, p.Tag, p.Body);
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
            var __musoqProgressContext = global::Musoq.Runtime.TolerantInterpretation.Bind(queryContext);
            Action<string, QueryPhase> OnPhaseChanged = queryContext.NotifyPhaseChanged;
            DataSourceEventHandler OnDataSourceProgress = queryContext.NotifyDataSourceProgress;
            QueryProgressEventHandler OnQueryProgress = queryContext.QueryProgress;
            try
            {
                ScriptParameterBinder.ValidateNoParameters(queryContext.TypedParameters);
                var __op14Handle = profileRecorder?.GetOperatorHandle("op14", "PhaseBoundary") ?? OperatorProfileHandle.None;
                var __op15Handle = profileRecorder?.GetOperatorHandle("op15", "PhaseBoundary") ?? OperatorProfileHandle.None;
                var __op16Handle = profileRecorder?.GetOperatorHandle("op16", "PhaseBoundary") ?? OperatorProfileHandle.None;
                var __op17Handle = profileRecorder?.GetOperatorHandle("op17", "PhaseBoundary") ?? OperatorProfileHandle.None;
                var __op18Handle = profileRecorder?.GetOperatorHandle("op18", "SourceScan") ?? OperatorProfileHandle.None;
                var __op21Handle = profileRecorder?.GetOperatorHandle("op21", "ChunkedForEach") ?? OperatorProfileHandle.None;
                var __op23Handle = profileRecorder?.GetOperatorHandle("op23", "InterpretSource") ?? OperatorProfileHandle.None;
                var __op25Handle = profileRecorder?.GetOperatorHandle("op25", "ScalarForEach") ?? OperatorProfileHandle.None;
                var __op26Handle = profileRecorder?.GetOperatorHandle("op26", "EmitRow") ?? OperatorProfileHandle.None;
                var __op27Handle = profileRecorder?.GetOperatorHandle("op27", "PhaseBoundary") ?? OperatorProfileHandle.None;
                long __op26OutputRows = 0L;
                try
                {
                    var __op14Scope = profileRecorder?.BeginOperatorValue(__op14Handle) ?? OperatorProfileValueScope.None;
                    OnPhaseChanged("compiled", QueryPhase.Begin);
                    __op14Scope.Dispose();
                    var __op15Scope = profileRecorder?.BeginOperatorValue(__op15Handle) ?? OperatorProfileValueScope.None;
                    OnPhaseChanged("compiled", QueryPhase.From);
                    __op15Scope.Dispose();
                    var __op16Scope = profileRecorder?.BeginOperatorValue(__op16Handle) ?? OperatorProfileValueScope.None;
                    OnPhaseChanged("compiled:cte0", QueryPhase.Begin);
                    __op16Scope.Dispose();
                    try
                    {
                        var __op17Scope = profileRecorder?.BeginOperatorValue(__op17Handle) ?? OperatorProfileValueScope.None;
                        OnPhaseChanged("compiled", QueryPhase.Select);
                        __op17Scope.Dispose();
                        var __op18Scope = profileRecorder?.BeginOperatorValue(__op18Handle) ?? OperatorProfileValueScope.None;
                        var __rSchema = provider.GetSchema("#perf");
                        var rRowsProfile = profileRecorder?.CreateSourceRecorder("r");
                        var rRowsSource = SourceInvocation<Musoq.Benchmarks.Scenarios.PerformanceRow>.Open(__rSchema, "rows", new SourceExecutionContext("r:1", sourceExecutionPlans["r:1"], token, __schemaColumns_compiled_r_0, sourceRuntimeSettingsBySourceContextId["r:1"], logger, OnDataSourceProgress, rRowsProfile == null ? SourceDiagnostics.None : rRowsProfile.CreateDiagnostics()) { WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["r:1"].Identity) }, global::Musoq.Schema.SourceArguments.Empty);
                        var rRows = rRowsProfile == null ? __musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Benchmarks.Scenarios.PerformanceRow>(rRowsSource.Chunks, __musoqProgressContext, "r:1") : rRowsSource.Chunks : ProfiledChunkedEnumerable<Musoq.Benchmarks.Scenarios.PerformanceRow>.Create(__musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Benchmarks.Scenarios.PerformanceRow>(rRowsSource.Chunks, __musoqProgressContext, "r:1") : rRowsSource.Chunks, rRowsProfile);
                        __op18Scope.Dispose();
                        Musoq.Generated.Interpreters.Alert pRowsReaderBuffer = null;
                        long __op21InputRows = 0L;
                        long __op21OutputRows = 0L;
                        var __op21Scope = profileRecorder?.BeginOperatorValue(__op21Handle) ?? OperatorProfileValueScope.None;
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
                                            __op21InputRows++;
                                            __op21OutputRows++;
                                            int rId = r.Id;
                                            var __op23Scope = profileRecorder?.BeginOperatorValue(__op23Handle) ?? OperatorProfileValueScope.None;
                                            var _interpreter_Alert = (pRowsReaderBuffer ?? new Musoq.Generated.Interpreters.Alert()).__MusoqOwnTextRow();
                                            Musoq.Generated.Interpreters.Alert? pRows = null;
                                            try
                                            {
                                                pRows = _interpreter_Alert.__MusoqTryReadRow(r.Text, __musoqProgressContext);
                                            }
                                            catch (global::Musoq.Schema.Interpreters.ParseException)
                                            {
                                                pRows = null;
                                            }

                                            __op23Scope.Dispose();
                                            pRowsReaderBuffer = pRows;
                                            long __op25InputRows = 0L;
                                            long __op25OutputRows = 0L;
                                            var __op25Scope = profileRecorder?.BeginOperatorValue(__op25Handle) ?? OperatorProfileValueScope.None;
                                            try
                                            {
                                                if (pRows != null)
                                                {
                                                    token.ThrowIfCancellationRequested();
                                                    var p = pRows;
                                                    __op25InputRows++;
                                                    __op25OutputRows++;
                                                    __op26OutputRows += 1;
                                                    yield return new ResultRow0(rId, p.Tag, p.Body);
                                                }
                                            }
                                            finally
                                            {
                                                __op25Scope.AddInputRows(__op25InputRows);
                                                __op25Scope.AddOutputRows(__op25OutputRows);
                                                __op25Scope.Dispose();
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
                                            __op21InputRows++;
                                            __op21OutputRows++;
                                            int rId = r.Id;
                                            var __op23Scope = profileRecorder?.BeginOperatorValue(__op23Handle) ?? OperatorProfileValueScope.None;
                                            var _interpreter_Alert = (pRowsReaderBuffer ?? new Musoq.Generated.Interpreters.Alert()).__MusoqOwnTextRow();
                                            Musoq.Generated.Interpreters.Alert? pRows = null;
                                            try
                                            {
                                                pRows = _interpreter_Alert.__MusoqTryReadRow(r.Text, __musoqProgressContext);
                                            }
                                            catch (global::Musoq.Schema.Interpreters.ParseException)
                                            {
                                                pRows = null;
                                            }

                                            __op23Scope.Dispose();
                                            pRowsReaderBuffer = pRows;
                                            long __op25InputRows = 0L;
                                            long __op25OutputRows = 0L;
                                            var __op25Scope = profileRecorder?.BeginOperatorValue(__op25Handle) ?? OperatorProfileValueScope.None;
                                            try
                                            {
                                                if (pRows != null)
                                                {
                                                    token.ThrowIfCancellationRequested();
                                                    var p = pRows;
                                                    __op25InputRows++;
                                                    __op25OutputRows++;
                                                    __op26OutputRows += 1;
                                                    yield return new ResultRow0(rId, p.Tag, p.Body);
                                                }
                                            }
                                            finally
                                            {
                                                __op25Scope.AddInputRows(__op25InputRows);
                                                __op25Scope.AddOutputRows(__op25OutputRows);
                                                __op25Scope.Dispose();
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
                                    __op21InputRows++;
                                    __op21OutputRows++;
                                    int rId = r.Id;
                                    var __op23Scope = profileRecorder?.BeginOperatorValue(__op23Handle) ?? OperatorProfileValueScope.None;
                                    var _interpreter_Alert = (pRowsReaderBuffer ?? new Musoq.Generated.Interpreters.Alert()).__MusoqOwnTextRow();
                                    Musoq.Generated.Interpreters.Alert? pRows = null;
                                    try
                                    {
                                        pRows = _interpreter_Alert.__MusoqTryReadRow(r.Text, __musoqProgressContext);
                                    }
                                    catch (global::Musoq.Schema.Interpreters.ParseException)
                                    {
                                        pRows = null;
                                    }

                                    __op23Scope.Dispose();
                                    pRowsReaderBuffer = pRows;
                                    long __op25InputRows = 0L;
                                    long __op25OutputRows = 0L;
                                    var __op25Scope = profileRecorder?.BeginOperatorValue(__op25Handle) ?? OperatorProfileValueScope.None;
                                    try
                                    {
                                        if (pRows != null)
                                        {
                                            token.ThrowIfCancellationRequested();
                                            var p = pRows;
                                            __op25InputRows++;
                                            __op25OutputRows++;
                                            __op26OutputRows += 1;
                                            yield return new ResultRow0(rId, p.Tag, p.Body);
                                        }
                                    }
                                    finally
                                    {
                                        __op25Scope.AddInputRows(__op25InputRows);
                                        __op25Scope.AddOutputRows(__op25OutputRows);
                                        __op25Scope.Dispose();
                                    }
                                }
                            }
                        }
                        finally
                        {
                            __op21Scope.AddInputRows(__op21InputRows);
                            __op21Scope.AddOutputRows(__op21OutputRows);
                            __op21Scope.Dispose();
                        }
                    }
                    finally
                    {
                        var __op27Scope = profileRecorder?.BeginOperatorValue(__op27Handle) ?? OperatorProfileValueScope.None;
                        OnPhaseChanged("compiled:cte0", QueryPhase.End);
                        __op27Scope.Dispose();
                    }
                }
                finally
                {
                    if (__op26OutputRows > 0L)
                        profileRecorder?.AddOperatorOutputRows(__op26Handle, __op26OutputRows);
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
            public string Tag { get; }
            public string Body { get; }

            public ResultRow0(int __value0, string __value1, string __value2)
            {
                Id = __value0;
                Tag = __value1;
                Body = __value2;
            }

            public override int Count => 3;

            public override void VisitColumns<TVisitor>(ref TVisitor visitor)
            {
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(0, this.Id, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(1, this.Tag, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(2, this.Body, ref visitor);
            }

            public override T GetValue<T>(int columnIndex) => columnIndex switch
            {
                0 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.Id),
                1 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, string>(this.Tag),
                2 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, string>(this.Body),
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
    /// Generated interpreter for text schema 'Alert'.
    /// </summary>
    [global::System.Text.Json.Serialization.JsonConverter(typeof(global::Musoq.Plugins.JsonPayloadConverterFactory))]
    public sealed class Alert : TextInterpreterBase<Alert>, ITextInterpreterStatus<Alert>, IParserCompletionLayoutSource, global::Musoq.Plugins.IJsonPayload
    {
        public string? Tag { get; set; }
        public string? Body { get; set; }

        private static readonly global::Musoq.Schema.Interpreters.ParserCompletionLayout __musoqCompletionLayout = new(new string[] { "Tag", "Body" });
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
            if (IsFieldComplete("Tag"))
            {
                writer.WritePropertyName("Tag");
                var fieldValue = this.Tag;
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

        private bool __musoqOwnText;
        internal Alert __MusoqOwnTextRow()
        {
            __musoqOwnText = true;
            return (Alert)this;
        }

        internal Alert? __MusoqTryReadRow(string? text, global::Musoq.Runtime.QueryRunContext? context)
        {
            if (context is not null)
                return global::Musoq.Runtime.TolerantInterpretation.TryParse(this, text, context, "Alert");
            var data = text.AsSpan();
            var __parsedValue = (Alert)this;
            ParsePosition = 0;
            __musoqOwnText = false;
            var __musoqRemaining0 = data[ParsePosition..];
            var __musoqDelimiter1 = __musoqRemaining0.IndexOf(":".AsSpan());
            if (__musoqDelimiter1 < 0)
                return null;
            __parsedValue.Tag = __musoqRemaining0[..__musoqDelimiter1].ToString();
            ParsePosition += __musoqDelimiter1 + 1;
            __parsedValue.Body = data[ParsePosition..].ToString();
            ParsePosition = data.Length;
            ParsePosition = 0;
            return __parsedValue;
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
                __parsedValue = __musoqOwnText ? (Alert)this : new Alert();
                RecordParsedValue(__parsedValue);
                SetCurrentField("Tag");
                string _field3_Tag;
                var __musoqRemainingText2 = (uint)ParsePosition <= (uint)data.Length ? data[ParsePosition..] : default;
                var __musoqDelimiterIndex3 = __musoqRemainingText2.IndexOf('\u003A');
                if (__musoqDelimiterIndex3 >= 0)
                {
                    _field3_Tag = __musoqRemainingText2[..__musoqDelimiterIndex3].ToString();
                    ParsePosition += __musoqDelimiterIndex3 + 1;
                }
                else
                {
                    var __musoqReadResult1 = base.ReadUntilStatus(data, ":", fieldName: "Tag");
                    if (!__musoqReadResult1.Succeeded)
                    {
                        return global::Musoq.Schema.Interpreters.ParseAttempt<Alert>.Failed(__parsedValue, __musoqReadResult1.Failure!);
                    }

                    var __musoqDelimitedFallback0 = __musoqReadResult1.Value!;
                    _field3_Tag = __musoqDelimitedFallback0;
                }

                __parsedValue.Tag = _field3_Tag;
                base.RecordParsedFieldSlot(0);
                SetCurrentField("Body");
                string _field4_Body;
                if ((uint)ParsePosition <= (uint)data.Length)
                {
                    _field4_Body = data[ParsePosition..].ToString();
                    ParsePosition = data.Length;
                }
                else
                {
                    var __musoqReadResult5 = base.ReadRestStatus(data, fieldName: "Body");
                    if (!__musoqReadResult5.Succeeded)
                    {
                        return global::Musoq.Schema.Interpreters.ParseAttempt<Alert>.Failed(__parsedValue, __musoqReadResult5.Failure!);
                    }

                    var __musoqDelimitedFallback4 = __musoqReadResult5.Value!;
                    _field4_Body = __musoqDelimitedFallback4;
                }

                __parsedValue.Body = _field4_Body;
                base.RecordParsedFieldSlot(1);
                if (__musoqOwnText)
                {
                    __musoqOwnText = false;
                    ParsePosition = 0;
                    SetCurrentField(null);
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
