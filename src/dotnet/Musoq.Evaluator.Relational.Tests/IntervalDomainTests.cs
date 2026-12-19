using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Evaluator.Tests.Schema.Generic;
using Musoq.Runtime.Exceptions;
using Musoq.Runtime.Helpers;

namespace Musoq.Evaluator.Tests;

[global::Musoq.Tests.Common.CultureTestClass]
public sealed class IntervalDomainTests : GenericEntityTestBase
{
    public sealed class Observation
    {
        public Musoq.Plugins.Interval<int> Period { get; init; } = new(1, 4);
        public DateOnly Day { get; init; } = new(2025, 1, 1);
        public DateOnly NextDay => Day.AddDays(1);
        public TimeOnly Morning { get; init; } = new(9, 0);
        public TimeOnly Noon { get; init; } = new(12, 0);
        public float X { get; init; } = 1.25f;
        public double Y { get; init; } = 2.75;
        public DateTimeOffset Lo { get; init; }
        public DateTimeOffset Hi { get; init; }
        public TimeSpan StartTime { get; init; }
        public TimeSpan EndTime { get; init; }
        public byte[] Payload { get; init; } = [1, 4];
        public uint Low { get; init; } = 1;
        public uint High { get; init; } = 5;
        public ulong Huge { get; init; } = ulong.MaxValue;
    }

    [TestMethod]
    public void NativeAndConstructedIntervalsReachTheCallerAsTypedValues()
    {
        using var query = CreateAndRunVirtualMachine(
            "select a.Period as Native, Interval(a.Period.Start,a.Period.End) as Constructed from #schema.first() a where a.Period overlaps (2,6)",
            new[] { new Observation() }
        );
        using var table = query.RunTable();
        var value = new Musoq.Plugins.Interval<int>(1, 4);
        TableMaterializationTestHelper.AssertRowsUnordered(table, new object?[] { value, value });
    }

    [TestMethod]
    [DataRow(double.NaN)]
    [DataRow(double.PositiveInfinity)]
    [DataRow(double.NegativeInfinity)]
    public void NonFiniteBoundariesAreRejectedAfterNullPropagation(double endpoint)
    {
        Assert.IsNull(IntervalOperations.FloatingOverlaps(null, endpoint, 1, 2));
        var error = Assert.Throws<OverflowException>(() => IntervalOperations.FloatingOverlaps(0, endpoint, 1, 2));
        Assert.AreEqual("MQ7018", RuntimeExpressionFailureDiagnostic.Create(error)?.CodeString);
    }

    [TestMethod]
    public void TimestampLengthRejectsNegativeAndOverflowingEnds()
    {
        var t = DateTime.MaxValue;
        var error = Assert.Throws<ReversedIntervalException>(() =>
            IntervalOperations.OverlapsDuration(t, TimeSpan.FromTicks(-1), t, t)
        );
        Assert.AreEqual("first", error.Side);
        Assert.Throws<OverflowException>(() => IntervalOperations.OverlapsDuration(t, TimeSpan.FromTicks(1), t, t));
        Assert.IsNull(IntervalOperations.OverlapsDuration(t, TimeSpan.FromTicks(1), (DateTime?)null, t));
    }

    [TestMethod]
    public void AdditionalDomainsPreserveTypedBoundariesAndDurations()
    {
        using var query = CreateAndRunVirtualMachine(
            """
            select OverlapStart(a.X,a.Y,a.X,a.Y) as X,
                OverlapDuration(a.X,a.Y,a.X,a.Y) as Width,
                OverlapDuration(a.Day,a.NextDay,a.Day,a.NextDay) as Days,
                OverlapDuration(a.Morning,a.Noon,a.Morning,a.Noon) as Hours,
                OverlapEnd(a.Day,a.NextDay,a.Day,a.NextDay) as LastDay
            from #schema.first() a
            where (a.X,a.Y) overlaps (a.X,a.Y)
              and (a.Morning,a.Noon) overlaps (a.Morning,a.Noon)
            """,
            new[] { new Observation() }
        );
        using var table = query.RunTable();
        TableMaterializationTestHelper.AssertRowsUnordered(
            table,
            new object?[] { 1.25, 1.5, TimeSpan.FromDays(1), TimeSpan.FromHours(3), new DateOnly(2025, 1, 2) }
        );
    }

    [TestMethod]
    public void TimestampLengthAndEndpointPairsCompareInstants()
    {
        var start = new DateTimeOffset(2025, 1, 1, 0, 0, 0, TimeSpan.Zero);
        using var query = CreateAndRunVirtualMachine(
            """
            select (a.Lo,a.EndTime) overlaps (a.Lo,a.Hi) as FirstMatch,
                (a.Lo,a.Hi) overlaps (a.Lo,a.EndTime) as SecondMatch,
                (a.Lo,a.EndTime) overlaps (a.Hi,a.EndTime) as Touching,
                (a.Lo,a.StartTime) overlaps (a.Lo,a.EndTime) as Empty
            from #schema.first() a
            """,
            new[]
            {
                new Observation
                {
                    Lo = start,
                    Hi = start.AddHours(1),
                    EndTime = TimeSpan.FromHours(1),
                },
            }
        );
        using var table = query.RunTable();
        TableMaterializationTestHelper.AssertRowsUnordered(table, new object?[] { true, true, false, false });
    }

    [TestMethod]
    public void TemporalBounds_ShouldUseInstantsAcrossOffsets()
    {
        var t = new DateTimeOffset(2025, 5, 1, 1, 0, 0, TimeSpan.Zero);
        var source = new[]
        {
            new Observation
            {
                Lo = t,
                Hi = t.AddHours(3),
                StartTime = TimeSpan.Zero,
                EndTime = TimeSpan.FromHours(3),
            },
            new Observation
            {
                Lo = t.AddHours(1).ToOffset(TimeSpan.FromHours(2)),
                Hi = t.AddHours(4),
                StartTime = TimeSpan.FromHours(1),
                EndTime = TimeSpan.FromHours(4),
            },
        };
        using var query = CreateAndRunVirtualMachine(
            "select OverlapDuration(a.Lo,a.Hi,b.Lo,b.Hi) as T,OverlapDuration(a.StartTime,a.EndTime,b.StartTime,b.EndTime) as D from #schema.first() a inner join #schema.second() b on (a.Lo,a.Hi) overlaps (b.Lo,b.Hi) where (a.StartTime,a.EndTime) overlaps (b.StartTime,b.EndTime)",
            source,
            source
        );
        using var table = query.RunTable();
        var two = TimeSpan.FromHours(2);
        var three = TimeSpan.FromHours(3);
        TableMaterializationTestHelper.AssertRowsUnordered(
            table,
            [three, three],
            [two, two],
            [two, two],
            [three, three]
        );
    }

    [TestMethod]
    public void BinaryIndexAndUnsignedValues_ShouldPreservePrecision()
    {
        using var query = CreateAndRunVirtualMachine(
            "select OverlapDuration(a.Payload[0],a.Payload[1],1,3) as D,OverlapEnd(a.Low,a.Huge,a.High,a.Huge) as E,OverlapDuration(a.Low,a.High,1,6) as Mixed from #schema.first() a where (a.Low,a.High) overlaps (a.Payload[0],a.Payload[1])",
            new[] { new Observation() }
        );
        using var table = query.RunTable();
        TableMaterializationTestHelper.AssertRowsUnordered(table, new object?[] { 2L, (decimal)ulong.MaxValue, 4L });
    }
}
