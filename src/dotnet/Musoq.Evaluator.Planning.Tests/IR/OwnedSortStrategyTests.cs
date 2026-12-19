using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Evaluator.IR.Execution;

namespace Musoq.Evaluator.Tests.IR;

[TestClass]
public sealed class OwnedSortStrategyTests
{
    [TestMethod]
    public void MixedNullablePrimitiveKeys_AllowAdaptiveSort()
    {
        var sort = CreateSort(new("Name", 0, typeof(string), true), new("Score", 1, typeof(decimal?), false));

        Assert.IsTrue(sort.UsesAdaptiveOwnedSort);
    }

    [TestMethod]
    public void UnknownComparison_PreservesFullSort()
    {
        var sort = CreateSort(new("Id", 0, typeof(int), false), new("Rank", 1, typeof(Version), true));

        Assert.IsFalse(sort.UsesAdaptiveOwnedSort);
    }

    private static ExecutionSortTable CreateSort(params ExecutionOrderField[] keys) =>
        new(new ExecutionVariable("input", typeof(object)), new ExecutionVariable("output", typeof(object)), keys);
}
