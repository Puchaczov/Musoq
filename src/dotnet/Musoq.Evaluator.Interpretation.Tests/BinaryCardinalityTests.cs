using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter;
using Musoq.Evaluator.Tests.Components;
using Musoq.Evaluator.Tests.Fixtures;
using Musoq.Evaluator.Tests.Schema.LibraryExecution;

namespace Musoq.Evaluator.Tests;

[TestClass]
public sealed class BinaryCardinalityTests
{
    private const string Definition = "binary Message { N: byte, Payload: byte[N] }; ";
    private const string From = " from #schema.first() f cross apply Interpret<Message>(f.Content) m ";

    [TestMethod]
    public void CountOnlyApply_UsesValidatedLengthWithoutReadingElements()
    {
        const string sql = Definition + "select m.N" + From + "cross apply m.Payload b";
        var provider = LibraryExecutionFixture.CreateProvider<BufferFlowEntity, BufferFlowLibrary>([
            new() { Content = [0] },
            new() { Content = [1, 4] },
            new() { Content = [3, 8, 8, 8] },
        ]);
        var options = new CompilationOptions(usePrimitiveTypeValidation: false);
        using var query = InstanceCreator.CompileForExecution(
            sql,
            Guid.NewGuid().ToString(),
            provider,
            new TestsLoggerResolver(),
            options
        );
        using var table = query.RunTable();
        CollectionAssert.AreEquivalent(new byte[] { 1, 3, 3, 3 }, table.Select(row => row.GetValue<byte>(0)).ToArray());
        var inspection = InstanceCreator.CompileForInspection(
            sql,
            Guid.NewGuid().ToString(),
            provider,
            new TestsLoggerResolver(),
            options
        );
        StringAssert.Contains(inspection.PhysicalPlanText, "Payload=Length");
    }

    [TestMethod]
    public void ExactSubstreamBeforeArray_PreservesChildAndMultiplicity()
    {
        const string sql =
            "binary Header { Number: byte }; binary Frame { H: substream[1] as Header exact, N: byte, Payload: byte[N] }; "
            + "select m.H.Number from #schema.first() f cross apply Interpret<Frame>(f.Content) m cross apply m.Payload b";
        var provider = LibraryExecutionFixture.CreateProvider<BufferFlowEntity, BufferFlowLibrary>([
            new() { Content = [7, 2, 3, 5] },
        ]);
        var options = new CompilationOptions(usePrimitiveTypeValidation: false);
        using var query = InstanceCreator.CompileForExecution(
            sql,
            Guid.NewGuid().ToString(),
            provider,
            new TestsLoggerResolver(),
            options
        );
        using var table = query.RunTable();
        CollectionAssert.AreEqual(new byte[] { 7, 7 }, table.Select(row => row.GetValue<byte>(0)).ToArray());
        var inspection = InstanceCreator.CompileForInspection(
            sql,
            Guid.NewGuid().ToString(),
            provider,
            new TestsLoggerResolver(),
            options
        );
        StringAssert.Contains(inspection.PhysicalPlanText, "Payload=Length");
    }

    [TestMethod]
    public void ElementProjection_PreservesDistinctAndRepeatedBytes()
    {
        var provider = LibraryExecutionFixture.CreateProvider<BufferFlowEntity, BufferFlowLibrary>([
            new() { Content = [3, 9, 7, 9] },
        ]);
        const string sql = Definition + "select b.Value" + From + "cross apply m.Payload b";
        using var query = InstanceCreator.CompileForExecution(
            sql,
            Guid.NewGuid().ToString(),
            provider,
            new TestsLoggerResolver(),
            new CompilationOptions(usePrimitiveTypeValidation: false)
        );
        using var table = query.RunTable();
        CollectionAssert.AreEquivalent(new byte[] { 9, 7, 9 }, table.Select(row => row.GetValue<byte>(0)).ToArray());
    }

    [TestMethod]
    public void ArrayProjection_PreservesPayloadForEveryRepetition()
    {
        var provider = LibraryExecutionFixture.CreateProvider<BufferFlowEntity, BufferFlowLibrary>([
            new() { Content = [2, 9, 7] },
        ]);
        const string sql = Definition + "select m.Payload" + From + "cross apply m.Payload b";
        using var query = InstanceCreator.CompileForExecution(
            sql,
            Guid.NewGuid().ToString(),
            provider,
            new TestsLoggerResolver(),
            new CompilationOptions(usePrimitiveTypeValidation: false)
        );
        using var table = query.RunTable();
        Assert.AreEqual(2, table.Count());
        foreach (var row in table)
            CollectionAssert.AreEqual(new byte[] { 9, 7 }, row.GetValue<byte[]>(0));
    }

    [TestMethod]
    public void TryInterpret_TruncatedArrayDoesNotProducePhantomRows()
    {
        var provider = LibraryExecutionFixture.CreateProvider<BufferFlowEntity, BufferFlowLibrary>([
            new() { Content = [3, 9, 7] },
            new() { Content = [1, 8] },
        ]);
        const string sql =
            Definition
            + "select m.N from #schema.first() f cross apply TryInterpret<Message>(f.Content) m cross apply m.Payload b";
        using var query = InstanceCreator.CompileForExecution(
            sql,
            Guid.NewGuid().ToString(),
            provider,
            new TestsLoggerResolver(),
            new CompilationOptions(usePrimitiveTypeValidation: false)
        );
        using var table = query.RunTable();
        Assert.AreEqual((byte)1, table.Single().GetValue<byte>(0));
    }

    [TestMethod]
    public void OuterApply_EmptyPayloadStillProducesOneRow()
    {
        var provider = LibraryExecutionFixture.CreateProvider<BufferFlowEntity, BufferFlowLibrary>([
            new() { Content = [0] },
        ]);
        const string sql = Definition + "select m.N" + From + "outer apply m.Payload b";
        using var query = InstanceCreator.CompileForExecution(
            sql,
            Guid.NewGuid().ToString(),
            provider,
            new TestsLoggerResolver(),
            new CompilationOptions(usePrimitiveTypeValidation: false)
        );
        using var table = query.RunTable();
        Assert.AreEqual((byte)0, table.Single().GetValue<byte>(0));
    }
}
