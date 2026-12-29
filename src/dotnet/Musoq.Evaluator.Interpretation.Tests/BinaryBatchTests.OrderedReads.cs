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
using Musoq.Schema.Optimization;

namespace Musoq.Evaluator.Tests;

public sealed partial class BinaryBatchTests
{
    private static readonly string OrderedSql = (Definition + Totals + Expand).Replace("f.Content", "f.ReadBatch()");

    [TestMethod]
    [DataRow(true, true, 4, QueryInstrumentationMode.Disabled, true)]
    [DataRow(false, true, 4, QueryInstrumentationMode.Disabled, false)]
    [DataRow(true, false, 4, QueryInstrumentationMode.Disabled, false)]
    [DataRow(true, true, 1, QueryInstrumentationMode.Disabled, false)]
    [DataRow(true, true, 4, QueryInstrumentationMode.Full, false)]
    public void ConcurrentBatchReadsRequireBothPermissions(
        bool source,
        bool function,
        int degree,
        QueryInstrumentationMode instrumentation,
        bool expected
    )
    {
        var rows = Enumerable.Range(0, 17).Select(_ => new BufferFlowEntity { Content = [0, 7, 0] }).ToArray();
        var provider = LibraryExecutionFixture.CreateProvider<BufferFlowEntity, BatchReadLibrary>(
            rows,
            source ? SourceExecutionPermissions.ConcurrentRowProcessing : SourceExecutionPermissions.None
        );
        var options = new CompilationOptions(maxDegreeOfParallelismOverride: degree).WithInstrumentationMode(
            instrumentation
        );
        var sql = function ? OrderedSql : OrderedSql.Replace("ReadBatch()", "SerialBatch()");
        var view = InstanceCreator.CompileForInspection(
            sql,
            Guid.NewGuid().ToString(),
            provider,
            new TestsLoggerResolver(),
            options
        );
        Assert.AreEqual(expected, view.ExecutionPlanText.Contains("OrderedBinaryRead"), view.ExecutionPlanText);
        Assert.AreEqual(expected, view.GeneratedCSharpCode.Contains("OrderedBinaryBatches.Read"));
        using var query = InstanceCreator.CompileForExecution(
            sql,
            Guid.NewGuid().ToString(),
            provider,
            new TestsLoggerResolver(),
            options
        );
        var result = query.Run().Single();
        Assert.AreEqual(17L, result.GetValue<long>(0));
        Assert.AreEqual(119L, result.GetValue<long?>(1));
        Assert.IsTrue(rows.All(row => row.Calls == 1));
    }

    [TestMethod]
    public void OrderedReadsRespectFailureBoundariesLimitsAndObservers()
    {
        var rows = Enumerable
            .Range(0, 160)
            .Select(i => new BufferFlowEntity
            {
                Content = (i % 4) switch
                {
                    0 => [0, 5, 0],
                    1 => [0, 2, 0, 0, 1, 1],
                    2 => [255, 254, 0],
                    _ => [],
                },
            })
            .ToArray();
        var provider = LibraryExecutionFixture.CreateProvider<BufferFlowEntity, BatchReadLibrary>(
            rows,
            SourceExecutionPermissions.ConcurrentRowProcessing
        );
        var options = new CompilationOptions(maxDegreeOfParallelismOverride: 4).WithInterpretationLimits(
            new InterpretationExecutionLimits(2)
        );
        using var strict = InstanceCreator.CompileForExecution(
            OrderedSql,
            Guid.NewGuid().ToString(),
            provider,
            new TestsLoggerResolver(),
            options
        );
        Assert.Throws<ParseException>(() => strict.Run().Single());
        var sql = OrderedSql.Replace("Interpret<", "TryInterpret<");
        using var query = InstanceCreator.CompileForExecution(
            sql,
            Guid.NewGuid().ToString(),
            provider,
            new TestsLoggerResolver(),
            options
        );
        void Check()
        {
            var result = query.Run().Single();
            Assert.AreEqual(80L, result.GetValue<long>(0));
            Assert.AreEqual(120L, result.GetValue<long?>(1));
        }
        Check();
        var outcomes = new ConcurrentQueue<int>();
        using (var activity = new Activity("Observe ordered batches").Start())
        {
            activity.SetCustomProperty(
                "Musoq.InterpretationAttempt.v1",
                new Action<string, string, int>((_, _, code) => outcomes.Enqueue(code))
            );
            Check();
        }
        CollectionAssert.AreEqual(
            Enumerable
                .Range(0, rows.Length)
                .Select(i => i % 4 == 1 ? (int)ParseErrorCode.InsufficientData : 0)
                .ToArray(),
            outcomes.ToArray()
        );
        Check();
    }

    [TestMethod]
    public void ReturningRecordsOrMultipleSumsKeepsOrdinaryExecution()
    {
        var provider = LibraryExecutionFixture.CreateProvider<BufferFlowEntity, BatchReadLibrary>(
            [new BufferFlowEntity()],
            SourceExecutionPermissions.ConcurrentRowProcessing
        );
        foreach (
            var sql in new[]
            {
                OrderedSql.Replace(Totals, "select x.Key, x.Payload"),
                OrderedSql.Replace(Totals, Totals + ", Sum(ToInt64(Length(x.Payload))) as SizeSum"),
            }
        )
        {
            var view = InstanceCreator.CompileForInspection(
                sql,
                Guid.NewGuid().ToString(),
                provider,
                new TestsLoggerResolver(),
                new CompilationOptions(usePrimitiveTypeValidation: false, maxDegreeOfParallelismOverride: 4)
            );
            Assert.DoesNotContain("OrderedBinaryBatches.Read", view.GeneratedCSharpCode);
        }
    }
}
