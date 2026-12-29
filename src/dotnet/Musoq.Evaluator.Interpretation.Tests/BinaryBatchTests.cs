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
public sealed partial class BinaryBatchTests
{
    private const string Definition =
        "binary Entry { Key: short be, N: byte, Payload: byte[N] }; binary Batch { Items: Entry repeat until eof }; ";
    private const string From = " from #schema.first() f cross apply Interpret<Batch>(f.Content) b";
    private const string Count = "select Count(*) as Hits";

    [TestMethod]
    public void ValidationChecksEveryRecordAndRejectsLateTruncation()
    {
        byte[] valid = [1, 2, 0, 3, 4, 1, 7];
        byte[] invalid = [1, 2, 0, 3, 4, 1];
        var sql = Definition + Count + From;
        Assert.AreEqual(2L, ReadCount(sql, true, [valid, []]));
        Assert.Throws<ParseException>(() => ReadCount(sql, true, [invalid]));
        Assert.AreEqual(2L, ReadCount(sql.Replace("Interpret<", "TryInterpret<"), true, [valid, invalid, valid]));
    }

    [TestMethod]
    public void FixedRepeatsRetainIterationLimitAndEndOfInputRules()
    {
        var sql = "binary Entry { Key: short be }; binary Batch { Items: Entry repeat until eof }; " + Count + From;
        Assert.AreEqual(
            1L,
            ReadCount(
                sql,
                true,
                [
                    [1, 2, 3, 4],
                ],
                2
            )
        );
        Assert.Throws<ParseException>(() =>
            ReadCount(
                sql,
                true,
                [
                    [1, 2, 3, 4],
                ],
                1
            )
        );
        Assert.Throws<ParseException>(() =>
            ReadCount(
                sql,
                true,
                [
                    [1, 2, 3],
                ]
            )
        );
    }

    [TestMethod]
    public void ConstrainedChildrenUseNormalValidation()
    {
        var sql = Definition.Replace("N: byte", "N: byte const 1") + Count + From;
        Assert.AreEqual(
            1L,
            ReadCount(
                sql,
                false,
                [
                    [1, 2, 1, 7],
                ]
            )
        );
        Assert.Throws<ParseException>(() =>
            ReadCount(
                sql,
                false,
                [
                    [1, 2, 0],
                ]
            )
        );
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void ExpandedPayloadsOwnEveryByteAcrossRowsAndExecutions(bool tolerant)
    {
        var source = tolerant ? Expand.Replace("Interpret<", "TryInterpret<") : Expand;
        var sql = Definition + "select x.Key, x.Payload" + source;
        byte[] bytes = [1, 2, 1, 9, 255, 254, 2, 5, 6];
        var provider = LibraryExecutionFixture.CreateProvider<BufferFlowEntity, BufferFlowLibrary>([
            new() { Content = bytes },
            new() { Content = [] },
            new() { Content = tolerant ? [0, 9, 0, 1] : [] },
            new() { Content = bytes },
        ]);
        var options = new CompilationOptions(usePrimitiveTypeValidation: false);
        var inspection = InstanceCreator.CompileForInspection(
            sql,
            Guid.NewGuid().ToString(),
            provider,
            new TestsLoggerResolver(),
            options
        );
        StringAssert.Contains(inspection.OptimizedPhysicalPlanText, "owned binary batch");
        Assert.DoesNotContain("retain reader on failure", inspection.ExecutionPlanText);
        using var run = InstanceCreator.CompileForExecution(
            sql,
            Guid.NewGuid().ToString(),
            provider,
            new TestsLoggerResolver(),
            options
        );
        using var result = run.RunTable();
        var rows = result.ToArray();
        CollectionAssert.AreEqual(
            new short[] { 258, -2, 258, -2 },
            rows.Select(row => row.GetValue<short>(0)).ToArray()
        );
        var first = rows[0].GetValue<byte[]>(1);
        var second = rows[1].GetValue<byte[]>(1);
        bytes[3] = 4;
        Assert.AreEqual((byte)4, run.Run().First().GetValue<byte[]>(1)[0]);
        CollectionAssert.AreEqual(new byte[] { 9 }, first);
        CollectionAssert.AreEqual(new byte[] { 5, 6 }, second);
        first[0] = 8;
        Assert.AreEqual((byte)9, rows[2].GetValue<byte[]>(1)[0]);
    }

    private static long ReadCount(string query, bool planned, byte[][] buffers, int limit = 10000)
    {
        var provider = LibraryExecutionFixture.CreateProvider<BufferFlowEntity, BufferFlowLibrary>(
            buffers.Select(bytes => new BufferFlowEntity { Content = bytes }).ToArray()
        );
        var options = new CompilationOptions(usePrimitiveTypeValidation: false).WithInterpretationLimits(
            new InterpretationExecutionLimits(limit)
        );
        var inspection = InstanceCreator.CompileForInspection(
            query,
            Guid.NewGuid().ToString(),
            provider,
            new TestsLoggerResolver(),
            options
        );
        Assert.AreEqual(
            planned,
            inspection.OptimizedPhysicalPlanText.Contains("validate binary batch"),
            inspection.OptimizedPhysicalPlanText
        );
        using var run = InstanceCreator.CompileForExecution(
            query,
            Guid.NewGuid().ToString(),
            provider,
            new TestsLoggerResolver(),
            options
        );
        return run.Run().Single().GetValue<long>(0);
    }
}
