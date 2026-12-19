using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Evaluator.Tests.Schema.Basic;
using Musoq.Evaluator.Tests.Schema.SourcePlanning;
using Musoq.Tests.Common;

namespace Musoq.Evaluator.Tests;

[CultureTestClass]
public sealed class SourceMembershipIssueRegressionTests : BasicEntityTestBase
{
    [TestMethod]
    [DataRow("(Y: 2)", "3", "")]
    [DataRow("(Y: 2), (Y: null)", "", "")]
    [DataRow("(Y: 2)", "1,2,3", " where r.Y = 0")]
    public void NullableNotIn_ShouldRespectCompletedInnerSet(string rows, string expected, string filter)
    {
        using var compiled = CreateAndRunVirtualMachine(
            $"SELECT l.X AS X FROM VALUES {{(X: 1), (X: 2), (X: 3)}} l WHERE (CASE WHEN l.X <> 1 THEN l.X ELSE NULL END) NOT IN (SELECT r.Y FROM VALUES {{{rows}}} r{filter}) ORDER BY X",
            new Dictionary<string, IEnumerable<BasicEntity>>()
        );
        using var result = compiled.RunTable(TestContext.CancellationToken);
        Assert.AreEqual(expected, string.Join(",", result.Select(row => row.GetValue<int>(0))));
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void NotIn_ShouldExecuteWithNegotiatedLayout(bool nullable)
    {
        var provider = new QueryScopedPlanningSchemaProvider(
            [new Dictionary<string, object?> { ["Id"] = 2, ["Name"] = "two" }],
            0
        )
        {
            RequireLayout = true,
        };
        var expression = nullable ? "CASE WHEN l.X <> 1 THEN l.X ELSE NULL END" : "l.X";
        using var compiled = CreateAndRunVirtualMachine(
            $"SELECT l.X AS X FROM VALUES {{(X: 1), (X: 2), (X: 3)}} l WHERE ({expression}) NOT IN (SELECT r.Id FROM #json.items() r) ORDER BY X",
            schemaProvider: provider
        );
        using var result = compiled.RunTable(TestContext.CancellationToken);
        TableMaterializationTestHelper.AssertRowsInOrder(
            result,
            nullable
                ?
                [
                    [3],
                ]
                :
                [
                    [1],
                    [3],
                ]
        );
        Assert.AreEqual(1, provider.Recorder.Requests.Count);
        Assert.IsNotEmpty(provider.Recorder.ExecutionPlans);
        foreach (var plan in provider.Recorder.ExecutionPlans)
            Assert.AreEqual("Id", plan.Properties["layout"]);
    }
}
