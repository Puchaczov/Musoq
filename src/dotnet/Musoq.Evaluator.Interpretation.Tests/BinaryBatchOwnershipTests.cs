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

[TestClass]
public sealed class BinaryBatchOwnershipTests
{
    [TestMethod]
    public void StrictArraysSurviveReuseAndTruncatedInputStillFails()
    {
        const string sql =
            "binary Payload { N: byte, A: short be[N], Tail: byte[2] }; "
            + "select p.A, p.Tail from #schema.first() f cross apply Interpret<Payload>(f.Content) p";
        var first = new BufferFlowEntity { Content = [2, 0, 1, 255, 255, 5, 6] };
        var provider = LibraryExecutionFixture.CreateProvider<BufferFlowEntity, BufferFlowLibrary>([
            first,
            new() { Content = [1, 0, 2, 7, 8] },
        ]);
        var options = new CompilationOptions(usePrimitiveTypeValidation: false);
        var inspection = InstanceCreator.CompileForInspection(
            sql,
            Guid.NewGuid().ToString(),
            provider,
            new TestsLoggerResolver(),
            options
        );
        StringAssert.Contains(inspection.OptimizedPhysicalPlanText, "reusable scalar reader");
        using var run = InstanceCreator.CompileForExecution(
            sql,
            Guid.NewGuid().ToString(),
            provider,
            new TestsLoggerResolver(),
            options
        );
        using var result = run.RunTable();
        var rows = result.ToArray();
        first.Content = [2, 0, 1];
        Assert.Throws<ParseException>(() => run.Run().ToArray());
        CollectionAssert.AreEqual(new short[] { 1, -1 }, rows[0].GetValue<short[]>(0));
        CollectionAssert.AreEqual(new short[] { 2 }, rows[1].GetValue<short[]>(0));
        CollectionAssert.AreEqual(new byte[] { 5, 6 }, rows[0].GetValue<byte[]>(1));
    }

    [TestMethod]
    public void ClosedGenericArrayKeepsElementOrderAndNestedTruncation()
    {
        const string sql =
            "binary Part { Code: short le }; binary Block<T> { Items: T[3] }; "
            + "binary Packet { Content: Block<Part> }; select p.Content.Items[2].Code "
            + "from #schema.first() f cross apply Interpret<Packet>(f.Content) p";
        var value = new BufferFlowEntity { Content = [0, 0, 1, 0, 4, 1] };
        var provider = LibraryExecutionFixture.CreateProvider<BufferFlowEntity, BufferFlowLibrary>([value]);
        using var run = InstanceCreator.CompileForExecution(
            sql,
            Guid.NewGuid().ToString(),
            provider,
            new TestsLoggerResolver(),
            new CompilationOptions(usePrimitiveTypeValidation: false)
        );
        Assert.AreEqual((short)260, run.Run().Single().GetValue<short>(0));
        value.Content = [0, 0, 1, 0, 4];
        Assert.Throws<ParseException>(() => run.Run().ToArray());
    }
}
