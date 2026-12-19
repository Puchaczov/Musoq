using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Runtime;
using Musoq.Runtime.Exceptions;
using Musoq.Schema.DataSources;

namespace Musoq.Evaluator.Tests.Runtime;

public sealed partial class QueryResultDemandTests
{
    [TestMethod]
    public async Task DynamicAsyncProjectionAwaitsChunksUnderConsumerDemand()
    {
        var source = new AsyncSource();
        using var query = CompileStream(Sql, source);
        var rows = query.RunAsync();
        Assert.AreEqual("Id", rows.Columns[0].ColumnName);
        await using var reader = rows.GetAsyncEnumerator();
        Assert.AreEqual(0, source.Reads);
        var move = reader.MoveNextAsync();
        Assert.IsFalse(move.IsCompleted);
        Assert.AreEqual(1, source.Reads);
        source.Ready.SetResult();
        Assert.IsTrue(await move);
        Assert.AreEqual(7, reader.Current.GetValue<int>(0));
        Assert.AreEqual(1, source.Reads);
        Assert.Throws<InvalidOperationException>(() => rows.GetAsyncEnumerator());
        query.Dispose();
        Assert.IsTrue(await reader.MoveNextAsync());
        Assert.AreEqual(2, reader.Current.GetValue<int>(0));
        Assert.AreEqual(1, source.Reads);
        await reader.DisposeAsync();
        Assert.AreEqual(1, source.Closed);
        Assert.IsTrue(source.Cancelled);
    }

    [TestMethod]
    public async Task TypedAsyncProjectionUsesNativeChunksAndPreservesDuplicates()
    {
        var source = new AsyncSource();
        source.Ready.SetResult();
        var query = CompileTyped(source);
        var rows = query.RunAsync();
        Assert.AreEqual("Id", rows.Columns[0].ColumnName);
        var ids = new List<int>();
        await foreach (var row in rows)
            ids.Add(row.Id);
        CollectionAssert.AreEqual(new[] { 7, 2, 7 }, ids);
        Assert.AreEqual(2, source.Reads);
        Assert.AreEqual(1, source.Closed);
        Assert.IsFalse(source.Cancelled);
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public async Task EitherTokenCancelsPendingSourceRead(bool cancelInvocation)
    {
        var source = new AsyncSource();
        using var query = CompileStream(Sql, source);
        using var cts = new CancellationTokenSource();
        var rows = query.RunAsync(cancelInvocation ? cts.Token : default);
        await using var reader = rows.GetAsyncEnumerator(cancelInvocation ? default : cts.Token);
        var pending = reader.MoveNextAsync().AsTask();
        Assert.AreEqual(1, source.Reads);
        await cts.CancelAsync();
        await Assert.ThrowsAsync<OperationCanceledException>(async () => await pending);
        Assert.AreEqual(1, source.Closed);
    }

    [TestMethod]
    public async Task NativeAsyncSourceFailureFollowsTheDeliveredPrefix()
    {
        var source = new AsyncSource { Fail = true };
        source.Ready.SetResult();
        using var query = CompileStream(Sql, source);
        await using var reader = query.RunAsync().GetAsyncEnumerator();
        Assert.IsTrue(await reader.MoveNextAsync());
        Assert.IsTrue(await reader.MoveNextAsync());
        await Assert.ThrowsAsync<QueryExecutionException>(async () => await reader.MoveNextAsync());
        Assert.AreEqual(1, source.Closed);
    }

    [TestMethod]
    [DataRow(Sql)]
    [DataRow(Sql + " order by r.Id")]
    public async Task InlineReadsSupportSyncSourcesAndBlockingQueries(string sql)
    {
        var source = new ObservedSource(failAfterFirstChunk: false);
        using var query = CompileStream(sql, source);
        var ids = new List<int>();
        await foreach (var row in query.RunAsync())
            ids.Add(row.GetValue<int>(0));
        CollectionAssert.AreEqual(sql == Sql ? new[] { 7, 7, 2 } : new[] { 2, 7, 7 }, ids);
        Assert.AreEqual(1, source.Closed);
    }

    [TestMethod]
    public async Task ProgressIsCapturedAtInvocationAndFlushedOnCompletion()
    {
        var source = new AsyncSource();
        source.Ready.SetResult();
        var query = CompileTyped(source);
        var progress = new List<QueryProgressEventArgs>();
        QueryProgressEventHandler handler = (_, args) => progress.Add(args);
        query.QueryProgress += handler;
        var rows = query.RunAsync();
        query.QueryProgress -= handler;
        await foreach (var _ in rows) { }
        Assert.IsTrue(progress[^1].IsFinal);
        Assert.AreEqual(4L, progress[^1].QueryRowsProcessed);
    }

    [TestMethod]
    public async Task UnopenedAsyncReaderDoesNotPreventQueryDisposal()
    {
        var source = new AsyncSource();
        using var query = CompileStream(Sql, source);
        await using var reader = query.RunAsync().GetAsyncEnumerator();
        query.Dispose();
        await Assert.ThrowsAsync<ObjectDisposedException>(async () => await reader.MoveNextAsync());
        Assert.AreEqual(0, source.Reads);
    }

    [TestMethod]
    public async Task UnopenedReaderCanBeClosedWithoutAcquiringAnyResources()
    {
        var source = new AsyncSource();
        using var query = CompileStream(Sql, source);
        var reader = query.RunAsync().GetAsyncEnumerator();
        await reader.DisposeAsync();
        Assert.IsFalse(await reader.MoveNextAsync());
        Assert.AreEqual(0, source.Reads);
    }

    [TestMethod]
    public async Task CleanupFailureDoesNotReplaceTheReadErrorOrRepeatDisposal()
    {
        var error = new OperationCanceledException();
        var cleanup = new InvalidOperationException("cleanup");
        var result = new AsyncQueryResult<int>(new ResultColumns(), default, _ => new FaultReader(error, cleanup));
        var reader = result.GetAsyncEnumerator();
        var caught = await Assert.ThrowsAsync<OperationCanceledException>(async () => await reader.MoveNextAsync());
        Assert.AreSame(error, caught);
        Assert.AreSame(cleanup, caught.Data["AsyncRowEnumeration.Dispose"]);
        await reader.DisposeAsync();
        Assert.IsFalse(await reader.MoveNextAsync());
    }

    private sealed class FaultReader(Exception error, Exception cleanup) : IAsyncEnumerator<int>
    {
        public int Current => 0;

        public ValueTask<bool> MoveNextAsync() => ValueTask.FromException<bool>(error);

        public ValueTask DisposeAsync() => ValueTask.FromException(cleanup);
    }

    private sealed class AsyncSource : RowSource<Input>, IAsyncRowSource<Input>
    {
        public TaskCompletionSource Ready { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public int Reads { get; private set; }
        public int Closed { get; private set; }
        public bool Cancelled { get; private set; }
        public bool Fail { get; init; }
        public override IEnumerable<IReadOnlyList<Input>> Chunks =>
            throw new InvalidOperationException("Synchronous source reads are forbidden.");
        public IAsyncEnumerable<IReadOnlyList<Input>> ChunksAsync => Read();

        private async IAsyncEnumerable<IReadOnlyList<Input>> Read(
            [EnumeratorCancellation] CancellationToken token = default
        )
        {
            try
            {
                Reads++;
                await Ready.Task.WaitAsync(token);
                yield return new Input[] { new(-1), new(7), new(2) };
                Reads++;
                if (Fail)
                    throw new InvalidOperationException("Late failure.");
                yield return new Input[] { new(7) };
            }
            finally
            {
                Cancelled = token.IsCancellationRequested;
                Closed++;
            }
        }
    }
}
