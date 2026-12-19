using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Evaluator.Tests.Components;
using Musoq.Runtime;
using Musoq.Runtime.Exceptions;
using Musoq.Runtime.Tables;
using Musoq.Schema;

namespace Musoq.Evaluator.Tests.Runtime;

public sealed partial class CompiledQueryReaderTests
{
    [TestMethod]
    public void StreamUnopenedReaderDoesNotRetainQuery()
    {
        var owner = new TrackingLifetimeOwner(() => true);
        var runnable = new StreamingRunnable();
        using var query = new CompiledQuery(runnable, owner);
        var result = query.Run();
        Assert.AreEqual("Value", result.Columns.Single().ColumnName);
        using var reader = result.GetEnumerator();
        query.Dispose();

        Assert.IsTrue(owner.IsDisposed);
        Assert.ThrowsExactly<ObjectDisposedException>(() => reader.MoveNext());
        Assert.AreEqual(0, runnable.Opened);
    }

    [TestMethod]
    public void StreamReadersKeepQueryAliveUntilLastReaderCloses()
    {
        var runnable = new StreamingRunnable();
        var owner = new TrackingLifetimeOwner(() => runnable.Closed == 2);
        using var query = new CompiledQuery(runnable, owner);
        var first = query.Run();
        using var left = first.GetEnumerator();
        using var right = query.Run().GetEnumerator();
        Assert.IsTrue(left.MoveNext());
        Assert.IsTrue(right.MoveNext());
        var retained = left.Current;
        Assert.ThrowsExactly<InvalidOperationException>(() => first.GetEnumerator());

        query.Dispose();
        Assert.ThrowsExactly<ObjectDisposedException>(() => query.Run());
        left.Dispose();
        Assert.IsFalse(owner.IsDisposed);
        Assert.IsTrue(right.MoveNext());
        Assert.AreEqual("second", right.Current.GetValue<string>(0));
        Assert.IsFalse(right.MoveNext());
        Assert.AreEqual("first", retained.GetValue<string>(0));
        Assert.AreEqual(2, runnable.Closed);
        Assert.IsTrue(owner.IsDisposed);
        Assert.IsFalse(owner.DisposedBeforeRelease);
    }

    [TestMethod]
    public void StreamSnapshotsHandlersAndParametersBeforeFirstRead()
    {
        using var query = new CompiledQuery(new StreamingRunnable());
        var before = 0;
        var after = 0;
        query.PhaseChanged += (_, _) => before++;
        query.TypedParameters.Set("value", "original");
        var result = query.Run();
        query.TypedParameters.Set("value", "changed");
        query.PhaseChanged += (_, _) => after++;

        Assert.AreEqual("original", result.First().GetValue<string>(0));
        Assert.AreEqual(1, before);
        Assert.AreEqual(0, after);
        Assert.AreEqual("changed", query.Run().First().GetValue<string>(0));
        Assert.AreEqual(2, before);
        Assert.AreEqual(1, after);
    }

    [TestMethod]
    public void StreamObservesCancellationBeforeOpeningAndBetweenReads()
    {
        var runnable = new StreamingRunnable();
        using var query = new CompiledQuery(runnable);
        using var stop = new CancellationTokenSource();
        var delayed = query.Run(stop.Token);
        using var active = query.Run(stop.Token).GetEnumerator();
        Assert.IsTrue(active.MoveNext());
        stop.Cancel();

        Assert.Throws<OperationCanceledException>(() => query.Run(stop.Token));
        Assert.Throws<OperationCanceledException>(() => delayed.First());
        Assert.Throws<OperationCanceledException>(() => active.MoveNext());
        Assert.AreEqual(1, runnable.Opened);
        Assert.AreEqual(1, runnable.Closed);
    }

    [TestMethod]
    public void StreamAcquisitionFailureReleasesLastReader()
    {
        var owner = new TrackingLifetimeOwner(() => true);
        using var query = new CompiledQuery(new StreamingRunnable { FailOnOpen = true }, owner);
        var result = query.Run();
        Assert.Throws<QueryExecutionException>(() => result.First());
        query.Dispose();
        Assert.IsTrue(owner.IsDisposed);
    }

    [TestMethod]
    public void EmptyStreamKeepsSchemaIndependentOfOriginalColumnArray()
    {
        var columns = new[] { new Column("Value", typeof(string), 0) };
        var runnable = new StreamingRunnable { ResultColumns = new ResultColumns(columns), Empty = true };
        columns[0] = new Column("Other", typeof(int), 0);
        using var query = new CompiledQuery(runnable);
        var result = query.Run();

        Assert.AreEqual("Value", result.Columns[0].ColumnName);
        Assert.AreEqual(typeof(string), result.Columns[0].ColumnType);
        Assert.AreEqual(0, runnable.Opened);
        Assert.IsFalse(result.Any());
        Assert.AreEqual(1, runnable.Closed);
    }

    private sealed class StreamingRunnable() : RowRunnable((_, _) => throw new NotSupportedException())
    {
        public override ResultColumns ResultColumns { get; init; } = new(Columns);
        public bool Empty { get; init; }
        public bool FailOnOpen { get; init; }
        public int Opened { get; private set; }
        public int Closed { get; private set; }

        public override IEnumerable<IReadOnlyRow> Stream(QueryRunContext context)
        {
            Opened++;
            if (FailOnOpen)
                throw new InvalidOperationException("Failed to open.");
            return Read(context);
        }

        private IEnumerable<IReadOnlyRow> Read(QueryRunContext context)
        {
            try
            {
                if (Empty)
                    yield break;
                context.PhaseChanged?.Invoke(this, new QueryPhaseEventArgs("test", QueryPhase.Select));
                yield return new TestRow(
                    context.TypedParameters.Contains("value")
                        ? context.TypedParameters.GetRequired<string>("value")
                        : "first"
                );
                context.CancellationToken.ThrowIfCancellationRequested();
                yield return new TestRow("second");
            }
            finally
            {
                Closed++;
            }
        }
    }
}
