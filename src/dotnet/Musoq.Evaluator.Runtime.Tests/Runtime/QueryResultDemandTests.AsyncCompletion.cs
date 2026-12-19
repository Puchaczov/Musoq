using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using System.Threading.Tasks.Sources;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Runtime;
using Musoq.Runtime.Exceptions;
using Musoq.Schema.DataSources;

namespace Musoq.Evaluator.Tests.Runtime;

public sealed partial class QueryResultDemandTests
{
    [TestMethod]
    public async Task CompletedAndSuspendedChunksPreserveDemandThroughEmptyChunks()
    {
        var source = new MixedChunkSource();
        using var query = CompileStream(Sql, source);
        await using var reader = query.RunAsync().GetAsyncEnumerator();
        var first = reader.MoveNextAsync();
        Assert.IsTrue(first.IsCompletedSuccessfully);
        Assert.IsTrue(await first);
        Assert.AreEqual(7, reader.Current.GetValue<int>(0));
        Assert.AreEqual(2, source.Reads);
        var next = reader.MoveNextAsync();
        Assert.IsFalse(next.IsCompleted);
        Assert.AreEqual(3, source.Reads);
        source.Resume.SetResult();
        Assert.IsTrue(await next);
        Assert.AreEqual(2, reader.Current.GetValue<int>(0));
        var last = reader.MoveNextAsync();
        Assert.IsTrue(last.IsCompletedSuccessfully);
        Assert.IsTrue(await last);
        Assert.AreEqual(7, reader.Current.GetValue<int>(0));
        Assert.AreEqual(3, source.Reads);
        Assert.IsFalse(await reader.MoveNextAsync());
        Assert.IsFalse(await reader.MoveNextAsync());
        Assert.AreEqual(4, source.Reads);
        Assert.AreEqual(1, source.Closed);
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public async Task CancellationBetweenRowsDoesNotRequestAnotherChunk(bool invocation)
    {
        var source = new MixedChunkSource();
        source.Resume.SetResult();
        using var query = CompileStream(Sql, source);
        using var cancellation = new CancellationTokenSource();
        var result = query.RunAsync(invocation ? cancellation.Token : default);
        await using var reader = result.GetAsyncEnumerator(invocation ? default : cancellation.Token);
        Assert.IsTrue(await reader.MoveNextAsync());
        Assert.IsTrue(await reader.MoveNextAsync());
        await cancellation.CancelAsync();
        await Assert.ThrowsAsync<OperationCanceledException>(async () => await reader.MoveNextAsync());
        Assert.AreEqual(3, source.Reads);
        Assert.AreEqual(1, source.Closed);
        Assert.IsFalse(await reader.MoveNextAsync());
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task SuccessfulValueTaskIsConsumedExactlyOnceEvenWhenCurrentThrows(bool fail)
    {
        var inner = new SingleUseRead(fail);
        var result = new AsyncQueryResult<int>(new ResultColumns(), default, _ => inner);
        await using var reader = result.GetAsyncEnumerator();
        if (fail)
            await Assert.ThrowsAsync<QueryExecutionException>(async () => await reader.MoveNextAsync());
        else
        {
            Assert.IsTrue(await reader.MoveNextAsync());
            Assert.AreEqual(42, reader.Current);
        }
        Assert.IsFalse(await reader.MoveNextAsync());
        Assert.AreEqual(1, inner.Consumed);
        Assert.AreEqual(1, inner.Closed);
    }

    private sealed class SingleUseRead(bool fail) : IAsyncEnumerator<int>, IValueTaskSource<bool>
    {
        public int Current => fail ? throw new InvalidOperationException("current") : 42;
        public int Closed { get; private set; }
        public int Consumed { get; private set; }

        public ValueTask<bool> MoveNextAsync() =>
            Consumed == 0 ? new ValueTask<bool>(this, 0) : ValueTask.FromResult(false);

        public ValueTask DisposeAsync()
        {
            Closed++;
            return ValueTask.CompletedTask;
        }

        public bool GetResult(short token) => ++Consumed == 1;

        public ValueTaskSourceStatus GetStatus(short token) => ValueTaskSourceStatus.Succeeded;

        public void OnCompleted(
            Action<object?> continuation,
            object? state,
            short token,
            ValueTaskSourceOnCompletedFlags flags
        ) => throw new InvalidOperationException("No continuation is needed for an immediate result.");
    }

    private sealed class MixedChunkSource : RowSource<Input>, IAsyncRowSource<Input>
    {
        public TaskCompletionSource Resume { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public int Reads { get; private set; }
        public int Closed { get; private set; }
        public override IEnumerable<IReadOnlyList<Input>> Chunks =>
            throw new InvalidOperationException("Synchronous read.");
        public IAsyncEnumerable<IReadOnlyList<Input>> ChunksAsync => Read();

        private async IAsyncEnumerable<IReadOnlyList<Input>> Read(
            [EnumeratorCancellation] CancellationToken token = default
        )
        {
            try
            {
                Reads++;
                yield return Array.Empty<Input>();
                Reads++;
                yield return new Input[] { new(-1), new(7) };
                Reads++;
                await Resume.Task.WaitAsync(token);
                yield return new Input[] { new(2), new(7) };
                Reads++;
                yield return Array.Empty<Input>();
            }
            finally
            {
                Closed++;
            }
        }
    }
}
