using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Runtime;
using Musoq.Runtime.Tables;
using Musoq.Schema;

namespace Musoq.Evaluator.Tests;

[TestClass]
public sealed class PagedTableTests
{
    private static Column[] Columns => [new Column("Id", typeof(int), 0)];

    [TestMethod]
    [DataRow(0)]
    [DataRow(1)]
    [DataRow(4095)]
    [DataRow(4096)]
    [DataRow(4097)]
    [DataRow(65536)]
    [DataRow(65537)]
    public void SnapshotPreservesIndexingAndRepeatedEnumeration(int size)
    {
        var input = Enumerable.Range(0, size).Select(i => new TestRow([i])).ToArray();
        using var table = new Table(Columns, input);
        var view = table.Rows;
        Assert.AreEqual(size, view.Count);
        Assert.Throws<ArgumentOutOfRangeException>(() => _ = table[-1]);
        Assert.Throws<ArgumentOutOfRangeException>(() => _ = view[size]);
        for (var i = 0; i < size; i++)
            Assert.AreSame(input[i], table[i]);
        CollectionAssert.AreEqual(input, table.ToArray());
        CollectionAssert.AreEqual(input, view.ToArray());
    }

    [TestMethod]
    public void CapacityReservationDoesNotExposeUnusedSlotsOrChangeOrder()
    {
        using var table = new Table("test", Columns);
        var view = table.Rows;
        table.AddDirect(new TestRow([0]));
        table.EnsureCapacity(20000);
        table.EnsureCapacity(2);
        Assert.HasCount(1, view);
        var array = Enumerable.Range(2, 8194).Select(i => new TestRow([i])).ToArray();
        table.AddUnchecked(new TestRow([1]));
        table.AddDirectDeferred(new RowShard<TestRow>[] { new(array, 8193) });
        table.AddDirectDeferred(new IReadOnlyList<TestRow>[] { new List<TestRow> { new([8195]) } });
        Assert.AreEqual(8196, table.Count);
        table.AddDirect(new TestRow([8196]));
        CollectionAssert.AreEqual(
            Enumerable.Range(0, 8197).ToArray(),
            view.Select(row => row.GetValue<int>(0)).ToArray()
        );
        Assert.IsTrue(table.Contains(new TestRow([8196])));
        Assert.IsFalse(table.Contains(new TestRow([8197])));
    }

    [TestMethod]
    public void EditCopiesOnlyTheRequestedRowsAndInvalidatesOpenReaders()
    {
        var input = Enumerable.Range(0, 4098).Select(i => new TestRow([i])).ToArray();
        using var table = new Table(Columns, input);
        using var reader = table.GetEnumerator();
        Assert.IsTrue(reader.MoveNext());
        foreach (var index in new[] { 4095, 4096 })
        {
            var edited = table.EditRow(index);
            edited.AssignValue(0, -1);
            Assert.AreSame(edited, table.EditRow(index));
            Assert.AreEqual(index, input[index].GetValue<int>(0));
            Assert.AreEqual(-1, table.Rows[index].GetValue<int>(0));
        }
        Assert.AreSame(input[4097], table[4097]);
        Assert.Throws<InvalidOperationException>(() => reader.MoveNext());
    }

    [TestMethod]
    public async Task ForeignRowsSurviveAsyncCollectionAcrossPages()
    {
        var result = new AsyncQueryResult<IReadOnlyRow>(Columns, CancellationToken.None, Rows().GetAsyncEnumerator);
        using var table = await result.ToTestTableAsync();
        Assert.AreEqual(4097, table.Count);
        Assert.AreEqual(4096, table[4096].GetValue<int>(0));
        Assert.AreEqual(4095, table.EditRow(4095).GetValue<int>(0));

        static async IAsyncEnumerable<IReadOnlyRow> Rows()
        {
            await Task.Yield();
            for (var i = 0; i <= 4096; i++)
                yield return new ExternalRow(new TestRow([i]));
        }
    }

    private sealed class ExternalRow(Row source) : IReadOnlyRow
    {
        public int Count => source.Count;

        public T GetValue<T>(int columnIndex) => source.GetValue<T>(columnIndex);

        public void VisitColumns<TVisitor>(ref TVisitor visitor)
            where TVisitor : IColumnValueVisitor, allows ref struct => source.VisitColumns(ref visitor);
    }
}
