using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Evaluator.Helpers;
using Musoq.Runtime.Helpers;

namespace Musoq.Evaluator.Tests;

[TestClass]
public sealed class HashJoinBucketTests
{
    [TestMethod]
    public void HashJoinBucket_ShouldBeValueType()
    {
        Assert.IsTrue(typeof(HashJoinBucket<int>).IsValueType);
    }

    [TestMethod]
    public void EmptyAndNullFirstRowsRemainDistinct()
    {
        HashJoinBucket<string?> empty = default;
        Assert.IsFalse(empty.GetEnumerator().MoveNext());
        empty.Add(null);
        var single = new HashJoinBucket<string?>(null);
        CollectionAssert.AreEqual(new string?[] { null }, Read(empty));
        CollectionAssert.AreEqual(new string?[] { null }, Read(single));
        single.Add(null);
        single.Add("next");
        CollectionAssert.AreEqual(new string?[] { null, null, "next" }, Read(single));
        CollectionAssert.AreEqual(new string?[] { null }, Read(empty));
    }

    [TestMethod]
    public void AddingToOneSingleRowBucketKeepsCopiesAndOtherKeysIndependent()
    {
        var original = new HashJoinBucket<int>(0);
        var copy = original;
        var other = new HashJoinBucket<int>(1);
        var before = original.GetEnumerator();
        for (var index = 1; index <= 1025; index++)
            original.Add(index);
        copy.Add(-1);
        other.Add(4);
        Assert.IsTrue(before.MoveNext());
        Assert.AreEqual(0, before.Current);
        Assert.IsFalse(before.MoveNext());
        CollectionAssert.AreEqual(new[] { 0, -1 }, Read(copy));
        CollectionAssert.AreEqual(new[] { 1, 4 }, Read(other));
        var rows = Read(original);
        Assert.AreEqual(1026, rows.Count);
        for (var index = 0; index < rows.Count; index++)
            Assert.AreEqual(index, rows[index]);
    }

    private static List<T> Read<T>(HashJoinBucket<T> bucket)
    {
        var rows = new List<T>();
        foreach (var row in bucket)
            rows.Add(row);
        return rows;
    }

    [TestMethod]
    public void GetEnumerator_WhenRowsWereAdded_ShouldReturnRowsInInsertionOrder()
    {
        var bucket = new HashJoinBucket<int>(1);
        bucket.Add(2);
        bucket.Add(3);

        var rows = new List<int>();
        foreach (var row in bucket)
            rows.Add(row);

        CollectionAssert.AreEqual(new[] { 1, 2, 3 }, rows);
    }
}
