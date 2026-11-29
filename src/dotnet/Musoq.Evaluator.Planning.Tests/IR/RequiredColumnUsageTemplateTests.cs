using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Evaluator.IR.Bindings;
using Musoq.Evaluator.IR.Expressions;
using Musoq.Evaluator.IR.Logical.Nodes;
using Musoq.Evaluator.IR.Planning;

namespace Musoq.Evaluator.Tests.IR;

[TestClass]
public sealed class RequiredColumnUsageTemplateTests
{
    [TestMethod]
    public void RequiredColumnTemplate_WithMatchingInputs_ShouldReturnIndependentUsageArrays()
    {
        var template = new RequiredColumnUsageTemplate();
        var first = template.Resolve(CreatePlan("Value", typeof(int)), CancellationToken.None, null);
        template.Seal();
        var phases = new List<string>();

        first.UsagesBySourceId["scope"][0] = first.UsagesBySourceId["scope"][0] with { ColumnName = "changed" };
        var second = template.Resolve(CreatePlan("Value", typeof(int)), CancellationToken.None, Measure(phases));

        Assert.AreEqual("Value", second.UsagesBySourceId["scope"].Single().ColumnName);
        CollectionAssert.Contains(phases, "semantic.column-usage-copy");
    }

    [TestMethod]
    public void RequiredColumnTemplate_WhenCurrentSchemaChanges_ShouldBuildNewUsageFacts()
    {
        var template = new RequiredColumnUsageTemplate();
        template.Resolve(CreatePlan("Value", typeof(int)), CancellationToken.None, null);
        template.Seal();
        var phases = new List<string>();

        var changed = template.Resolve(CreatePlan("value", typeof(long)), CancellationToken.None, Measure(phases));

        Assert.AreEqual("value", changed.UsagesBySourceId["scope"].Single().ColumnName);
        CollectionAssert.Contains(phases, "semantic.column-usage-build");
        CollectionAssert.DoesNotContain(phases, "semantic.column-usage-copy");
    }

    private static ProjectNode CreatePlan(string name, Type type) =>
        new(
            [new ProjectedField("Result", new ColumnRef("data", name, type), 0)],
            new SchemaScanNode(
                "fixture",
                "rows",
                [],
                "data",
                new OutputSchema([new ColumnSchema(name, type, 0)]),
                "scope"
            )
        );

    private static Func<string, IDisposable> Measure(List<string> phases) =>
        name =>
        {
            phases.Add(name);
            return new Phase();
        };

    private sealed class Phase : IDisposable
    {
        public void Dispose() { }
    }
}
