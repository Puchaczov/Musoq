using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Evaluator.Tests.Schema.Basic;
using PhysicalPlanPrinter = Musoq.Evaluator.IR.Physical.PhysicalPlanPrinter;

namespace Musoq.Evaluator.Tests.IR;

[global::Musoq.Tests.Common.CultureTestClass]
public sealed class PhysicalPlanTextJoinStrategyTests : BasicEntityTestBase
{
    [TestMethod]
    [DataRow("left outer join")]
    [DataRow("right outer join")]
    [DataRow("full outer join")]
    [DataRow("semi join")]
    [DataRow("anti join")]
    public void PairedRanges_ShouldUseBothBoundsAcrossJoinKinds(string join)
    {
        var items = CreateBuildItems<BasicEntity>(
            $"select a.Id from #A.Entities() a {join} #B.Entities() b on a.Id < b.Id + 2 and b.Id < a.Id + 2"
        );
        Assert.Contains("[paired:", PhysicalPlanPrinter.Print(items.RequirePhysicalPlan()));
    }

    [TestMethod]
    public void PartitionedJoin_ShouldChooseBothBoundsAndEqualityKey()
    {
        var items = CreateBuildItems<BasicEntity>(
            "select a.Id from #A.Entities() a inner join #B.Entities() b on a.City = b.City and a.Id < b.Id + 2 and b.Id < a.Id + 2"
        );
        var plan = PhysicalPlanPrinter.Print(items.RequirePhysicalPlan());
        Assert.Contains("[paired:", plan);
        Assert.Contains("a.City", plan);
    }

    [TestMethod]
    public void NullablePointAndNonNullableBounds_ShouldUseNullableIndex()
    {
        var items = CreateBuildItems<BasicEntity>(
            "select a.Id from #A.Entities() a inner join #B.Entities() b on a.NullableValue < b.Id + 2 and b.Id < a.NullableValue + 2"
        );
        Assert.Contains("[paired:", PhysicalPlanPrinter.Print(items.RequirePhysicalPlan()));
    }

    [TestMethod]
    [DataRow("(a.Id,a.Id+2) overlaps (b.Id,b.Id+2)")]
    [DataRow("a.City=b.City and (b.Id,b.Id+2) overlaps (a.Id,a.Id+2)")]
    public void NativeOverlap_ShouldIndexBothBounds(string condition)
    {
        var items = CreateBuildItems<BasicEntity>(
            $"select a.Id from #A.Entities() a inner join #B.Entities() b on {condition}"
        );
        Assert.Contains("PairedRange", items.RequirePlanningText());
        Assert.Contains("Indexed", items.RequirePlanningText());
    }

    [TestMethod]
    [DataRow("a.Id between b.Id and b.Id+1")]
    [DataRow("b.Id between a.Id and a.Id+1")]
    [DataRow("a.City=b.City and a.Id between b.Id and b.Id+1")]
    [DataRow("a.Id <= b.Id and a.Id+6 >= b.Id+3")]
    [DataRow("a.Id >= b.Id-5 and a.Id <= b.Id+5")]
    public void InclusiveComparisons_ShouldUseBothRangeKeys(string condition)
    {
        var items = CreateBuildItems<BasicEntity>(
            $"select a.Id from #A.Entities() a inner join #B.Entities() b on {condition}"
        );
        var plan = PhysicalPlanPrinter.Print(items.RequirePhysicalPlan());
        Assert.Contains("[paired:", plan);
        Assert.Contains(">=", plan);
        Assert.Contains("<=", plan);
    }

    [TestMethod]
    public void InnerJoinWithTwoRanges_ShouldCarryBothKeysIntoPhysicalPlan()
    {
        var items = CreateBuildItems<BasicEntity>(
            "select a.Id from #A.Entities() a inner join #B.Entities() b on a.Id < b.Id + 2 and b.Id <= a.Id + 3"
        );
        Assert.Contains("[paired:", PhysicalPlanPrinter.Print(items.RequirePhysicalPlan()));
    }

    [TestMethod]
    public void PairedCondition_ShouldExplainBoundsPartitionAndResidual()
    {
        var items = CreateBuildItems<BasicEntity>(
            "select a.Id from #A.Entities() a inner join #B.Entities() b on a.City = b.City and a.Id < b.Id + 2 and b.Id <= a.Id + 3"
        );
        var text = items.RequirePlanningText();
        Assert.Contains("PairedRange", text);
        Assert.Contains("upper exclusive", text);
        Assert.Contains("lower inclusive", text);
        Assert.Contains("a.City = b.City", text);
        Assert.Contains("residual", text);
    }

    [TestMethod]
    public void UnsafeRangeEndpoint_ShouldExplainWhyEarlyEvaluationIsRejected()
    {
        var items = CreateBuildItems<BasicEntity>(
            "select a.Id from #A.Entities() a inner join #B.Entities() b on a.Id < b.Id and b.Id < 100 / a.Id"
        );
        Assert.Contains("Early evaluation is unsafe", items.RequirePlanningText());
    }

    [TestMethod]
    public void SingleRange_ShouldKeepExistingDiagnostics()
    {
        var items = CreateBuildItems<BasicEntity>(
            "select a.Id from #A.Entities() a inner join #B.Entities() b on a.Id < b.Id"
        );
        Assert.DoesNotContain("PairedRange", items.RequirePlanningText());
    }

    [TestMethod]
    public void Print_WhenInnerEquiJoinQuery_ShouldMatchReadableSnapshot()
    {
        var buildItems = CreateBuildItems<BasicEntity>(
            "select a.Name, b.City from #A.Entities() a join #B.Entities() b on a.Id = b.Id"
        );

        var planText = PhysicalPlanPrinter.Print(buildItems.RequirePhysicalPlan());

        PlanTextAssertions.AreEqual(
            PlanTextAssertions.FromLines(
                "PhysicalMultiStatement",
                "  PhysicalProject [a.Name as a.Name, b.City as b.City]",
                "    PhysicalHashJoin [Inner] [build: b.Id] [probe: a.Id]",
                "      PhysicalSchemaScan [#A.Entities() as a]",
                "      PhysicalSchemaScan [#B.Entities() as b]",
                "  PhysicalProject [a.Name as Name, b.City as City]",
                "    PhysicalCteRef [ab as ab]"
            ),
            planText
        );
    }

    [TestMethod]
    public void PlanningText_WhenHashJoinBuildHasHiddenKeyPayload_ShouldShowAppliedRowWidthPruning()
    {
        var buildItems = CreateBuildItems<BasicEntity>(
            "select a.Name, b.City from #A.Entities() a join #B.Entities() b on a.Id = b.Id"
        );

        var planningText = buildItems.RequirePlanningText();

        Assert.Contains("pruning: hash-join-build:0 HashJoinBuild -> Applied", planningText);
        Assert.Contains("pruned: b.Id", planningText);
        Assert.Contains("retained: a.Name, b.City", planningText);
        Assert.Contains("HashJoinBuild row-width pruning drops build-side payload columns", planningText);
    }

    [TestMethod]
    public void PlanningText_WhenCrossJoinUsesNestedLoop_ShouldReportCardinalityRiskDiagnostic()
    {
        var buildItems = CreateBuildItems<BasicEntity>(
            "select a.Name, b.Name from #A.Entities() a cross join #B.Entities() b"
        );

        var planningText = buildItems.RequirePlanningText();

        Assert.Contains("JoinStrategy [NestedLoopCardinalityRisk] Cross ->", planningText);
    }

    [TestMethod]
    public void Print_WhenRightOuterJoinQuery_ShouldMatchReadableSnapshot()
    {
        var buildItems = CreateBuildItems<BasicEntity>(
            "select a.Name, b.Name from #A.Entities() a right outer join #B.Entities() b on a.Id = b.Id"
        );

        var planText = PhysicalPlanPrinter.Print(buildItems.RequirePhysicalPlan());

        PlanTextAssertions.AreEqual(
            PlanTextAssertions.FromLines(
                "PhysicalMultiStatement",
                "  PhysicalProject [a.Name as a.Name, b.Name as b.Name]",
                "    PhysicalHashJoin [RightOuter] [build: a.Id] [probe: b.Id]",
                "      PhysicalSchemaScan [#A.Entities() as a]",
                "      PhysicalSchemaScan [#B.Entities() as b]",
                "  PhysicalProject [a.Name as Name, b.Name as Name]",
                "    PhysicalCteRef [ab as ab]"
            ),
            planText
        );
    }

    [TestMethod]
    public void Print_WhenFullOuterEquiJoinQuery_ShouldUseHashJoin()
    {
        var buildItems = CreateBuildItems<BasicEntity>(
            "select a.Name, b.Name from #A.Entities() a full outer join #B.Entities() b on a.Id = b.Id"
        );

        var planText = PhysicalPlanPrinter.Print(buildItems.RequirePhysicalPlan());

        Assert.Contains(
            "Hash join selected because at least one equi key pair was found.",
            buildItems.RequirePlanningText()
        );
        PlanTextAssertions.AreEqual(
            PlanTextAssertions.FromLines(
                "PhysicalMultiStatement",
                "  PhysicalProject [a.Name as a.Name, b.Name as b.Name]",
                "    PhysicalHashJoin [FullOuter] [build: b.Id] [probe: a.Id]",
                "      PhysicalSchemaScan [#A.Entities() as a]",
                "      PhysicalSchemaScan [#B.Entities() as b]",
                "  PhysicalProject [a.Name as Name, b.Name as Name]",
                "    PhysicalCteRef [ab as ab]"
            ),
            planText
        );
    }

    [TestMethod]
    public void Print_WhenNonEquiJoinQuery_ShouldMatchReadableSnapshot()
    {
        var buildItems = CreateBuildItems<BasicEntity>(
            "select a.Name, b.Name from #A.Entities() a join #B.Entities() b on a.Population > b.Population"
        );

        var planText = PhysicalPlanPrinter.Print(buildItems.RequirePhysicalPlan());

        PlanTextAssertions.AreEqual(
            PlanTextAssertions.FromLines(
                "PhysicalMultiStatement",
                "  PhysicalProject [a.Name as a.Name, b.Name as b.Name]",
                "    PhysicalSortMergeJoin [Inner] [left: a.Population] [right: b.Population] [op: >] [residual: (a.Population > b.Population)]",
                "      PhysicalSchemaScan [#A.Entities() as a]",
                "      PhysicalSchemaScan [#B.Entities() as b]",
                "  PhysicalProject [a.Name as Name, b.Name as Name]",
                "    PhysicalCteRef [ab as ab]"
            ),
            planText
        );
    }

    [TestMethod]
    public void Print_WhenAsofJoinQuery_ShouldMatchReadableSnapshot()
    {
        var buildItems = CreateBuildItems<BasicEntity>(
            "select a.Name, b.Name from #A.Entities() a asof join #B.Entities() b on a.Country = b.Country and a.Population >= b.Population"
        );

        var planText = PhysicalPlanPrinter.Print(buildItems.RequirePhysicalPlan());

        PlanTextAssertions.AreEqual(
            PlanTextAssertions.FromLines(
                "PhysicalMultiStatement",
                "  PhysicalProject [a.Name as a.Name, b.Name as b.Name]",
                "    PhysicalNestedLoopJoin [AsofInner] [((a.Country = b.Country) AND (a.Population >= b.Population))]",
                "      PhysicalSchemaScan [#A.Entities() as a]",
                "      PhysicalSchemaScan [#B.Entities() as b]",
                "  PhysicalProject [a.Name as Name, b.Name as Name]",
                "    PhysicalCteRef [ab as ab]"
            ),
            planText
        );
    }

    [TestMethod]
    public void Print_WhenSemiJoinQuery_ShouldMatchReadableSnapshot()
    {
        var buildItems = CreateBuildItems<BasicEntity>(
            "select a.Name from #A.Entities() a semi join #B.Entities() b on a.Id = b.Id"
        );

        var planText = PhysicalPlanPrinter.Print(buildItems.RequirePhysicalPlan());

        PlanTextAssertions.AreEqual(
            PlanTextAssertions.FromLines(
                "PhysicalMultiStatement",
                "  PhysicalProject [a.Name as Name]",
                "    PhysicalHashJoin [LeftSemi] [build: b.Id] [probe: a.Id]",
                "      PhysicalSchemaScan [#A.Entities() as a]",
                "      PhysicalSchemaScan [#B.Entities() as b]"
            ),
            planText
        );
    }

    [TestMethod]
    public void Print_WhenAntiJoinQuery_ShouldMatchReadableSnapshot()
    {
        var buildItems = CreateBuildItems<BasicEntity>(
            "select a.Name from #A.Entities() a anti join #B.Entities() b on a.Id = b.Id"
        );

        var planText = PhysicalPlanPrinter.Print(buildItems.RequirePhysicalPlan());

        PlanTextAssertions.AreEqual(
            PlanTextAssertions.FromLines(
                "PhysicalMultiStatement",
                "  PhysicalProject [a.Name as Name]",
                "    PhysicalHashJoin [LeftAntiSemi] [build: b.Id] [probe: a.Id]",
                "      PhysicalSchemaScan [#A.Entities() as a]",
                "      PhysicalSchemaScan [#B.Entities() as b]"
            ),
            planText
        );
    }

    [TestMethod]
    public void Print_WhenCrossJoinQuery_ShouldMatchReadableSnapshot()
    {
        var buildItems = CreateBuildItems<BasicEntity>(
            "select a.Name, b.City from #A.Entities() a cross join #B.Entities() b"
        );

        var planText = PhysicalPlanPrinter.Print(buildItems.RequirePhysicalPlan());

        Assert.Contains(
            "CROSS JOIN semantics require nested-loop Cartesian evaluation.",
            buildItems.RequirePlanningText()
        );
        PlanTextAssertions.AreEqual(
            PlanTextAssertions.FromLines(
                "PhysicalMultiStatement",
                "  PhysicalProject [a.Name as a.Name, b.City as b.City]",
                "    PhysicalNestedLoopJoin [Cross] [TRUE]",
                "      PhysicalSchemaScan [#A.Entities() as a]",
                "      PhysicalSchemaScan [#B.Entities() as b]",
                "  PhysicalProject [a.Name as Name, b.City as City]",
                "    PhysicalCteRef [ab as ab]"
            ),
            planText
        );
    }
}
