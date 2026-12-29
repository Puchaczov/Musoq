using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter;
using Musoq.Evaluator.Tests.Components;
using Musoq.Evaluator.Tests.Fixtures;
using Musoq.Evaluator.Tests.Schema.LibraryExecution;

namespace Musoq.Evaluator.Tests;

[TestClass]
public sealed class BinaryProjectionReaderTests
{
    [TestMethod]
    [DataRow("Interpret<Word>(f.Content)", 258)]
    [DataRow("InterpretAt<Word>(f.Content, 1)", 515)]
    public void StrictProjection_UsesFreshStorageAndPreservesEarlierRows(string call, int expected)
    {
        var sql = $"binary Word {{ Code: short be }}; select p.Code from #schema.first() f cross apply {call} p";
        var first = new BufferFlowEntity();
        var provider = LibraryExecutionFixture.CreateProvider<BufferFlowEntity, BufferFlowLibrary>([
            first,
            new BufferFlowEntity { Content = [9, 9, 9] },
        ]);
        var options = new CompilationOptions(usePrimitiveTypeValidation: false);
        var inspection = InstanceCreator.CompileForInspection(
            sql,
            Guid.NewGuid().ToString(),
            provider,
            new TestsLoggerResolver(),
            options
        );
        StringAssert.Contains(inspection.PhysicalPlanText, "fresh binary result");
        StringAssert.Contains(inspection.GeneratedCSharpCode, ".__MusoqReadFresh(");

        using var query = InstanceCreator.CompileForExecution(
            sql,
            Guid.NewGuid().ToString(),
            provider,
            new TestsLoggerResolver(),
            options
        );
        using var initial = query.RunTable();
        var rows = initial.ToArray();
        first.Content = [4, 4, 4];
        using var second = query.RunTable();
        CollectionAssert.AreEquivalent(
            new short[] { 1028, 2313 },
            second.Select(row => row.GetValue<short>(0)).ToArray()
        );
        CollectionAssert.AreEquivalent(
            new short[] { (short)expected, 2313 },
            rows.Select(row => row.GetValue<short>(0)).ToArray()
        );
    }

    [TestMethod]
    public void PackedScalarRows_AreCopiedBeforeReaderReuse()
    {
        const string sql =
            "binary Packed { ModeCode: bits[3], Code: bits[11], _: align[8] }; "
            + "select p.Code from #schema.first() f cross apply Interpret<Packed>(f.Content) p";
        var provider = LibraryExecutionFixture.CreateProvider<BufferFlowEntity, BufferFlowLibrary>([
            new() { Content = [8, 0] },
            new() { Content = [16, 1] },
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
        StringAssert.Contains(inspection.GeneratedCSharpCode, "ReaderBuffer");
        using var query = InstanceCreator.CompileForExecution(
            sql,
            Guid.NewGuid().ToString(),
            provider,
            new TestsLoggerResolver(),
            options
        );
        for (var i = 0; i < 2; i++)
            CollectionAssert.AreEqual(new ushort[] { 1, 34 }, query.Run().Select(r => r.GetValue<ushort>(0)).ToArray());
    }

    [TestMethod]
    public void StrictNestedRead_PreservesExactSubstreamAndTrailingField()
    {
        const string sql = """
            binary Pair { A: byte, B: byte };
            binary Envelope { Prefix: byte, Data: substream[2] as Pair exact, Suffix: byte };
            select e.Data.B, e.Suffix from #schema.first() f cross apply Interpret<Envelope>(f.Content) e
            """;
        using var query = InstanceCreator.CompileForExecution(
            sql,
            Guid.NewGuid().ToString(),
            LibraryExecutionFixture.CreateProvider<BufferFlowEntity, BufferFlowLibrary>([new()]),
            new TestsLoggerResolver(),
            new CompilationOptions(usePrimitiveTypeValidation: false)
        );
        using var output = query.RunTable();
        var row = output.Single();
        Assert.AreEqual((byte)3, row.GetValue<byte>(0));
        Assert.AreEqual((byte)4, row.GetValue<byte>(1));
    }

    [TestMethod]
    public void TolerantRead_KeepsTheStatusProtocolForTruncatedInput()
    {
        const string sql =
            "binary Word { Code: short be }; select p.Code from #schema.first() f outer apply TryInterpret<Word>(f.Content) p";
        var provider = LibraryExecutionFixture.CreateProvider<BufferFlowEntity, BufferFlowLibrary>([
            new() { Content = [1] },
        ]);
        var options = new CompilationOptions(usePrimitiveTypeValidation: false);
        var inspection = InstanceCreator.CompileForInspection(
            sql,
            Guid.NewGuid().ToString(),
            provider,
            new TestsLoggerResolver(),
            options
        );
        Assert.IsFalse(inspection.PhysicalPlanText.Contains("fresh binary result", StringComparison.Ordinal));
        using var query = InstanceCreator.CompileForExecution(
            sql,
            Guid.NewGuid().ToString(),
            provider,
            new TestsLoggerResolver(),
            options
        );
        using var result = query.RunTable();
        Assert.IsNull(result.Single().GetValue<short?>(0));
    }
}
