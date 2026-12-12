using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Evaluator.Tests.Schema.Generic;

namespace Musoq.Evaluator.Tests;

[global::Musoq.Tests.Common.CultureTestClass]
public sealed class IntervalDomainTests : GenericEntityTestBase
{
    public sealed class Observation
    {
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
        using var table = query.Run();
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
        using var table = query.Run();
        TableMaterializationTestHelper.AssertRowsUnordered(table, new object?[] { 2L, (decimal)ulong.MaxValue, 4L });
    }
}
