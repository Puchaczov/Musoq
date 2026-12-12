using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Evaluator.Helpers;
using Musoq.Runtime.Helpers;
using Musoq.Runtime.Tables;

namespace Musoq.Evaluator.Tests;

[TestClass]
public sealed class DistinctTableEnumerationTests
{
    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void DeferredRows_KeepFirstOccurrenceAndSourceOrder(bool useKey)
    {
        using var source = new Table("entries", [new Column("Value", typeof(int), 0)]);
        var first = new TestRow([2]);
        var second = new TestRow([1]);
        source.AddDirectDeferred(new[] { first, second, new TestRow([2]) }, 3);

        using var distinct = useKey
            ? EvaluationHelper.ToDistinctTable(source, static row => ((TestRow)row).ReadValue(0))
            : EvaluationHelper.ToDistinctTable(source);

        Assert.AreEqual(2, distinct.Count);
        Assert.AreSame(first, distinct[0]);
        Assert.AreSame(second, distinct[1]);
    }

    [TestMethod]
    public void KeySelectorModifyingSource_StillInvalidatesEnumeration()
    {
        using var source = new Table("entries", [new Column("Value", typeof(int), 0)]);
        source.AddDirect(new TestRow([1]));
        Assert.ThrowsExactly<InvalidOperationException>(() =>
            EvaluationHelper.ToDistinctTable(
                source,
                row =>
                {
                    source.AddDirect(row);
                    return 0;
                }
            )
        );
    }
}
