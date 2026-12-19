using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter;
using Musoq.Evaluator.Tests.Components;
using Musoq.Runtime;
using Musoq.Runtime.Exceptions;
using Musoq.Schema;

namespace Musoq.Evaluator.Tests.Runtime;

public sealed partial class QueryResultDemandTests
{
    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void ValueConsumerStopsAtFirstMatchAndReleasesSource(bool enable)
    {
        var source = new ObservedSource(failAfterFirstChunk: true);
        using var query = CompileConsumer(Sql, source, enable);
        var sink = new ValueSink(1);
        query.Consume(ref sink);
        Assert.AreEqual(1, sink.Begins);
        Assert.AreEqual("Id", sink.Column!.ColumnName);
        CollectionAssert.AreEqual(new[] { 7 }, sink.Values);
        Assert.AreEqual(1, source.ChunksRequested);
        Assert.AreEqual(1, source.Closed);
        Assert.AreEqual(7, query.Run().First().GetValue<int>(0));
        Assert.AreEqual(2, source.Closed);
    }

    [TestMethod]
    [DataRow("select r.Id+1 as Id from #schema.rows() r where r.Id > 0", true, 8, 8, 3)]
    [DataRow(Sql + " order by r.Id", false, 2, 7, 7)]
    public void DirectAndFallbackCallbacksPreserveComputedValuesAndOrder(string sql, bool direct, int a, int b, int c)
    {
        var source = new ObservedSource(failAfterFirstChunk: false);
        var inspection = InstanceCreator.CompileForInspection(
            sql,
            Guid.NewGuid().ToString(),
            Provider(source),
            new TestsLoggerResolver(),
            new CompilationOptions(ParallelizationMode.None).WithDirectConsumption()
        );
        Assert.AreEqual(direct, inspection.GeneratedCSharpCode.Contains("TryConsume<", StringComparison.Ordinal));
        using var query = CompileConsumer(sql, source, true);
        var sink = new ValueSink(int.MaxValue);
        query.Consume(ref sink);
        Assert.AreEqual(1, sink.Begins);
        CollectionAssert.AreEqual(new[] { a, b, c }, sink.Values);
        Assert.AreEqual(1, source.Closed);
    }

    [TestMethod]
    public void EmptyProjectionStillDescribesTheNullableColumn()
    {
        var source = new ObservedSource(failAfterFirstChunk: false);
        using var query = CompileConsumer(
            "select r.Optional as Projected from #schema.rows() r where r.Id < 0",
            source,
            true
        );
        var sink = new ValueSink(1);
        query.Consume(ref sink);
        Assert.AreEqual(1, sink.Begins);
        Assert.AreEqual("Projected", sink.Column!.ColumnName);
        Assert.AreEqual(typeof(int?), sink.Column.ColumnType);
        Assert.AreEqual(0, sink.Values.Count);
        Assert.AreEqual(1, source.Closed);
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void ValueConsumerSeparatesVisitorAndSourceExceptions(bool enable)
    {
        var source = new ObservedSource(failAfterFirstChunk: true);
        using var query = CompileConsumer(Sql, source, enable);
        var failure = new InvalidOperationException("consumer");
        var sink = new ValueSink(int.MaxValue) { Failure = failure };
        Assert.AreSame(failure, Assert.Throws<InvalidOperationException>(() => query.Consume(ref sink)));
        Assert.AreEqual(1, source.Closed);
        Assert.AreEqual(1, source.ChunksRequested);
        sink = new ValueSink(int.MaxValue);
        Assert.Throws<QueryExecutionException>(() => query.Consume(ref sink));
        Assert.AreEqual(2, source.Closed);
        CollectionAssert.AreEqual(new[] { 7 }, sink.Values);
    }

    [TestMethod]
    public void DisposingQueryDuringCallbackKeepsActiveEnumerationAlive()
    {
        var source = new ObservedSource(failAfterFirstChunk: false);
        using var query = CompileConsumer(Sql, source, true);
        var sink = new ValueSink(int.MaxValue) { OnRead = query.Dispose };
        query.Consume(ref sink);
        CollectionAssert.AreEqual(new[] { 7, 7, 2 }, sink.Values);
        Assert.AreEqual(1, source.Closed);
        Assert.Throws<ObjectDisposedException>(() => query.Consume(ref sink));
    }

    private static CompiledQuery CompileConsumer(string sql, ObservedSource source, bool enable) =>
        InstanceCreator.CompileForExecution(
            sql,
            Guid.NewGuid().ToString(),
            Provider(source),
            new TestsLoggerResolver(),
            new CompilationOptions(ParallelizationMode.None).WithDirectConsumption(enable)
        );

    private struct ValueSink(int limit) : IQueryValueConsumer
    {
        internal int Begins { get; private set; }
        internal ISchemaColumn? Column { get; private set; }
        internal List<int> Values { get; } = [];
        internal InvalidOperationException? Failure { get; init; }
        internal Action? OnRead { get; init; }

        public void Begin(IReadOnlyList<ISchemaColumn> columns)
        {
            Begins++;
            Column = columns.Single();
        }

        public void Visit<T>(int columnIndex, in T value)
        {
            if (Failure is not null)
                throw Failure;
            OnRead?.Invoke();
            Assert.AreEqual(0, columnIndex);
            if (value is int id)
                Values.Add(id);
            else
                Assert.Fail("Expected an integer.");
        }

        public bool EndRow() => Values.Count < limit;
    }
}
