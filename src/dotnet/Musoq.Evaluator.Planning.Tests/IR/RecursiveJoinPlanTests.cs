using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter;
using Musoq.Evaluator.IR.Execution;
using Musoq.Evaluator.Tests.Components;
using Musoq.Evaluator.Tests.Schema.RecursiveCte;

namespace Musoq.Evaluator.Tests.IR;

[TestClass]
public sealed class RecursiveJoinPlanTests
{
    [TestMethod]
    public void RecursiveJoinBudget_ShouldKeepTypedParameterReadInTheFilter()
    {
        var body = Inspect(RecursiveJoinQueries.ParameterizedBudget);

        var budget = ExecutionIrAnalysis.CollectExpressions<ExecutionScriptParameterRead>(body).Single();

        Assert.AreEqual("budget", budget.Name);
        Assert.AreEqual(typeof(int), budget.ReturnType.RequireClrType());
    }

    [TestMethod]
    [DataRow(RecursiveJoinQueries.OuterJoin)]
    [DataRow(RecursiveJoinQueries.OuterJoinBeforeRecursion)]
    public void MixedJoinKeyNullability_ShouldLoadBothTypedIndexesRegardlessOfConsumerOrder(string query)
    {
        var body = Inspect(query);

        var stores = ExecutionIrAnalysis
            .CollectNodes<ExecutionStoreCteIndex>(body)
            .ToDictionary(store => store.IndexSlot);
        var loads = ExecutionIrAnalysis.CollectNodes<ExecutionLoadCteIndex>(body).ToArray();

        Assert.HasCount(2, stores);
        CollectionAssert.AreEquivalent(
            new[] { typeof(int), typeof(int?) },
            loads.Select(load => load.KeyType.RequireClrType()).ToArray()
        );
        Assert.IsTrue(loads.All(load => stores[load.IndexSlot].KeyType == load.KeyType));
    }

    [TestMethod]
    public void MatchingInnerJoinKeys_ShouldReuseOneIndexAcrossRecursionAndFinalJoin()
    {
        var body = Inspect(RecursiveJoinQueries.InnerJoin);

        var store = ExecutionIrAnalysis.CollectNodes<ExecutionStoreCteIndex>(body).Single();
        var loads = ExecutionIrAnalysis.CollectNodes<ExecutionLoadCteIndex>(body).ToArray();

        Assert.HasCount(2, loads);
        Assert.IsTrue(loads.All(load => load.IndexSlot == store.IndexSlot && load.KeyType == store.KeyType));
    }

    private static ExecutionBlock Inspect(string query) =>
        InstanceCreator
            .CompileForInspection(query, Guid.NewGuid().ToString(), new TestSchemaProvider(), new TestsLoggerResolver())
            .ExecutionPlan!.Body;
}
