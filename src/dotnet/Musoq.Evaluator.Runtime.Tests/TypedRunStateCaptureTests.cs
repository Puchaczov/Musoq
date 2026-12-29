using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Runtime;

namespace Musoq.Evaluator.Tests;

[TestClass]
public sealed class TypedRunStateCaptureTests
{
    private sealed class CountingList(int size, Action? onRead = null) : IReadOnlyList<int>
    {
        public int Count => size;
        public int Reads { get; private set; }

        public int this[int index]
        {
            get
            {
                onRead?.Invoke();
                return ++Reads;
            }
        }

        public IEnumerator<int> GetEnumerator()
        {
            for (var index = 0; index < Count; index++)
                yield return this[index];
        }

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }

    [TestMethod]
    public void OptionsCaptureTheOriginalCollectionExactlyOncePerRun()
    {
        var state = new TypedRunState();
        var values = new CountingList(4);
        state.TypedParameters.SetCollection("keys", values);
        var first = state.CreateOptions(CancellationToken.None);
        Assert.AreEqual(4, values.Reads);
        var second = state.CreateOptions(CancellationToken.None);
        Assert.AreEqual(8, values.Reads);
        state.TypedParameters.SetCollection<int>("keys", [42]);
        Assert.AreEqual(1, first.TypedParameters.GetRequiredCollection<int>("keys")[0]);
        Assert.AreEqual(5, second.TypedParameters.GetRequiredCollection<int>("keys")[0]);
        Assert.AreEqual(
            42,
            state.CreateOptions(CancellationToken.None).TypedParameters.GetRequiredCollection<int>("keys")[0]
        );
    }

    [TestMethod]
    public void PreCancelledCaptureDoesNotReadParameters()
    {
        var state = new TypedRunState();
        var values = new CountingList(4);
        state.TypedParameters.SetCollection("keys", values);
        var token = new CancellationToken(canceled: true);
        var error = Assert.ThrowsExactly<OperationCanceledException>(() => state.CreateOptions(token));
        Assert.AreEqual(token, error.CancellationToken);
        Assert.AreEqual(0, values.Reads);
        Assert.ThrowsExactly<OperationCanceledException>(() => new TypedRunState().CreateOptions(token));
    }

    [TestMethod]
    public void CancellationInterruptsCaptureWithoutPublishingPartOfACollection()
    {
        using var cancellation = new CancellationTokenSource();
        var state = new TypedRunState();
        var values = new CountingList(1024, cancellation.Cancel);
        state.TypedParameters.SetCollection("keys", values);
        Assert.ThrowsExactly<OperationCanceledException>(() => state.CreateOptions(cancellation.Token));
        Assert.IsTrue(values.Reads > 0 && values.Reads < values.Count);
        state.TypedParameters.SetCollection<int>("keys", [7]);
        Assert.AreEqual(
            7,
            state.CreateOptions(CancellationToken.None).TypedParameters.GetRequiredCollection<int>("keys")[0]
        );
    }
}
