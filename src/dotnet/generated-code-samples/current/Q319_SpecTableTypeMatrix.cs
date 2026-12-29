// === Parsed Query ===
/*
table TypeMatrix {
                        ByteCol: byte,
                        SByteCol: sbyte,
                        ShortCol: short,
                        IntCol: Int,
                        LongCol: long,
                        UShortCol: ushort,
                        UIntCol: uint,
                        ULongCol: ulong,
                        FloatCol: float,
                        DoubleCol: double,
                        DecimalCol: decimal,
                        MoneyCol: money,
                        BoolCol: boolean,
                        BitCol: bit,
                        CharCol: char,
                        StringCol: STRING,
                        DateTimeCol: datetime,
                        DateTimeOffsetCol: datetimeoffset?,
                        TimeSpanCol: timespan,
                        GuidCol: guid,
                        ConcreteCol: string,
                        FullyQualified: System.Int32,
                        NullableInt: int?,
                    };
                    couple #unknown.rows with table TypeMatrix as Typed;
                    select ByteCol, SByteCol, ShortCol, IntCol, LongCol, UShortCol, UIntCol,
                        ULongCol, FloatCol, DoubleCol, DecimalCol, MoneyCol, BoolCol, BitCol,
                        CharCol, StringCol, DateTimeCol, DateTimeOffsetCol, TimeSpanCol, GuidCol,
                        ConcreteCol,
                        FullyQualified, NullableInt
                    from Typed()
*/

// === Logical Plan ===
/*
MultiStatement
  Project [ko3iko.ByteCol as ByteCol, ko3iko.SByteCol as SByteCol, ko3iko.ShortCol as ShortCol, ko3iko.IntCol as IntCol, ko3iko.LongCol as LongCol, ko3iko.UShortCol as UShortCol, ko3iko.UIntCol as UIntCol, ko3iko.ULongCol as ULongCol, ko3iko.FloatCol as FloatCol, ko3iko.DoubleCol as DoubleCol, ko3iko.DecimalCol as DecimalCol, ko3iko.MoneyCol as MoneyCol, ko3iko.BoolCol as BoolCol, ko3iko.BitCol as BitCol, ko3iko.CharCol as CharCol, ko3iko.StringCol as StringCol, ko3iko.DateTimeCol as DateTimeCol, ko3iko.DateTimeOffsetCol as DateTimeOffsetCol, ko3iko.TimeSpanCol as TimeSpanCol, ko3iko.GuidCol as GuidCol, ko3iko.ConcreteCol as ConcreteCol, ko3iko.FullyQualified as FullyQualified, ko3iko.NullableInt as NullableInt]
    SchemaScan [#unknown.rows() as ko3iko]
*/

// === Physical Plan ===
/*
PhysicalMultiStatement
  PhysicalProject [ko3iko.ByteCol as ByteCol, ko3iko.SByteCol as SByteCol, ko3iko.ShortCol as ShortCol, ko3iko.IntCol as IntCol, ko3iko.LongCol as LongCol, ko3iko.UShortCol as UShortCol, ko3iko.UIntCol as UIntCol, ko3iko.ULongCol as ULongCol, ko3iko.FloatCol as FloatCol, ko3iko.DoubleCol as DoubleCol, ko3iko.DecimalCol as DecimalCol, ko3iko.MoneyCol as MoneyCol, ko3iko.BoolCol as BoolCol, ko3iko.BitCol as BitCol, ko3iko.CharCol as CharCol, ko3iko.StringCol as StringCol, ko3iko.DateTimeCol as DateTimeCol, ko3iko.DateTimeOffsetCol as DateTimeOffsetCol, ko3iko.TimeSpanCol as TimeSpanCol, ko3iko.GuidCol as GuidCol, ko3iko.ConcreteCol as ConcreteCol, ko3iko.FullyQualified as FullyQualified, ko3iko.NullableInt as NullableInt]
    PhysicalSchemaScan [#unknown.rows() as ko3iko]
*/

// === Execution Plan ===
/*
ExecutionPlan [compiled]
  Shapes
    SourceEntity [ko3iko: SpecificationTypeMatrixEntity]
      ByteCol: byte <- property ByteCol
      SByteCol: sbyte <- property SByteCol
      ShortCol: short <- property ShortCol
      IntCol: int <- property IntCol
      LongCol: long <- property LongCol
      UShortCol: ushort <- property UShortCol
      UIntCol: uint <- property UIntCol
      ULongCol: ulong <- property ULongCol
      FloatCol: float <- property FloatCol
      DoubleCol: double <- property DoubleCol
      DecimalCol: decimal <- property DecimalCol
      MoneyCol: decimal <- property MoneyCol
      BoolCol: bool <- property BoolCol
      BitCol: bool <- property BitCol
      CharCol: char <- property CharCol
      StringCol: string <- property StringCol
      DateTimeCol: DateTime <- property DateTimeCol
      DateTimeOffsetCol: DateTimeOffset? <- property DateTimeOffsetCol
      TimeSpanCol: TimeSpan <- property TimeSpanCol
      GuidCol: Guid <- property GuidCol
      ConcreteCol: string <- property ConcreteCol
      FullyQualified: int <- property FullyQualified
      NullableInt: int? <- property NullableInt
    Generated [ResultRow0]
      ByteCol: byte <- field ByteCol
      SByteCol: sbyte <- field SByteCol
      ShortCol: short <- field ShortCol
      IntCol: int <- field IntCol
      LongCol: long <- field LongCol
      UShortCol: ushort <- field UShortCol
      UIntCol: uint <- field UIntCol
      ULongCol: ulong <- field ULongCol
      FloatCol: float <- field FloatCol
      DoubleCol: double <- field DoubleCol
      DecimalCol: decimal <- field DecimalCol
      MoneyCol: decimal <- field MoneyCol
      BoolCol: bool <- field BoolCol
      BitCol: bool <- field BitCol
      CharCol: char <- field CharCol
      StringCol: string <- field StringCol
      DateTimeCol: DateTime <- field DateTimeCol
      DateTimeOffsetCol: DateTimeOffset? <- field DateTimeOffsetCol
      TimeSpanCol: TimeSpan <- field TimeSpanCol
      GuidCol: Guid <- field GuidCol
      ConcreteCol: string <- field ConcreteCol
      FullyQualified: int <- field FullyQualified
      NullableInt: int? <- field NullableInt

  Body
    PhaseBoundary [Begin]
    PhaseBoundary [From]
    SourceScan [ko3iko: SpecificationTypeMatrixEntity] -> ko3ikoRows
    BeginResult [result: ResultRow0 from ResultRow0]
    PhaseBoundary [Select]
    ChunkedForEach [ko3iko in ko3ikoRows]
      EmitRow [result <- ResultRow0(ByteCol: ko3iko.ByteCol, SByteCol: ko3iko.SByteCol, ShortCol: ko3iko.ShortCol, IntCol: ko3iko.IntCol, LongCol: ko3iko.LongCol, UShortCol: ko3iko.UShortCol, UIntCol: ko3iko.UIntCol, ULongCol: ko3iko.ULongCol, FloatCol: ko3iko.FloatCol, DoubleCol: ko3iko.DoubleCol, DecimalCol: ko3iko.DecimalCol, MoneyCol: ko3iko.MoneyCol, BoolCol: ko3iko.BoolCol, BitCol: ko3iko.BitCol, CharCol: ko3iko.CharCol, StringCol: ko3iko.StringCol, DateTimeCol: ko3iko.DateTimeCol, DateTimeOffsetCol: ko3iko.DateTimeOffsetCol, TimeSpanCol: ko3iko.TimeSpanCol, GuidCol: ko3iko.GuidCol, ConcreteCol: ko3iko.ConcreteCol, FullyQualified: ko3iko.FullyQualified, NullableInt: ko3iko.NullableInt)]
    CompleteResult [result: ResultRow0 <- ResultRow0]
*/

// === Generated C# ===

// === SyntaxTree:  ===
namespace GeneratedSample_Q319_SpecTableTypeMatrix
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

    public sealed class CompiledQuery : BaseOperations, IRowRunnable, IQueryProgressSource, IParameterizedRunnable, ITypedParameterizedRunnable, IAsyncStreamRunnable<IReadOnlyRow>
    {
        private static readonly Column[] __columns_compiled_result_1 = new Column[]
        {
            new Column("ByteCol", typeof(byte), 0),
            new Column("SByteCol", typeof(sbyte), 1),
            new Column("ShortCol", typeof(short), 2),
            new Column("IntCol", typeof(int), 3),
            new Column("LongCol", typeof(long), 4),
            new Column("UShortCol", typeof(ushort), 5),
            new Column("UIntCol", typeof(uint), 6),
            new Column("ULongCol", typeof(ulong), 7),
            new Column("FloatCol", typeof(float), 8),
            new Column("DoubleCol", typeof(double), 9),
            new Column("DecimalCol", typeof(decimal), 10),
            new Column("MoneyCol", typeof(decimal), 11),
            new Column("BoolCol", typeof(bool), 12),
            new Column("BitCol", typeof(bool), 13),
            new Column("CharCol", typeof(char), 14),
            new Column("StringCol", typeof(string), 15),
            new Column("DateTimeCol", typeof(DateTime), 16),
            new Column("DateTimeOffsetCol", typeof(DateTimeOffset?), 17),
            new Column("TimeSpanCol", typeof(TimeSpan), 18),
            new Column("GuidCol", typeof(Guid), 19),
            new Column("ConcreteCol", typeof(string), 20),
            new Column("FullyQualified", typeof(int), 21),
            new Column("NullableInt", typeof(int?), 22)
        };
        private static readonly IReadOnlyCollection<ISchemaColumn> __schemaColumns_compiled_ko3iko_0 = Array.AsReadOnly(new ISchemaColumn[] { new Column("ByteCol", typeof(byte), 0), new Column("SByteCol", typeof(sbyte), 1), new Column("ShortCol", typeof(short), 2), new Column("IntCol", typeof(int), 3), new Column("LongCol", typeof(long), 4), new Column("UShortCol", typeof(ushort), 5), new Column("UIntCol", typeof(uint), 6), new Column("ULongCol", typeof(ulong), 7), new Column("FloatCol", typeof(float), 8), new Column("DoubleCol", typeof(double), 9), new Column("DecimalCol", typeof(decimal), 10), new Column("MoneyCol", typeof(decimal), 11), new Column("BoolCol", typeof(bool), 12), new Column("BitCol", typeof(bool), 13), new Column("CharCol", typeof(char), 14), new Column("StringCol", typeof(string), 15), new Column("DateTimeCol", typeof(DateTime), 16), new Column("DateTimeOffsetCol", typeof(DateTimeOffset?), 17), new Column("TimeSpanCol", typeof(TimeSpan), 18), new Column("GuidCol", typeof(Guid), 19), new Column("ConcreteCol", typeof(string), 20), new Column("FullyQualified", typeof(int), 21), new Column("NullableInt", typeof(int?), 22) });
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
            return ComputeRows_compiled_0(queryContext);
        }

        public async IAsyncEnumerable<IReadOnlyRow> StreamAsync(QueryRunContext queryContext)
        {
            var provider = queryContext.Provider!;
            var sourceRuntimeSettingsBySourceContextId = queryContext.SourceRuntimeSettingsBySourceContextId;
            var sourceExecutionPlans = queryContext.SourceExecutionPlans;
            var logger = queryContext.Logger!;
            var token = queryContext.CancellationToken;
            var __musoqProgressContext = queryContext.QueryProgress == null ? null : queryContext;
            Action<string, QueryPhase> OnPhaseChanged = queryContext.NotifyPhaseChanged;
            DataSourceEventHandler OnDataSourceProgress = queryContext.NotifyDataSourceProgress;
            ScriptParameterBinder.ValidateNoParameters(queryContext.TypedParameters);
            try
            {
                OnPhaseChanged("compiled", QueryPhase.Begin);
                OnPhaseChanged("compiled", QueryPhase.From);
                var __ko3ikoSchema = provider.GetSchema("#unknown");
                var ko3ikoRowsSource = SourceInvocation<Musoq.Evaluator.Tests.SpecificationTypeMatrixEntity>.Open(__ko3ikoSchema, "rows", new SourceExecutionContext("ko3iko:1", sourceExecutionPlans["ko3iko:1"], token, __schemaColumns_compiled_ko3iko_0, sourceRuntimeSettingsBySourceContextId["ko3iko:1"], logger, OnDataSourceProgress) { WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["ko3iko:1"].Identity) }, global::Musoq.Schema.SourceArguments.Empty);
                var ko3ikoRows = QueryProgressRuntime.ReadChunksAsync(ko3ikoRowsSource, queryContext, "ko3iko:1");
                OnPhaseChanged("compiled", QueryPhase.Select);
                await foreach (var ko3ikoChunk in ko3ikoRows.ConfigureAwait(false))
                {
                    for (int ko3ikoIndex = 0, ko3ikoIndexCount = ko3ikoChunk.Count; ko3ikoIndex < ko3ikoIndexCount; ++ko3ikoIndex)
                    {
                        if ((ko3ikoIndex & 1023) == 0)
                        {
                            token.ThrowIfCancellationRequested();
                        }

                        var ko3iko = ko3ikoChunk[ko3ikoIndex];
                        yield return new ResultRow0(ko3iko.ByteCol, ko3iko.SByteCol, ko3iko.ShortCol, ko3iko.IntCol, ko3iko.LongCol, ko3iko.UShortCol, ko3iko.UIntCol, ko3iko.ULongCol, ko3iko.FloatCol, ko3iko.DoubleCol, ko3iko.DecimalCol, ko3iko.MoneyCol, ko3iko.BoolCol, ko3iko.BitCol, ko3iko.CharCol, ko3iko.StringCol, ko3iko.DateTimeCol, ko3iko.DateTimeOffsetCol, ko3iko.TimeSpanCol, ko3iko.GuidCol, ko3iko.ConcreteCol, ko3iko.FullyQualified, ko3iko.NullableInt);
                    }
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
            var provider = queryContext.Provider!;
            var sourceRuntimeSettingsBySourceContextId = queryContext.SourceRuntimeSettingsBySourceContextId;
            var sourceExecutionPlans = queryContext.SourceExecutionPlans;
            var logger = queryContext.Logger!;
            var token = queryContext.CancellationToken;
            var __musoqProgressContext = queryContext.QueryProgress == null ? null : queryContext;
            Action<string, QueryPhase> OnPhaseChanged = queryContext.NotifyPhaseChanged;
            DataSourceEventHandler OnDataSourceProgress = queryContext.NotifyDataSourceProgress;
            ScriptParameterBinder.ValidateNoParameters(queryContext.TypedParameters);
            try
            {
                OnPhaseChanged("compiled", QueryPhase.Begin);
                OnPhaseChanged("compiled", QueryPhase.From);
                var __ko3ikoSchema = provider.GetSchema("#unknown");
                var ko3ikoRowsSource = SourceInvocation<Musoq.Evaluator.Tests.SpecificationTypeMatrixEntity>.Open(__ko3ikoSchema, "rows", new SourceExecutionContext("ko3iko:1", sourceExecutionPlans["ko3iko:1"], token, __schemaColumns_compiled_ko3iko_0, sourceRuntimeSettingsBySourceContextId["ko3iko:1"], logger, OnDataSourceProgress) { WarningReporter = global::Musoq.Schema.Diagnostics.DataSourceWarningCollector.GetReporter(provider, sourceExecutionPlans["ko3iko:1"].Identity) }, global::Musoq.Schema.SourceArguments.Empty);
                var ko3ikoRows = __musoqProgressContext != null ? QueryProgressRuntime.WrapChunks<Musoq.Evaluator.Tests.SpecificationTypeMatrixEntity>(ko3ikoRowsSource.Chunks, __musoqProgressContext, "ko3iko:1") : ko3ikoRowsSource.Chunks;
                OnPhaseChanged("compiled", QueryPhase.Select);
                foreach (var ko3ikoChunk in ko3ikoRows)
                {
                    var ko3ikoChunkView = ko3ikoChunk as global::Musoq.Schema.DataSources.RowChunk<Musoq.Evaluator.Tests.SpecificationTypeMatrixEntity>;
                    var ko3ikoChunkStorage = ko3ikoChunkView is null ? ko3ikoChunk : ko3ikoChunkView.Source;
                    var ko3ikoChunkOffset = ko3ikoChunkView is null ? 0 : ko3ikoChunkView.Offset;
                    var ko3ikoChunkArray = ko3ikoChunkStorage as Musoq.Evaluator.Tests.SpecificationTypeMatrixEntity[];
                    for (int ko3ikoIndex = 0, ko3ikoIndexCount = ko3ikoChunk.Count; ko3ikoIndex < ko3ikoIndexCount; ++ko3ikoIndex)
                    {
                        if ((ko3ikoIndex & 1023) == 0)
                        {
                            token.ThrowIfCancellationRequested();
                        }

                        var ko3iko = (ko3ikoChunkArray != null ? ko3ikoChunkArray[ko3ikoChunkOffset + ko3ikoIndex] : ko3ikoChunkStorage[ko3ikoChunkOffset + ko3ikoIndex]);
                        yield return new ResultRow0(ko3iko.ByteCol, ko3iko.SByteCol, ko3iko.ShortCol, ko3iko.IntCol, ko3iko.LongCol, ko3iko.UShortCol, ko3iko.UIntCol, ko3iko.ULongCol, ko3iko.FloatCol, ko3iko.DoubleCol, ko3iko.DecimalCol, ko3iko.MoneyCol, ko3iko.BoolCol, ko3iko.BitCol, ko3iko.CharCol, ko3iko.StringCol, ko3iko.DateTimeCol, ko3iko.DateTimeOffsetCol, ko3iko.TimeSpanCol, ko3iko.GuidCol, ko3iko.ConcreteCol, ko3iko.FullyQualified, ko3iko.NullableInt);
                    }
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

        private sealed class ResultRow0 : Row
        {
            public ResultRow0(byte __value0, sbyte __value1, short __value2, int __value3, long __value4, ushort __value5, uint __value6, ulong __value7, float __value8, double __value9, decimal __value10, decimal __value11, bool __value12, bool __value13, char __value14, string __value15, DateTime __value16, DateTimeOffset? __value17, TimeSpan __value18, Guid __value19, string __value20, int __value21, int? __value22)
            {
                ByteCol = __value0;
                SByteCol = __value1;
                ShortCol = __value2;
                IntCol = __value3;
                LongCol = __value4;
                UShortCol = __value5;
                UIntCol = __value6;
                ULongCol = __value7;
                FloatCol = __value8;
                DoubleCol = __value9;
                DecimalCol = __value10;
                MoneyCol = __value11;
                BoolCol = __value12;
                BitCol = __value13;
                CharCol = __value14;
                StringCol = __value15;
                DateTimeCol = __value16;
                DateTimeOffsetCol = __value17;
                TimeSpanCol = __value18;
                GuidCol = __value19;
                ConcreteCol = __value20;
                FullyQualified = __value21;
                NullableInt = __value22;
            }

            public bool BitCol { get; }
            public bool BoolCol { get; }
            public byte ByteCol { get; }
            public char CharCol { get; }
            public string ConcreteCol { get; }
            public override int Count => 23;
            public DateTime DateTimeCol { get; }
            public DateTimeOffset? DateTimeOffsetCol { get; }
            public decimal DecimalCol { get; }
            public double DoubleCol { get; }
            public float FloatCol { get; }
            public int FullyQualified { get; }
            public Guid GuidCol { get; }
            public int IntCol { get; }
            public long LongCol { get; }
            public decimal MoneyCol { get; }
            public int? NullableInt { get; }
            public sbyte SByteCol { get; }
            public short ShortCol { get; }
            public string StringCol { get; }
            public TimeSpan TimeSpanCol { get; }
            public uint UIntCol { get; }
            public ulong ULongCol { get; }
            public ushort UShortCol { get; }

            public override T GetValue<T>(int columnIndex) => columnIndex switch
            {
                0 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, byte>(this.ByteCol),
                1 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, sbyte>(this.SByteCol),
                2 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, short>(this.ShortCol),
                3 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.IntCol),
                4 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, long>(this.LongCol),
                5 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, ushort>(this.UShortCol),
                6 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, uint>(this.UIntCol),
                7 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, ulong>(this.ULongCol),
                8 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, float>(this.FloatCol),
                9 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, double>(this.DoubleCol),
                10 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, decimal>(this.DecimalCol),
                11 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, decimal>(this.MoneyCol),
                12 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, bool>(this.BoolCol),
                13 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, bool>(this.BitCol),
                14 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, char>(this.CharCol),
                15 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, string>(this.StringCol),
                16 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, DateTime>(this.DateTimeCol),
                17 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, DateTimeOffset?>(this.DateTimeOffsetCol),
                18 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, TimeSpan>(this.TimeSpanCol),
                19 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, Guid>(this.GuidCol),
                20 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, string>(this.ConcreteCol),
                21 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.FullyQualified),
                22 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int?>(this.NullableInt),
                _ => throw new ArgumentOutOfRangeException(nameof(columnIndex))
            };
            public override void VisitColumn<TVisitor>(int columnIndex, ref TVisitor visitor)
            {
                switch (columnIndex)
                {
                    case 0:
                        global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(columnIndex, GetValue<byte>(columnIndex), ref visitor);
                        return;
                    case 1:
                        global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(columnIndex, GetValue<sbyte>(columnIndex), ref visitor);
                        return;
                    case 2:
                        global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(columnIndex, GetValue<short>(columnIndex), ref visitor);
                        return;
                    case 3:
                        global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(columnIndex, GetValue<int>(columnIndex), ref visitor);
                        return;
                    case 4:
                        global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(columnIndex, GetValue<long>(columnIndex), ref visitor);
                        return;
                    case 5:
                        global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(columnIndex, GetValue<ushort>(columnIndex), ref visitor);
                        return;
                    case 6:
                        global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(columnIndex, GetValue<uint>(columnIndex), ref visitor);
                        return;
                    case 7:
                        global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(columnIndex, GetValue<ulong>(columnIndex), ref visitor);
                        return;
                    case 8:
                        global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(columnIndex, GetValue<float>(columnIndex), ref visitor);
                        return;
                    case 9:
                        global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(columnIndex, GetValue<double>(columnIndex), ref visitor);
                        return;
                    case >= 10 and < 12:
                        global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(columnIndex, GetValue<decimal>(columnIndex), ref visitor);
                        return;
                    case >= 12 and < 14:
                        global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(columnIndex, GetValue<bool>(columnIndex), ref visitor);
                        return;
                    case 14:
                        global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(columnIndex, GetValue<char>(columnIndex), ref visitor);
                        return;
                    case 15:
                        global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(columnIndex, GetValue<string>(columnIndex), ref visitor);
                        return;
                    case 16:
                        global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(columnIndex, GetValue<DateTime>(columnIndex), ref visitor);
                        return;
                    case 17:
                        global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(columnIndex, GetValue<DateTimeOffset?>(columnIndex), ref visitor);
                        return;
                    case 18:
                        global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(columnIndex, GetValue<TimeSpan>(columnIndex), ref visitor);
                        return;
                    case 19:
                        global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(columnIndex, GetValue<Guid>(columnIndex), ref visitor);
                        return;
                    case 20:
                        global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(columnIndex, GetValue<string>(columnIndex), ref visitor);
                        return;
                    case 21:
                        global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(columnIndex, GetValue<int>(columnIndex), ref visitor);
                        return;
                    case 22:
                        global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(columnIndex, GetValue<int?>(columnIndex), ref visitor);
                        return;
                    default:
                        throw new ArgumentOutOfRangeException(nameof(columnIndex));
                }
            }

            public override void VisitColumns<TVisitor>(ref TVisitor visitor)
            {
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(0, this.ByteCol, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(1, this.SByteCol, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(2, this.ShortCol, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(3, this.IntCol, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(4, this.LongCol, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(5, this.UShortCol, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(6, this.UIntCol, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(7, this.ULongCol, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(8, this.FloatCol, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(9, this.DoubleCol, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(10, this.DecimalCol, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(11, this.MoneyCol, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(12, this.BoolCol, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(13, this.BitCol, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(14, this.CharCol, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(15, this.StringCol, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(16, this.DateTimeCol, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(17, this.DateTimeOffsetCol, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(18, this.TimeSpanCol, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(19, this.GuidCol, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(20, this.ConcreteCol, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(21, this.FullyQualified, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(22, this.NullableInt, ref visitor);
            }
        }
    }
}
