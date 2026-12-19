using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter;
using Musoq.Evaluator.Tests.Components;
using Musoq.Evaluator.Tests.Schema.Generic;
using Musoq.Plugins;
using Musoq.Runtime;
using Musoq.Runtime.Exceptions;
using Musoq.Schema;
using Musoq.Schema.DataSources;

namespace Musoq.Evaluator.Tests.Runtime;

[global::Musoq.Tests.Common.CultureTestClass]
public sealed partial class QueryResultDemandTests
{
    private const string Sql = "select r.Id as Id from #schema.rows() r where r.Id > 0";

    [TestMethod]
    [DataRow("", 3)]
    [DataRow(" take 2", 2)]
    public void OrderedCteReplaysOncePerExecutionWithDuplicatesAndStableOrder(string page, int count)
    {
        var source = new ObservedSource(failAfterFirstChunk: false);
        var sql =
            "with sorted as ("
            + Sql
            + " order by r.Id"
            + page
            + ") "
            + "select a.Id as Id from sorted a union all (Id) select b.Id as Id from sorted b";
        using var query = CompileStream(sql, source);
        var typed = InstanceCreator.CompileForTypedExecution<ProjectedId>(
            sql,
            Guid.NewGuid().ToString(),
            Provider(source),
            new TestsLoggerResolver(),
            new CompilationOptions(ParallelizationMode.None)
        );
        Assert.AreEqual(0, source.Opened);
        int[] ordered = [2, 7, 7];
        var expected = ordered.Take(count).Concat(ordered.Take(count)).ToArray();
        CollectionAssert.AreEqual(expected, query.Run().Select(row => row.GetValue<int>(0)).ToArray());
        CollectionAssert.AreEqual(expected, typed.Run().Select(row => row.Id).ToArray());
        Assert.AreEqual(2, source.Opened);
        Assert.AreEqual(2, source.Closed);
    }

    [TestMethod]
    public void BlockingOrderingWaitsForInputAndReturnsTheRequestedPage()
    {
        var source = new ObservedSource(failAfterFirstChunk: false);
        using var query = CompileStream(Sql + " order by r.Id skip 1 take 2", source);
        var result = query.Run();
        Assert.AreEqual(0, source.Opened);
        using var rows = result.GetEnumerator();
        Assert.IsTrue(rows.MoveNext());
        Assert.AreEqual(7, rows.Current.GetValue<int>(0));
        Assert.AreEqual(2, source.ChunksRequested);
        Assert.AreEqual(1, source.Closed);
        Assert.IsTrue(rows.MoveNext());
        Assert.AreEqual(7, rows.Current.GetValue<int>(0));
        Assert.IsFalse(rows.MoveNext());
    }

    [TestMethod]
    [DataRow(Sql + " union all (Id) select s.Id as Id from #schema.rows() s")]
    [DataRow("select distinct r.Id as Id from #schema.rows() r where r.Id > 0")]
    [DataRow("select r.Id as Id from #schema.rows() r inner join #schema.matches() m on r.Id = m.Id")]
    [DataRow("select r.Id as Id from #schema.rows() r cross apply r.Values v where v.Value > 0")]
    public void SerialOperatorsReturnTheFirstMatchOnDemand(string sql)
    {
        var source = new ObservedSource(failAfterFirstChunk: true);
        using var query = CompileStream(sql, source);
        Assert.AreEqual(7, query.Run().First().GetValue<int>(0));
        Assert.AreEqual(1, source.ChunksRequested);
        Assert.AreEqual(1, source.Opened);
        Assert.AreEqual(1, source.Closed);
    }

    [TestMethod]
    public void ReusedSetResultPreservesOrderAndMultiplicity()
    {
        var source = new ObservedSource(failAfterFirstChunk: false);
        using var query = CompileStream(
            "with combined as ("
                + Sql
                + " union (Id) select s.Id as Id from #schema.rows() s) "
                + "select a.Id as Id from combined a union all (Id) select b.Id as Id from combined b",
            source
        );
        CollectionAssert.AreEqual(new[] { 7, 2, 0, 7, 2, 0 }, query.Run().Select(r => r.GetValue<int>(0)).ToArray());
        Assert.AreEqual(2, source.Opened);
        Assert.AreEqual(2, source.Closed);
    }

    [TestMethod]
    public void ParameterizedPageCanSkipAllReadsOrStopAfterOneMatch()
    {
        var source = new ObservedSource(failAfterFirstChunk: true);
        using var query = CompileStream("params(limit: int = 0) " + Sql + " take $limit", source);
        Assert.IsFalse(query.Run().Any());
        Assert.AreEqual(0, source.ChunksRequested);
        NativeParameterFixture.Set(query.TypedParameters, query.ParameterDefinitions, "limit", 1);
        Assert.AreEqual(7, query.Run().Single().GetValue<int>(0));
        NativeParameterFixture.Set(query.TypedParameters, query.ParameterDefinitions, "limit", 10);
        Assert.AreEqual(7, query.Run().First().GetValue<int>(0));
        Assert.AreEqual(2, source.ChunksRequested);
    }

    [TestMethod]
    public void NoMatchesStillDescribeNullableOutput()
    {
        var source = new ObservedSource(failAfterFirstChunk: false);
        using var query = CompileStream("select r.Optional as Projected from #schema.rows() r where r.Id < 0", source);
        var result = query.Run();
        Assert.AreEqual("Projected", result.Columns[0].ColumnName);
        Assert.AreEqual(typeof(int?), result.Columns[0].ColumnType);
        Assert.IsFalse(result.Any());
        Assert.AreEqual(2, source.ChunksRequested);
        Assert.AreEqual(1, source.Closed);
    }

    [TestMethod]
    [DataRow(QueryInstrumentationMode.SourceBoundaries)]
    [DataRow(QueryInstrumentationMode.Full)]
    public void ProfilePublishesPartialStatisticsWithoutDraining(QueryInstrumentationMode mode)
    {
        var source = new ObservedSource(failAfterFirstChunk: true);
        using var query = CompileStream(Sql, source, mode);
        var profile = query.RunWithProfile();
        Assert.AreEqual(0, source.ChunksRequested);
        Assert.AreEqual("Id", profile.Rows.Columns.Single().ColumnName);
        Assert.Throws<InvalidOperationException>(() => _ = profile.ProfileText);
        Assert.AreEqual(7, profile.Rows.First().GetValue<int>(0));
        Assert.AreEqual(1L, profile.RowCount);
        Assert.IsTrue(profile.IsFinalized);
        Assert.IsFalse(profile.IsComplete);
        Assert.IsNull(profile.Exception);
        Assert.AreEqual(1, source.ChunksRequested);
        Assert.AreEqual(1, source.Closed);
        Assert.AreEqual(1, profile.Profile.Sources.Count);
        Assert.IsFalse(profile.Profile.IsComplete);
        if (mode == QueryInstrumentationMode.Full)
            Assert.IsTrue(profile.Profile.Operators.Any(op => op.Name == "EmitRow" && op.OutputRows == 1));
        Assert.Throws<InvalidOperationException>(() => profile.Rows.GetEnumerator());
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void InstrumentedParallelProjectionPublishesRowsOnDemand(bool stopEarly)
    {
        var source = new ObservedSource(failAfterFirstChunk: stopEarly);
        using var query = InstanceCreator.CompileForExecution(
            "select ToUpper(Label) as Label from #schema.rows()",
            Guid.NewGuid().ToString(),
            Provider(source, SourceExecutionPermissions.ConcurrentRowProcessing),
            new TestsLoggerResolver(),
            new CompilationOptions(
                ParallelizationMode.Full,
                instrumentationMode: QueryInstrumentationMode.Full,
                usePrimitiveTypeValidation: false,
                maxDegreeOfParallelismOverride: 2
            )
        );

        var profile = query.RunWithProfile();
        if (stopEarly)
            Assert.AreEqual("ZERO", profile.Rows.First().GetValue<string>(0));
        else
            CollectionAssert.AreEqual(
                new[] { "ZERO", "OTHER", "OTHER", "OTHER" },
                profile.Rows.Select(row => row.GetValue<string>(0)).ToArray()
            );
        Assert.AreEqual(!stopEarly, profile.IsComplete);
        Assert.AreEqual(stopEarly ? 1 : 2, source.ChunksRequested);
        Assert.AreEqual(1, source.Closed);
        Assert.AreEqual(
            stopEarly ? 1L : 4L,
            profile.Profile.Operators.Single(op => op.Name == "ParallelFilterProjectLoop").OutputRows
        );
    }

    [TestMethod]
    public void ProfilePreservesTheDeliveredPrefixOnSourceFailure()
    {
        var source = new ObservedSource(failAfterFirstChunk: true);
        using var query = CompileStream(Sql, source, QueryInstrumentationMode.Full);
        var profile = query.RunWithProfile();
        using var reader = profile.Rows.GetEnumerator();
        Assert.IsTrue(reader.MoveNext());
        var error = Assert.Throws<QueryExecutionException>(() => reader.MoveNext());
        Assert.AreSame(error, profile.Exception);
        Assert.IsFalse(profile.Profile.IsComplete);
        Assert.AreEqual(1L, profile.RowCount);
        Assert.AreEqual(1, source.Closed);
    }

    [TestMethod]
    public void ProfileCancellationBeforeFirstReadPublishesAnIncompleteSnapshot()
    {
        var source = new ObservedSource(failAfterFirstChunk: true);
        using var query = CompileStream(Sql, source, QueryInstrumentationMode.Full);
        using var cancellation = new System.Threading.CancellationTokenSource();
        var profile = query.RunWithProfile(cancellation.Token);
        cancellation.Cancel();
        var error = Assert.Throws<OperationCanceledException>(() => profile.Rows.First());
        Assert.AreSame(error, profile.Exception);
        Assert.IsFalse(profile.Profile.IsComplete);
        Assert.AreEqual(0, source.Opened);
    }

    [TestMethod]
    public void UnopenedProfileCanBeClosedWithoutStartingASource()
    {
        var source = new ObservedSource(failAfterFirstChunk: true);
        using var query = CompileStream(Sql, source, QueryInstrumentationMode.Full);
        var profile = query.RunWithProfile();
        profile.Rows.GetEnumerator().Dispose();
        Assert.IsTrue(profile.IsFinalized);
        Assert.IsFalse(profile.IsComplete);
        Assert.AreEqual(0L, profile.RowCount);
        Assert.AreEqual(0, source.ChunksRequested);
    }

    [TestMethod]
    [DataRow(QueryInstrumentationMode.Disabled)]
    [DataRow(QueryInstrumentationMode.SourceBoundaries)]
    public void DynamicFirstReturnsWithoutTouchingTheNextChunk(QueryInstrumentationMode mode)
    {
        var source = new ObservedSource(failAfterFirstChunk: true);
        using var query = CompileStream(Sql, source, mode);
        var rows = query.Run();
        Assert.AreEqual("Id", rows.Columns.Single().ColumnName);
        Assert.AreEqual(0, source.Opened);
        Assert.AreEqual(7, rows.First().GetValue<int>(0));
        Assert.AreEqual(1, source.ChunksRequested);
        Assert.AreEqual(1, source.Closed);
    }

    [TestMethod]
    [DataRow("select r.Id as Id from #schema.rows() r take 0", 0)]
    [DataRow("select r.Id as Id from #schema.rows() r skip 1 take 1", 1)]
    [DataRow(Sql + " take 1", 1)]
    public void DynamicPagingStopsAfterRequiredInput(string sql, int count)
    {
        var source = new ObservedSource(failAfterFirstChunk: true);
        using var query = CompileStream(sql, source);
        var rows = query.Run().ToArray();
        Assert.AreEqual(count, rows.Length);
        if (count != 0)
            Assert.AreEqual(7, rows[0].GetValue<int>(0));
        Assert.AreEqual(count, source.ChunksRequested);
        Assert.AreEqual(source.Opened, source.Closed);
    }

    [TestMethod]
    public void DynamicStreamDeliversValidRowsBeforeFailure()
    {
        var source = new ObservedSource(failAfterFirstChunk: true);
        using var query = CompileStream(Sql, source);
        using var rows = query.Run().GetEnumerator();
        Assert.IsTrue(rows.MoveNext());
        var first = rows.Current;
        Assert.Throws<QueryExecutionException>(() => rows.MoveNext());
        Assert.AreEqual(7, first.GetValue<int>(0));
        Assert.AreEqual(1, source.Closed);
    }

    private static CompiledQuery CompileStream(
        string sql,
        RowSource<Input> source,
        QueryInstrumentationMode mode = QueryInstrumentationMode.Disabled
    ) =>
        InstanceCreator.CompileForExecution(
            sql,
            Guid.NewGuid().ToString(),
            Provider(source),
            new TestsLoggerResolver(),
            new CompilationOptions(ParallelizationMode.None, instrumentationMode: mode)
        );

    [TestMethod]
    public void TypedFirstStopsAtFirstMatchAndClosesSource()
    {
        var source = new ObservedSource(failAfterFirstChunk: true);
        var query = CompileTyped(source);

        var rows = query.Run();
        Assert.AreEqual(0, source.Opened);
        Assert.AreEqual(new ProjectedId(7), rows.First());
        Assert.AreEqual(1, source.ChunksRequested);
        Assert.AreEqual(1, source.Closed);
        Assert.ThrowsExactly<InvalidOperationException>(() => rows.GetEnumerator());
        Assert.AreEqual(1, source.Opened);
    }

    [TestMethod]
    public void TypedLateFailureFollowsDeliveredRowsAndClosesSourceOnce()
    {
        var source = new ObservedSource(failAfterFirstChunk: true);
        var query = CompileTyped(source);

        using (var rows = query.Run().GetEnumerator())
        {
            Assert.IsTrue(rows.MoveNext());
            Assert.AreEqual(7, rows.Current.Id);
            Assert.AreEqual(1, source.ChunksRequested);
            Assert.Throws<QueryExecutionException>(() => rows.MoveNext());
        }

        Assert.AreEqual(2, source.ChunksRequested);
        Assert.AreEqual(1, source.Closed);
    }

    [TestMethod]
    public void BothResultShapesPreserveAliasesDuplicatesAndSourceOrder()
    {
        var source = new ObservedSource(failAfterFirstChunk: false);
        using var query = InstanceCreator.CompileForExecution(
            Sql,
            Guid.NewGuid().ToString(),
            Provider(source),
            new TestsLoggerResolver(),
            new CompilationOptions(ParallelizationMode.None)
        );
        var typed = CompileTyped(source);
        using var result = query.RunTable();

        var column = result.Columns.Single();
        Assert.AreEqual("Id", column.ColumnName);
        Assert.AreEqual(typeof(int), column.ColumnType);
        Assert.AreEqual(0, column.ColumnIndex);

        int[] expected = [7, 7, 2];
        CollectionAssert.AreEqual(expected, result.Select(row => row.GetValue<int>(0)).ToArray());
        CollectionAssert.AreEqual(expected, typed.Run().Select(row => row.Id).ToArray());
        Assert.AreEqual(2, source.Opened);
        Assert.AreEqual(2, source.Closed);
    }

    private static CompiledTypedQuery<ProjectedId> CompileTyped(RowSource<Input> source) =>
        InstanceCreator.CompileForTypedExecution<ProjectedId>(
            Sql,
            Guid.NewGuid().ToString(),
            Provider(source),
            new TestsLoggerResolver(),
            new CompilationOptions(ParallelizationMode.None)
        );

    private static ISchemaProvider Provider(
        RowSource<Input> source,
        SourceExecutionPermissions permissions = SourceExecutionPermissions.None
    )
    {
        var schema = new GenericSchema<LibraryBase>(
            new Dictionary<string, (ISchemaTable SchemaTable, object RowSource)>
            {
                ["rows"] = (new GenericEntityTable<Input>(), source),
                ["matches"] = (new GenericEntityTable<Input>(), new MatchingRows()),
            },
            executionPermissions: permissions
        );
        return new GenericSchemaProvider(new Dictionary<string, ISchema> { ["#schema"] = schema });
    }

    public sealed record Input(int Id, int? Optional = null)
    {
        [Musoq.Plugins.Attributes.BindablePropertyAsTable]
        public int[] Values => [Id, Id];

        public string Label => Id == 0 ? "zero" : "other";
    }

    public readonly record struct ProjectedId(int Id);

    private sealed class MatchingRows : RowSource<Input>
    {
        public override IEnumerable<IReadOnlyList<Input>> Chunks =>
            [
                [new Input(7), new Input(7)],
            ];
    }

    private sealed class ObservedSource(bool failAfterFirstChunk) : RowSource<Input>
    {
        public int Opened { get; private set; }
        public int ChunksRequested { get; private set; }
        public int Closed { get; private set; }

        public override IEnumerable<IReadOnlyList<Input>> Chunks
        {
            get
            {
                Opened++;
                try
                {
                    ChunksRequested++;
                    yield return [new Input(0), new Input(7)];
                    ChunksRequested++;
                    if (failAfterFirstChunk)
                        throw new InvalidOperationException("The consumer requested a second chunk.");

                    yield return [new Input(7), new Input(2)];
                }
                finally
                {
                    Closed++;
                }
            }
        }
    }
}
