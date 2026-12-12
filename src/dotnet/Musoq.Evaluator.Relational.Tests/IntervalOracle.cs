using System;
using System.Collections.Generic;
using System.Linq;

namespace Musoq.Evaluator.Tests;

internal static class IntervalOracle
{
    internal sealed record Range(int Id, int? Start, int? End);

    internal static Range[] Sample(int count)
    {
        var random = new Random(4307);
        return Enumerable
            .Range(0, count)
            .Select(i =>
            {
                var low = random.Next(-9, 10);
                return (i % 13) switch
                {
                    0 => new Range(i, null, 0),
                    1 => new Range(i, low, low),
                    2 => new Range(i, int.MinValue, int.MaxValue),
                    3 or 4 => new Range(i, 0, 1),
                    _ => new Range(i, low, low + random.Next(1, 6)),
                };
            })
            .ToArray();
    }

    internal static IEnumerable<(int Left, int Right)> Matches(IEnumerable<Range> left, IEnumerable<Range> right)
    {
        foreach (var a in left)
        foreach (var b in right)
        {
            if (a.Start is not int x || a.End is not int y || b.Start is not int u || b.End is not int v)
                continue;
            if (x > y || u > v)
                throw new ArgumentException("Reversed input");
            if (Math.Max(x, u) < Math.Min(y, v))
                yield return (a.Id, b.Id);
        }
    }
}
