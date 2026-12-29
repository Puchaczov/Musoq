using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Linq;
using System.Threading;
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
    private static readonly string TolerantTotals = Definition + Totals + Expand.Replace("Interpret<", "TryInterpret<");

    [TestMethod]
    [DataRow(QueryInstrumentationMode.Disabled)]
    [DataRow(QueryInstrumentationMode.Full)]
    public void RejectedBatchesKeepOnlyThePrivateReader(QueryInstrumentationMode mode)
    {
        var large = Enumerable.Repeat(new byte[] { 0, 3, 0 }, 64).SelectMany(bytes => bytes).ToArray();
        var provider = LibraryExecutionFixture.CreateProvider<BufferFlowEntity, BufferFlowLibrary>([
            new() { Content = [1] },
            new() { Content = [0, 9] },
            new() { Content = large },
            new() { Content = [0, 8, 0, 0, 9, 2, 1] },
            new() { Content = [.. large, 0, 4, 0] },
            new() { Content = [] },
            new() { Content = [255, 254, 0] },
            new() { Content = [0, 8, 1] },
        ]);
        var options = new CompilationOptions(usePrimitiveTypeValidation: false)
            .WithInstrumentationMode(mode)
            .WithInterpretationLimits(new InterpretationExecutionLimits(64));
        var inspection = InstanceCreator.CompileForInspection(
            TolerantTotals,
            Guid.NewGuid().ToString(),
            provider,
            new TestsLoggerResolver(),
            options
        );
        Assert.Contains("retain reader on failure", inspection.ExecutionPlanText);
        Assert.Contains("ReaderBuffer ??= new ", inspection.GeneratedCSharpCode);
        Assert.DoesNotContain("ReaderBuffer = xRows;", inspection.GeneratedCSharpCode);

        using var run = InstanceCreator.CompileForExecution(
            TolerantTotals,
            Guid.NewGuid().ToString(),
            provider,
            new TestsLoggerResolver(),
            options
        );
        CheckTotals();
        var outcomes = new ConcurrentQueue<int>();
        using (var activity = new Activity("Observe consecutive failures").Start())
        {
            activity.SetCustomProperty(
                "Musoq.InterpretationAttempt.v1",
                new Action<string, string, int>((_, _, code) => outcomes.Enqueue(code))
            );
            CheckTotals();
        }

        var truncated = (int)ParseErrorCode.InsufficientData;
        var limit = (int)ParseErrorCode.MaxIterationsExceeded;
        CollectionAssert.AreEqual(
            new[] { truncated, truncated, 0, truncated, limit, 0, 0, truncated },
            outcomes.ToArray()
        );
        CheckTotals();

        void CheckTotals()
        {
            var row = run.Run().Single();
            Assert.AreEqual(65L, row.GetValue<long>(0));
            Assert.AreEqual(190L, row.GetValue<long?>(1));
        }
    }

    [TestMethod]
    public void CancellationDuringFailedReadsDoesNotAffectNextExecution()
    {
        var bad = new BufferFlowEntity { Content = [0, 9, 2, 1] };
        var rows = Enumerable.Repeat(bad, 4096).Append(new BufferFlowEntity { Content = [0, 5, 0] }).ToArray();
        var provider = LibraryExecutionFixture.CreateProvider<BufferFlowEntity, BufferFlowLibrary>(rows);
        using var query = InstanceCreator.CompileForExecution(
            TolerantTotals,
            Guid.NewGuid().ToString(),
            provider,
            new TestsLoggerResolver(),
            new CompilationOptions(usePrimitiveTypeValidation: false)
        );
        using var cancellation = new CancellationTokenSource();
        using (var activity = new Activity("Cancel on rejected frame").Start())
        {
            activity.SetCustomProperty(
                "Musoq.InterpretationAttempt.v1",
                new Action<string, string, int>((_, _, _) => cancellation.Cancel())
            );
            Assert.Throws<OperationCanceledException>(() => query.Run(cancellation.Token).ToArray());
        }

        var row = query.Run().Single();
        Assert.AreEqual(1L, row.GetValue<long>(0));
        Assert.AreEqual(5L, row.GetValue<long?>(1));
    }
}
