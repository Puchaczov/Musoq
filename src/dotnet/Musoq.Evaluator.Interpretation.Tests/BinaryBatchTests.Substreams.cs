using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter;
using Musoq.Evaluator.Tests.Components;
using Musoq.Evaluator.Tests.Fixtures;
using Musoq.Evaluator.Tests.Schema.LibraryExecution;
using Musoq.Runtime;
using Musoq.Schema.Interpreters;

namespace Musoq.Evaluator.Tests;

public sealed partial class BinaryBatchTests
{
    [TestMethod]
    [DataRow("2", "exact", true)]
    [DataRow("3", "lax", true)]
    [DataRow("3", "exact", false)]
    [DataRow("1", "lax", false)]
    public void NestedWidthAndConsumptionGovernEligibility(string size, string mode, bool eligible)
    {
        var definition =
            "binary Child { LeftValue: byte, RightValue: byte }; binary Entry { Lead: byte, "
            + $"InnerValue: substream[{size}] as Child {mode}, Trail: byte }}; binary Batch {{ Items: Entry repeat until eof }}; ";
        var sql = definition + "select x.InnerValue.RightValue, x.Trail" + From + " cross apply b.Items x";
        byte[] content = size == "2" ? [0, 1, 2, 3, 4, 5, 6, 7] : [0, 1, 2, 9, 3, 4, 5, 6, 9, 7];
        var provider = LibraryExecutionFixture.CreateProvider<BufferFlowEntity, BufferFlowLibrary>([
            new() { Content = content },
        ]);
        var options = new CompilationOptions(usePrimitiveTypeValidation: false);
        var inspection = InstanceCreator.CompileForInspection(
            sql,
            Guid.NewGuid().ToString(),
            provider,
            new TestsLoggerResolver(),
            options
        );
        Assert.AreEqual(
            eligible,
            inspection.OptimizedPhysicalPlanText.Contains("owned binary batch"),
            inspection.OptimizedPhysicalPlanText
        );
        using var run = InstanceCreator.CompileForExecution(
            sql,
            Guid.NewGuid().ToString(),
            provider,
            new TestsLoggerResolver(),
            options
        );
        if (!eligible)
        {
            Assert.Throws<ParseException>(() => run.Run().ToArray());
            return;
        }
        var rows = run.Run().ToArray();
        CollectionAssert.AreEqual(new byte[] { 2, 6 }, rows.Select(row => row.GetValue<byte>(0)).ToArray());
        CollectionAssert.AreEqual(new byte[] { 3, 7 }, rows.Select(row => row.GetValue<byte>(1)).ToArray());
    }
}
