using System.Collections.Generic;
using Musoq.Evaluator.IR.Expressions;

namespace Musoq.Evaluator.Helpers;

public sealed partial class AsOfJoinIndex<T, TKey, TEquality>
    where T : class
    where TEquality : notnull
{
    private static IAsOfJoinBucket Compact<TEntry>(List<TEntry> entries, IComparer<TKey> comparer)
        where TEntry : struct, IOrderedEntry
    {
        var count = 1;
        var lastKey = entries[0].Key;
        for (var index = 1; index < entries.Count; index++)
        {
            var entry = entries[index];
            if (comparer.Compare(lastKey, entry.Key) == 0)
                continue;

            entries[count++] = entry;
            lastKey = entry.Key;
        }

        var winners = new Winner[count];
        for (var index = 0; index < winners.Length; index++)
        {
            var entry = entries[index];
            winners[index] = new Winner(entry.Key, entry.Row);
        }

        return new CompactedBucket(winners);
    }

    private readonly record struct Winner(TKey Key, T Row) : IOrderedEntry;

    private sealed class CompactedBucket(Winner[] entries) : IAsOfJoinBucket
    {
        public T? Find(TKey probeValue, BinaryOpKind comparisonKind, IComparer<TKey> comparer) =>
            FindInSortedEntries(entries, probeValue, comparisonKind, comparer, keysMayRepeat: false);
    }
}
