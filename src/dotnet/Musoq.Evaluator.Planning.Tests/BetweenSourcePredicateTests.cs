using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter;
using Musoq.Evaluator.Tests.Schema.Basic;
using Musoq.Evaluator.Tests.Schema.SourcePlanning;
using Musoq.Schema.Optimization;

namespace Musoq.Evaluator.Tests;

[global::Musoq.Tests.Common.CultureTestClass]
public sealed class BetweenSourcePredicateTests : BasicEntityTestBase
{
    private const string Prefix = "select a.Id from #sp.items() a where ";
    private const string Range = "a.Opt between 5 and 20";
    private const string Bounds = "a.Opt >= 5 and a.Opt <= 20";
    private static readonly SourcePlanningEntity[] Rows = new int?[] { null, 20, 5, null, -5, 15, 0, 25 }
        .Select((value, i) => new SourcePlanningEntity { Id = i + 1, Opt = value })
        .ToArray();

    [TestMethod]
    [DataRow(SourcePlanningMode.AcceptPredicate, 3)]
    [DataRow(SourcePlanningMode.AcceptFirstPredicate, 4)]
    [DataRow(SourcePlanningMode.RejectAll, 8)]
    public void NullableRangeOffersTheSameInclusiveBoundsAsExplicitComparisons(SourcePlanningMode mode, int transferred)
    {
        var actual = Execute(Range, mode);
        var control = Execute(Bounds, mode);
        CollectionAssert.AreEqual(new[] { 2, 3, 6 }, actual.Ids);
        CollectionAssert.AreEqual(control.Ids, actual.Ids);
        var request = actual.Recorder.Requests.Single();
        Assert.IsTrue(
            request.Predicate
                is SourcePredicateLogical
                {
                    Operator: SourcePredicateLogicalOperator.And,
                    Left: SourcePredicateComparison { Operator: SourcePredicateComparisonOperator.GreaterOrEqual },
                    Right: SourcePredicateComparison { Operator: SourcePredicateComparisonOperator.LessOrEqual }
                }
        );
        Assert.AreEqual(control.Recorder.Requests.Single().Predicate, request.Predicate);
        Assert.AreEqual(
            control.Recorder.ExecutionPlans.Single().AcceptedPredicate,
            actual.Recorder.ExecutionPlans.Single().AcceptedPredicate
        );
        Assert.AreEqual(transferred, actual.Recorder.SourceRowsProduced);
        Assert.AreEqual(transferred, control.Recorder.SourceRowsProduced);
    }

    [TestMethod]
    [DataRow(SourcePlanningMode.AcceptPredicate)]
    [DataRow(SourcePlanningMode.AcceptFirstPredicate)]
    [DataRow(SourcePlanningMode.RejectAll)]
    public void ReversedBoundsKeepEmptyResults(SourcePlanningMode mode)
    {
        var actual = Execute("a.Opt between 20 and 5", mode);
        Assert.IsEmpty(actual.Ids);
        Assert.IsInstanceOfType<SourcePredicateLogical>(actual.Recorder.Requests.Single().Predicate);
    }

    [TestMethod]
    [DataRow("a.Opt + 1 between 5 and 20")]
    [DataRow("a.Opt between a.Id and 20")]
    [DataRow("a.Opt not between 5 and 20")]
    [DataRow("a.Opt between null and 20")]
    [DataRow("a.Opt between 5 and 20.5")]
    [DataRow("100 / a.Id between 5 and 20")]
    public void UnsupportedRangeStaysInCore(string predicate)
    {
        var actual = Execute(predicate, SourcePlanningMode.AcceptPredicate);
        Assert.IsNull(actual.Recorder.Requests.Single().Predicate);
        Assert.IsNull(actual.Recorder.ExecutionPlans.Single().AcceptedPredicate);
        Assert.AreEqual(8, actual.Recorder.SourceRowsProduced);
    }

    [TestMethod]
    [DataRow(SourcePlanningMode.AcceptPredicate, false)]
    [DataRow(SourcePlanningMode.AcceptFirstPredicate, true)]
    [DataRow(SourcePlanningMode.RejectAll, true)]
    public void OnlyFullAcceptanceRemovesTheCoreFilter(SourcePlanningMode mode, bool retained)
    {
        var result = InstanceCreator.CompileForInspection(
            Prefix + Range,
            System.Guid.NewGuid().ToString(),
            SourcePlanningSchemaProvider.CreateSingle(mode, Rows),
            LoggerResolver,
            TestCompilationOptions
        );
        Assert.Contains("offered: (a.Opt >= 5), (a.Opt <= 20)", result.PlanningText);
        Assert.AreEqual(retained, result.PhysicalPlanText.Contains("PhysicalFilter", System.StringComparison.Ordinal));
    }

    [TestMethod]
    public void PartialAcceptanceKeepsOnlyTheUpperBoundInCore()
    {
        var result = InstanceCreator.CompileForInspection(
            Prefix + Range,
            System.Guid.NewGuid().ToString(),
            SourcePlanningSchemaProvider.CreateSingle(SourcePlanningMode.AcceptFirstPredicate, Rows),
            LoggerResolver,
            TestCompilationOptions
        );
        Assert.Contains("accepted: (a.Opt >= 5)", result.PlanningText);
        Assert.Contains("Core filter: (a.Opt <= 20)", result.PlanningText);
    }

    [TestMethod]
    public void ParameterBoundRemainsInCore()
    {
        var provider = SourcePlanningSchemaProvider.CreateSingle(SourcePlanningMode.AcceptPredicate, Rows);
        using var compiled = CreateAndRunVirtualMachine(
            "param(min: int = 5) " + Prefix + "a.Opt between $min and 20",
            schemaProvider: provider
        );
        var ids = compiled.RunTable().Select(row => (int)row.ReadValue(0)!).Order().ToArray();
        CollectionAssert.AreEqual(new[] { 2, 3, 6 }, ids);
        Assert.IsNull(provider.Requests.Single().Predicate);
        Assert.IsNull(provider.ExecutionPlans.Single().AcceptedPredicate);
    }

    private (int[] Ids, SourcePlanningRecorder Recorder) Execute(string predicate, SourcePlanningMode mode)
    {
        var provider = SourcePlanningSchemaProvider.CreateSingle(mode, Rows);
        using var compiled = CreateAndRunVirtualMachine(Prefix + predicate, schemaProvider: provider);
        var ids = compiled.RunTable().Select(row => (int)row.ReadValue(0)!).Order().ToArray();
        return (ids, provider.Recorder);
    }
}
