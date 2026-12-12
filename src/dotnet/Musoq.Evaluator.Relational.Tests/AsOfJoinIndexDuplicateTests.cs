using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Evaluator.Helpers;
using Musoq.Evaluator.IR.Expressions;
using Musoq.Runtime;
using Musoq.Runtime.Helpers;

namespace Musoq.Evaluator.Tests;

[TestClass]
public class AsOfJoinIndexDuplicateTests
{
    [TestMethod]
    [DataRow(false, false)]
    [DataRow(false, true)]
    [DataRow(true, false)]
    [DataRow(true, true)]
    public void BackwardLookupFindsWinnerInLogarithmicComparisons(bool strict, bool tieBreak)
    {
        const int runLength = 4096;
        var counter = new ComparisonCounter();
        var rows = Enumerable
            .Range(0, runLength + 2)
            .Select(i => new Candidate(
                i,
                new Key(
                    i == 0 ? 0
                        : i > runLength ? 3
                        : 1,
                    counter
                )
            ))
            .ToArray();
        var comparison = strict ? BinaryOpKind.GreaterThan : BinaryOpKind.GreaterOrEqual;
        var index = tieBreak
            ? AsOfJoinIndex<Candidate, Key, int>.Create(
                rows,
                null,
                r => r.Key,
                comparison,
                r => r.Ordinal,
                true,
                default
            )
            : AsOfJoinIndex<Candidate, Key, int>.Create(rows, null, r => r.Key, comparison);

        counter.Count = 0;
        var match = index.Find(default, new Key(strict ? 2 : 1, counter));

        Assert.AreSame(rows[tieBreak ? runLength : 1], match);
        Assert.IsLessThanOrEqualTo(32, counter.Count);
    }

    [TestMethod]
    [DataRow(BinaryOpKind.GreaterOrEqual, 0)]
    [DataRow(BinaryOpKind.GreaterThan, 1)]
    [DataRow(BinaryOpKind.LessOrEqual, 0)]
    [DataRow(BinaryOpKind.LessThan, -1)]
    public void BuiltInDuplicateKeys_ShouldChooseFirstRowAtWinningPriority(BinaryOpKind comparison, int probeOffset)
    {
        var time = DateTime.UnixEpoch;
        TimedCandidate[] rows =
        [
            new(time.AddTicks(-2), 0),
            new(time, 1),
            new(time, 3),
            new(time, 3),
            new(time.AddTicks(2), 0),
        ];
        var byOrdinal = AsOfJoinIndex<TimedCandidate, DateTime?, int>.Create(
            rows,
            null,
            static row => row.Key,
            comparison
        );
        var byPriority = AsOfJoinIndex<TimedCandidate, DateTime?, int>.Create(
            rows,
            null,
            static row => row.Key,
            comparison,
            static row => row.Priority,
            true,
            default
        );

        var probe = time.AddTicks(probeOffset);

        Assert.AreSame(rows[1], byOrdinal.Find(default, probe));
        Assert.AreSame(rows[2], byPriority.Find(default, probe));
    }

    private sealed record TimedCandidate(DateTime? Key, int Priority);

    private sealed record Candidate(int Ordinal, Key Key);

    private sealed class ComparisonCounter
    {
        public int Count { get; set; }
    }

    private readonly record struct Key(int Value, ComparisonCounter Counter) : IComparable<Key>
    {
        public int CompareTo(Key other)
        {
            Counter.Count++;
            return Value.CompareTo(other.Value);
        }
    }
}
