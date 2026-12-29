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
    private const string Expand = From + " cross apply b.Items x";
    private const string Totals = "select Count(*) as Hits, Sum(ToInt64(x.Key)) as Total";

    [TestMethod]
    [DataRow(QueryInstrumentationMode.Disabled)]
    [DataRow(QueryInstrumentationMode.Full)]
    public void ReductionDropsEntireMalformedBatchAndResetsBetweenRuns(QueryInstrumentationMode mode)
    {
        const string query = Definition + Totals + ", Sum(ToInt64(Length(x.Payload))) as SizeSum" + Expand;
        var provider = LibraryExecutionFixture.CreateProvider<BufferFlowEntity, BufferFlowLibrary>([
            new() { Content = [0, 1, 1, 9, 0, 2, 2, 7, 8, 0, 3, 0] },
            new() { Content = [] },
            new() { Content = [0, 9, 0, 0, 10, 1] },
            new() { Content = [255, 255, 1, 7] },
        ]);
        var options = new CompilationOptions(usePrimitiveTypeValidation: false).WithInstrumentationMode(mode);
        var tolerant = query.Replace("Interpret<", "TryInterpret<");
        var inspection = InstanceCreator.CompileForInspection(
            tolerant,
            Guid.NewGuid().ToString(),
            provider,
            new TestsLoggerResolver(),
            options
        );
        StringAssert.Contains(inspection.OptimizedPhysicalPlanText, "binary batch reduction: Key, N");
        StringAssert.Contains(inspection.GeneratedCSharpCode, ".__MusoqBatchRows");
        Assert.IsFalse(inspection.GeneratedCSharpCode.Contains("__item.Payload ="));
        using var run = InstanceCreator.CompileForExecution(
            tolerant,
            Guid.NewGuid().ToString(),
            provider,
            new TestsLoggerResolver(),
            options
        );
        for (var pass = 0; pass < 2; pass++)
        {
            var row = run.Run().Single();
            Assert.AreEqual(4L, row.GetValue<long>(0));
            Assert.AreEqual(5L, row.GetValue<long?>(1));
            Assert.AreEqual(4L, row.GetValue<long?>(2));
        }
        using var strict = InstanceCreator.CompileForExecution(
            query,
            Guid.NewGuid().ToString(),
            provider,
            new TestsLoggerResolver(),
            options
        );
        Assert.Throws<ParseException>(() => strict.Run().ToArray());
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void EmptyReductionMatchesMaterializedGroupSemantics(bool tolerant)
    {
        var provider = LibraryExecutionFixture.CreateProvider<BufferFlowEntity, BufferFlowLibrary>([
            new() { Content = tolerant ? [0, 3, 1] : [] },
        ]);
        var options = new CompilationOptions(usePrimitiveTypeValidation: false);
        var query = Definition + Totals + (tolerant ? Expand.Replace("Interpret<", "TryInterpret<") : Expand);
        using var run = InstanceCreator.CompileForExecution(
            query,
            Guid.NewGuid().ToString(),
            provider,
            new TestsLoggerResolver(),
            options
        );
        using var baseline = InstanceCreator.CompileForExecution(
            query + " with ordinality",
            Guid.NewGuid().ToString(),
            provider,
            new TestsLoggerResolver(),
            options
        );
        var actual = run.Run().Select(r => (r.GetValue<long>(0), r.GetValue<long?>(1))).ToArray();
        CollectionAssert.AreEqual(
            baseline.Run().Select(r => (r.GetValue<long>(0), r.GetValue<long?>(1))).ToArray(),
            actual
        );
    }

    [TestMethod]
    [DataRow(" with ordinality")]
    [DataRow(" where x.Key > 1")]
    public void UnsupportedExpansionRetainsMaterialization(string clause)
    {
        var provider = LibraryExecutionFixture.CreateProvider<BufferFlowEntity, BufferFlowLibrary>([
            new() { Content = [0, 2, 0] },
        ]);
        var options = new CompilationOptions(usePrimitiveTypeValidation: false);
        var query = Definition + Totals + Expand + clause;
        var inspection = InstanceCreator.CompileForInspection(
            query,
            Guid.NewGuid().ToString(),
            provider,
            new TestsLoggerResolver(),
            options
        );
        Assert.IsFalse(inspection.OptimizedPhysicalPlanText.Contains("binary batch reduction"));
        using var run = InstanceCreator.CompileForExecution(
            query,
            Guid.NewGuid().ToString(),
            provider,
            new TestsLoggerResolver(),
            options
        );
        Assert.AreEqual(2L, run.Run().Single().GetValue<long?>(1));
    }
}
