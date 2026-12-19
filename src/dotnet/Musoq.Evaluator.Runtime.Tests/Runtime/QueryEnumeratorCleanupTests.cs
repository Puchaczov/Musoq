using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Runtime;
using Musoq.Runtime.Exceptions;

namespace Musoq.Evaluator.Tests.Runtime;

[TestClass]
public sealed class QueryEnumeratorCleanupTests
{
    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void FailingCleanupRunsOnceAndPreservesFirstFailure(bool failRead)
    {
        var source = new ThrowingEnumerator(failRead);
        var failures = new List<Exception>();
        var rows = new QueryEnumerable<int>(_ => source, CancellationToken.None, onException: failures.Add);

        using var reader = rows.GetEnumerator();
        var error = Assert.Throws<QueryExecutionException>(() => reader.MoveNext());
        reader.Dispose();

        Assert.AreEqual(1, source.DisposeCount);
        Assert.HasCount(1, failures);
        Assert.AreSame(failRead ? source.ReadFailure : source.DisposeFailure, failures[0]);
        Assert.AreSame(failures[0], error.InnerException);
        if (failRead)
            Assert.AreSame(source.DisposeFailure, failures[0].Data["RowEnumeration.Dispose"]);
        Assert.IsFalse(reader.MoveNext());
    }

    private sealed class ThrowingEnumerator(bool failRead) : IEnumerable<int>, IEnumerator<int>
    {
        public InvalidOperationException ReadFailure { get; } = new("read");
        public InvalidOperationException DisposeFailure { get; } = new("dispose");
        public int DisposeCount { get; private set; }

        public IEnumerator<int> GetEnumerator() => this;

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        public bool MoveNext() => failRead ? throw ReadFailure : false;

        public int Current => throw new InvalidOperationException();
        object IEnumerator.Current => Current;

        public void Reset() => throw new NotSupportedException();

        public void Dispose()
        {
            DisposeCount++;
            throw DisposeFailure;
        }
    }
}
