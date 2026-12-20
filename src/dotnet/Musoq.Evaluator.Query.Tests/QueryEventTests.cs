using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics.Tracing;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter;
using Musoq.Evaluator.Tests.Schema.Basic;
using Musoq.Evaluator.Tests.Schema.SourcePlanning;
using Musoq.Runtime;
using Musoq.Runtime.Exceptions;

namespace Musoq.Evaluator.Tests;

[DoNotParallelize]
[global::Musoq.Tests.Common.CultureTestClass]
public sealed class QueryEventTests : BasicEntityTestBase
{
    private const string Secret = "private_value";
    private const string Sql = "select a.Name from #A.Entities() a where a.Name = 'private_value'";

    private CompiledQuery Compile(string sql = Sql, bool profile = false) =>
        InstanceCreator.CompileForExecution(
            sql,
            Guid.NewGuid().ToString(),
            new BasicSchemaProvider<BasicEntity>(
                new Dictionary<string, IEnumerable<BasicEntity>>
                {
                    ["#A"] = [new BasicEntity { Name = Secret }, new BasicEntity { Name = Secret }],
                }
            ),
            LoggerResolver,
            profile
                ? TestCompilationOptions.WithInstrumentationMode(QueryInstrumentationMode.Full)
                : TestCompilationOptions,
            TestContext.CancellationToken
        );

    [TestMethod]
    public async Task OverlappingReaders_ShouldPairAcrossThreadsAndLeaveCallerActivityIntact()
    {
        using var listener = new Listener();
        var sql = $"select a.Name as Trace{Guid.NewGuid():N} from #A.Entities() a";
        using var first = Compile(sql);
        using var second = Compile(sql);
        _ = first.Run();
        using var a = first.Run().GetEnumerator();
        await using var b = second.RunAsync().GetAsyncEnumerator(TestContext.CancellationToken);
        var original = EventSource.CurrentThreadActivityId;
        Assert.IsTrue(a.MoveNext());
        Assert.AreEqual(original, EventSource.CurrentThreadActivityId);
        Assert.IsTrue(await b.MoveNextAsync());
        Assert.AreEqual(Secret, b.Current.ReadValue(0));
        await Task.Run(
            () =>
            {
                Assert.IsTrue(a.MoveNext());
                Assert.IsFalse(a.MoveNext());
            },
            TestContext.CancellationToken
        );
        Assert.IsTrue(await b.MoveNextAsync());
        Assert.IsFalse(await b.MoveNextAsync());

        var events = listener.Checked();
        var cache = events.Where(e => e.Id == 2).Select(e => e.Values[2]).ToArray();
        Assert.IsTrue(cache[0] is "miss" or "canonical-miss", string.Join(",", cache));
        Assert.AreEqual("hit", cache[1]);
        var starts = events.Where(e => e.Id == 3).ToArray();
        Assert.HasCount(2, starts);
        Assert.AreNotEqual(starts[0].Activity, starts[1].Activity);
        CollectionAssert.AreEqual(new[] { 3, 3, 4, 4 }, events.Where(e => e.Id is 3 or 4).Select(e => e.Id).ToArray());
        foreach (var run in starts)
        {
            Assert.IsTrue(events.Any(e => e.Id == 2 && e.Activity == (Guid)run.Values[1]!));
            var end = events.Single(e => e.Id == 4 && e.Activity == run.Activity);
            Assert.AreEqual("completed", end.Values[1]);
            Assert.AreEqual(2L, end.Values[2]);
            Assert.HasCount(1, events.Where(e => e.Id == 7 && e.Activity == run.Activity).ToArray());
        }
        Assert.IsTrue(events.Any(e => e.Id == 5 && (string)e.Values[2]! == "lookup"));
    }

    [TestMethod]
    public void Profile_ShouldUseCatalogIdsAndRecordSourceCounters()
    {
        using var listener = new Listener();
        using var query = Compile(
            "select a.Name from #A.Entities() a join #A.Entities() b on a.Name = b.Name",
            profile: true
        );
        var result = query.RunWithProfile(TestContext.CancellationToken);
        Assert.HasCount(4, result.Rows.ToArray());
        var events = listener.Checked();
        var id = events.Single(e => e.Id == 3).Activity;
        Assert.IsTrue(result.Profile.Operators.Count > 0);
        foreach (var op in result.Profile.Operators)
        {
            var counter = events.Single(e => e.Id == 8 && Equals(e.Values[1], op.Id));
            Assert.AreEqual(id, counter.Activity);
            Assert.AreEqual(op.HasActualStats ? op.InputRows : -1L, counter.Values[3]);
            Assert.AreEqual(op.HasActualStats ? op.OutputRows : -1L, counter.Values[4]);
        }
        Assert.IsTrue(result.Profile.Sources.Count > 0);
        Assert.AreEqual(result.Profile.Sources.Count, events.Count(e => e.Id == 9));
        foreach (var source in events.Where(e => e.Id == 9))
        {
            Assert.AreEqual(2L, source.Values[2]);
            Assert.AreEqual(-1L, source.Values[3]);
            Assert.AreEqual(-1L, source.Values[4]);
        }
        Assert.IsTrue(events.Any(e => e.Id == 8 && Equals(e.Values[5], 2L)));
        Assert.IsTrue(events.Any(e => e.Id == 8 && Equals(e.Values[6], 2L)));
    }

    [TestMethod]
    public void PartialCanceledAndFailedReads_ShouldCloseOnceWithoutDisclosingInputs()
    {
        using var listener = new Listener();
        using var query = Compile();
        using (var reader = query.Run().GetEnumerator())
            Assert.IsTrue(reader.MoveNext());
        using var cancellation = new CancellationTokenSource();
        using var canceled = query.Run(cancellation.Token).GetEnumerator();
        cancellation.Cancel();
        Assert.Throws<OperationCanceledException>(() => canceled.MoveNext());
        var provider = new RegexPlanningSchemaProvider([new SourcePlanningEntity { Id = 1, Name = Secret }])
        {
            FailureFactory = () => new InvalidOperationException(Secret),
        };
        using var broken = InstanceCreator.CompileForExecution(
            "select s.Id from #sp.items() s",
            Guid.NewGuid().ToString(),
            provider,
            LoggerResolver,
            TestCompilationOptions,
            TestContext.CancellationToken
        );
        using var failing = broken.Run().GetEnumerator();
        Assert.Throws<QueryExecutionException>(() => failing.MoveNext());

        var events = listener.Checked();
        CollectionAssert.AreEqual(
            new[] { "incomplete", "canceled", "failed" },
            events.Where(e => e.Id == 4).Select(e => e.Values[1]).ToArray()
        );
    }

    [TestMethod]
    public void CompilationFailuresAndDirectConsumption_ShouldPreserveOutcomesAndConsumerState()
    {
        using var listener = new Listener();
        Assert.Throws<Musoq.Converter.Exceptions.MusoqQueryException>(() => Compile("select from"));
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        Assert.Throws<OperationCanceledException>(() =>
            InstanceCreator.CompileForExecution(
                Sql,
                Secret,
                new BasicSchemaProvider<BasicEntity>(new Dictionary<string, IEnumerable<BasicEntity>>()),
                LoggerResolver,
                cancellation.Token
            )
        );
        using var query = Compile();
        var consumer = new Consumer();
        query.Consume(ref consumer, TestContext.CancellationToken);
        Assert.AreEqual(1, consumer.Count);
        var events = listener.Checked();
        CollectionAssert.AreEqual(
            new[] { "failed", "canceled", "completed" },
            events.Where(e => e.Id == 2).Select(e => e.Values[1]).ToArray()
        );
        var end = events.Single(e => e.Id == 4);
        Assert.AreEqual("incomplete", end.Values[1]);
        Assert.AreEqual(1L, end.Values[2]);
    }

    private struct Consumer : IQueryValueConsumer
    {
        internal int Count;

        public void Visit<T>(int columnIndex, in T value) => Count++;

        public bool EndRow() => false;
    }

    private sealed record Entry(int Id, Guid Activity, byte Version, object?[] Values);

    private sealed class Listener : EventListener
    {
        private readonly ConcurrentQueue<Entry> _entries = new();

        protected override void OnEventSourceCreated(EventSource source)
        {
            if (source.Name == "Musoq-Execution")
                EnableEvents(source, EventLevel.Verbose);
        }

        protected override void OnEventWritten(EventWrittenEventArgs args) =>
            _entries.Enqueue(new Entry(args.EventId, args.ActivityId, args.Version, args.Payload?.ToArray() ?? []));

        internal Entry[] Checked()
        {
            var entries = _entries.ToArray();
            Assert.IsTrue(entries.Length > 0);
            foreach (var e in entries)
            {
                Assert.AreNotEqual(0, e.Id, string.Join(" ", e.Values));
                Assert.AreEqual((byte)1, e.Version);
                Assert.AreNotEqual(Guid.Empty, e.Activity);
                Assert.AreEqual(e.Activity, e.Values[0]);
                Assert.DoesNotContain(Secret, string.Join(" ", e.Values));
                if (e.Id is 1 or 3 or 5)
                    Assert.AreEqual(1, entries.Count(stop => stop.Id == e.Id + 1 && stop.Activity == e.Activity));
            }
            return entries;
        }
    }
}
