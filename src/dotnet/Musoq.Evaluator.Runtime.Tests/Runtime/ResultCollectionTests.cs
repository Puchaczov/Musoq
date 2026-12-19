using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Runtime;
using Musoq.Runtime.Tables;
using Musoq.Schema;
using Snapshot = Musoq.Testing.Results.Table;

namespace Musoq.Evaluator.Tests.Runtime;

[TestClass]
public sealed class ResultCollectionTests
{
    [TestMethod]
    public void SnapshotReadsOnceAndPreservesOrderedDuplicateRows()
    {
        var first = new TestRow([7]);
        var last = new TestRow([2]);
        var closed = 0;
        var source = new QueryEnumerable<IReadOnlyRow>(_ => Read(), CancellationToken.None);
        var columns = new[] { new Column("Id", typeof(int), 0) };
        var result = new Snapshot(columns, source);
        columns[0] = new Column("Other", typeof(string), 0);

        Assert.AreEqual(1, closed);
        Assert.AreEqual("Id", result.Columns.Single().ColumnName);
        Assert.AreEqual(3, result.Count);
        Assert.AreSame(first, result[0]);
        Assert.AreSame(first, result.Rows[1]);
        CollectionAssert.AreEqual(new[] { 7, 7, 2 }, result.Select(row => row.GetValue<int>(0)).ToArray());
        Assert.AreSame(last, result.Last());
        Assert.AreEqual(1, closed);

        IEnumerable<IReadOnlyRow> Read()
        {
            try
            {
                yield return first;
                yield return first;
                yield return last;
            }
            finally
            {
                closed++;
            }
        }
    }

    [TestMethod]
    public void EmptySnapshotPreservesMetadata()
    {
        var result = new Snapshot([new Column("Optional", typeof(int?), 0)], []);
        Assert.AreEqual(0, result.Count);
        Assert.AreEqual(typeof(int?), result.Columns.Single().ColumnType);
    }
}
