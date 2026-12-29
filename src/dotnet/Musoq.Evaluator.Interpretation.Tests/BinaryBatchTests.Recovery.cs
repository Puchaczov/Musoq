using System;
using System.Collections.Concurrent;
using System.Diagnostics;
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
    [DataRow("2")]
    [DataRow("N")]
    public void MetadataOnlyMatchesCompletePartialReaderAtEveryBoundary(string size)
    {
        var definition = $"binary Packet {{ Key: short be, N: byte, Payload: byte[{size}] }}; ";
        const string fields = "select b.BytesConsumed, b.ErrorField, b.IsSuccess, b.BitOffset";
        const string source = " from #schema.first() f cross apply PartialInterpret<Packet>(f.Content) b";
        var data = new byte[] { 1, 0, 2, 4, 5, 6 };
        var provider = LibraryExecutionFixture.CreateProvider<BufferFlowEntity, BufferFlowLibrary>(
            new[] { 5, 0, 1, 2, 3, 4, 5, 6 }.Select(n => new BufferFlowEntity { Content = data[..n] }).ToArray()
        );
        var options = new CompilationOptions(usePrimitiveTypeValidation: false);
        var sql = definition + fields + source;
        var full = definition + fields + ", b.ErrorMessage" + source;
        var inspection = InstanceCreator.CompileForInspection(
            sql,
            Guid.NewGuid().ToString(),
            provider,
            new TestsLoggerResolver(),
            options
        );
        StringAssert.Contains(inspection.OptimizedPhysicalPlanText, "partial binary metadata");
        using var run = InstanceCreator.CompileForExecution(
            sql,
            Guid.NewGuid().ToString(),
            provider,
            new TestsLoggerResolver(),
            options
        );
        using var baseline = InstanceCreator.CompileForExecution(
            full,
            Guid.NewGuid().ToString(),
            provider,
            new TestsLoggerResolver(),
            options
        );
        var expected = baseline
            .Run()
            .Select(r => (r.GetValue<int>(0), r.GetValue<string>(1), r.GetValue<bool>(2), r.GetValue<int>(3)))
            .ToArray();
        var actual = run.Run()
            .Select(r => (r.GetValue<int>(0), r.GetValue<string>(1), r.GetValue<bool>(2), r.GetValue<int>(3)))
            .ToArray();
        CollectionAssert.AreEqual(expected, actual);
    }

    [TestMethod]
    public void ObserverReportsOneOutcomePerBatchIncludingLateFailures()
    {
        var provider = LibraryExecutionFixture.CreateProvider<BufferFlowEntity, BufferFlowLibrary>([
            new() { Content = [0, 2, 0] },
            new() { Content = [0, 2, 1] },
            new() { Content = [0, 2, 0, 0, 2, 0] },
        ]);
        var options = new CompilationOptions(usePrimitiveTypeValidation: false).WithInterpretationLimits(
            new InterpretationExecutionLimits(1)
        );
        var sql = Definition + Totals + Expand.Replace("Interpret<", "TryInterpret<");
        using var run = InstanceCreator.CompileForExecution(
            sql,
            Guid.NewGuid().ToString(),
            provider,
            new TestsLoggerResolver(),
            options
        );
        Assert.AreEqual(2L, run.Run().Single().GetValue<long?>(1));
        var seen = new ConcurrentQueue<(string, string, int)>();
        using var activity = new Activity("Observe binary recovery").Start();
        activity.SetCustomProperty(
            "Musoq.InterpretationAttempt.v1",
            new Action<string, string, int>((op, schema, code) => seen.Enqueue((op, schema, code)))
        );
        Assert.AreEqual(2L, run.Run().Single().GetValue<long?>(1));
        CollectionAssert.AreEquivalent(
            new[]
            {
                ("TryInterpret", "Batch", 0),
                ("TryInterpret", "Batch", (int)ParseErrorCode.InsufficientData),
                ("TryInterpret", "Batch", (int)ParseErrorCode.MaxIterationsExceeded),
            },
            seen.ToArray()
        );
    }
}
