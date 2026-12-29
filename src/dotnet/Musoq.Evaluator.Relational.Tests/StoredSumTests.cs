using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Evaluator.Tests.Schema.Generic;
using Musoq.Runtime.Exceptions;

namespace Musoq.Evaluator.Tests;

[TestClass]
public sealed class StoredSumTests : GenericEntityTestBase
{
    private const string Source =
        "with samples as (select a.Id as Id, b.V as V from #schema.first() a inner join #schema.second() b on a.Id = b.Id) ";
    private const string Sum = Source + "select Sum(r.V) as Total from samples r";

    public sealed record Sample<T>(int Id, T V);

    [TestMethod]
    [DataRow(0)]
    [DataRow(1)]
    [DataRow(63)]
    [DataRow(64)]
    [DataRow(65)]
    [DataRow(1025)]
    public void FullSegmentsAndTailCarrySumAndAverageState(int count)
    {
        var values = Enumerable.Range(0, count).Select(i => (i * 37) % 201 - 100).ToArray();
        var rows = values.Select((v, i) => new Sample<int>(i, v)).ToArray();
        using var query = CreateAndRunVirtualMachine(Sum, rows, rows.Reverse().ToArray());
        using var result = query.RunTable(TestContext.CancellationToken);
        Assert.AreEqual(count == 0 ? (int?)null : values.Sum(), result.Single().GetValue<int?>(0));

        var readings = values.Select((v, i) => new Sample<double>(i, v)).ToArray();
        using var floating = CreateAndRunVirtualMachine(
            Source + "select ParallelSum(r.V) as Total, ParallelAvg(r.V) as Mean from samples r",
            readings,
            readings.Reverse().ToArray()
        );
        using var output = floating.RunTable(TestContext.CancellationToken);
        var row = output.Single();
        Assert.AreEqual(count == 0 ? (double?)null : values.Sum(), row.GetValue<double?>(0));
        Assert.AreEqual(count == 0 ? (double?)null : values.Average(), row.GetValue<double?>(1));
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(62)]
    [DataRow(63)]
    [DataRow(64)]
    [DataRow(1023)]
    public void OverflowBeforeCancellationIsObservableAcrossSegmentBoundaries(int start)
    {
        AssertOverflow(start, int.MaxValue, 1, -1);
        AssertOverflow(start, long.MinValue, -1L, 1L);
    }

    private void AssertOverflow<T>(int start, T extreme, T step, T undo)
        where T : struct
    {
        var rows = Enumerable
            .Range(0, 1152)
            .Select(i => new Sample<T>(
                i,
                i == start ? extreme
                    : i == start + 1 ? step
                    : i == start + 2 ? undo
                    : default
            ))
            .ToArray();
        using var query = CreateAndRunVirtualMachine(Sum, rows, rows.Reverse().ToArray());
        var error = Assert.Throws<QueryExecutionException>(() => query.Run(TestContext.CancellationToken).ToArray());
        Assert.IsInstanceOfType<OverflowException>(error.InnerException);
    }

    [TestMethod]
    public void NearLimitSegmentReplaysWithoutRejectingValidOrderedPrefixes()
    {
        var rows = Enumerable
            .Range(0, 128)
            .Select(i => new Sample<long>(
                i,
                i == 0 ? long.MinValue
                    : i == 64 ? long.MaxValue
                    : 0L
            ))
            .ToArray();
        using var query = CreateAndRunVirtualMachine(Sum, rows, rows.Reverse().ToArray());
        using var result = query.RunTable(TestContext.CancellationToken);
        Assert.AreEqual(-1L, result.Single().GetValue<long?>(0));
    }

    [TestMethod]
    public void OrderedFloatingPointAndMixedDecimalScalesRetainSequentialSemantics()
    {
        double[] input = [1e30, 1d, -1e30, 4d];
        var rows = Enumerable.Range(0, 128).Select(i => new Sample<double>(i, input[i % 4])).ToArray();
        using var query = CreateAndRunVirtualMachine(Sum, rows, rows.Reverse().ToArray());
        using var result = query.RunTable(TestContext.CancellationToken);
        Assert.AreEqual(4d, result.Single().GetValue<double?>(0));

        var money = Enumerable
            .Range(0, 128)
            .Select(i => new Sample<decimal>(i, i % 2 == 0 ? 1.00m : -0.1250m))
            .ToArray();
        using var exact = CreateAndRunVirtualMachine(Sum, money, money.Reverse().ToArray());
        using var final = exact.RunTable(TestContext.CancellationToken);
        var actual = final.Single().GetValue<decimal?>(0);
        Assert.AreEqual(56.0000m, actual);
        Assert.AreEqual((byte)4, actual.GetValueOrDefault().Scale);
    }
}
