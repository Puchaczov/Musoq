using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Runtime;
using Musoq.Runtime.Tables;

namespace Musoq.Evaluator.Tests.Runtime;

[TestClass]
public sealed class AsyncQueryRowsTests
{
    [TestMethod]
    public async Task MaterializeTableAsync_ShouldStreamRowsAndPreserveCancellation()
    {
        using var cancellation = new CancellationTokenSource();
        var rows = CreateRows(cancellation.Token);

        var result = new AsyncQueryResult<Row>(
            [new Column("Value", typeof(int), 0)],
            cancellation.Token,
            rows.GetAsyncEnumerator
        );
        var table = await result.ToTestTableAsync();
        Assert.AreEqual(2, table.Count);
        Assert.AreEqual(1, table[0].ReadValue(0));
        Assert.AreEqual(2, table[1].ReadValue(0));
    }

    [TestMethod]
    public async Task Collection_WhenCancelledDuringEnumeration_ShouldPropagateCancellation()
    {
        using var source = new CancellationTokenSource();
        var result = new AsyncQueryResult<Row>(
            [new Column("Value", typeof(int), 0)],
            source.Token,
            token => CreateRows(token, source.Cancel).GetAsyncEnumerator(token)
        );
        await Assert.ThrowsAsync<System.OperationCanceledException>(() => result.ToTestTableAsync());
    }

    private static async IAsyncEnumerable<Row> CreateRows(
        [EnumeratorCancellation] CancellationToken cancellationToken,
        System.Action? afterFirst = null
    )
    {
        await Task.Yield();
        yield return new ValueRow(1);
        afterFirst?.Invoke();
        await Task.Yield();
        yield return new ValueRow(2);
        cancellationToken.ThrowIfCancellationRequested();
    }

    private sealed class ValueRow(int value) : Row
    {
        public override void VisitColumns<TVisitor>(ref TVisitor visitor) =>
            TypedColumnVisit.Apply(0, value, ref visitor);

        public override int Count => 1;
    }
}
