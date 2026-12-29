using System.Collections.Generic;

namespace Musoq.Runtime.Helpers;

public sealed partial class AsOfJoinIndex<T, TKey, TEquality>
    where T : class
    where TEquality : notnull
{
    private interface IAsOfJoinBucket
    {
        T? Find(TKey probeValue, BinaryOpKind comparisonKind, IComparer<TKey> comparer);
    }

    private sealed class AsOfJoinBucket : IAsOfJoinBucket
    {
        private static readonly AsOfJoinBucket Empty = new([]);
        private readonly AsOfJoinEntry[] _entries;

        private AsOfJoinBucket(AsOfJoinEntry[] entries)
        {
            _entries = entries;
        }

        public static IAsOfJoinBucket Create(JoinEntryBuffer<TKey, AsOfJoinEntry> entries, IComparer<TKey> comparer)
        {
            if (entries.Count == 0)
                return Empty;

            if (entries.IsStrictlyIncreasing())
                return new AsOfJoinBucket(entries.Finish());

            var hasDuplicates = false;
            entries.Entries.Sort(
                (left, right) =>
                {
                    var comparison = comparer.Compare(left.Key, right.Key);
                    if (comparison != 0)
                        return comparison;

                    hasDuplicates |= left.Ordinal != right.Ordinal;
                    return left.Ordinal.CompareTo(right.Ordinal);
                }
            );

            if (hasDuplicates && PrimitiveTypeResolver.IsPrimitiveType(typeof(TKey)))
                return Compact(entries.Entries, comparer);

            return new AsOfJoinBucket(entries.Finish());
        }

        public T? Find(TKey probeValue, BinaryOpKind comparisonKind, IComparer<TKey> comparer) =>
            FindInSortedEntries(_entries, probeValue, comparisonKind, comparer);
    }

    private readonly record struct AsOfJoinEntry(TKey Key, T Row, int Ordinal) : IOrderedEntry;

    private sealed class AsOfJoinTieBucket<TTie> : IAsOfJoinBucket
    {
        private static readonly AsOfJoinTieBucket<TTie> Empty = new([]);
        private readonly AsOfJoinTieEntry<TTie>[] _entries;

        private AsOfJoinTieBucket(AsOfJoinTieEntry<TTie>[] entries)
        {
            _entries = entries;
        }

        public static IAsOfJoinBucket Create(
            JoinEntryBuffer<TKey, AsOfJoinTieEntry<TTie>> entries,
            IComparer<TKey> comparer,
            IComparer<TTie> tieBreakComparer
        )
        {
            if (entries.Count == 0)
                return Empty;

            if (entries.IsStrictlyIncreasing())
                return new AsOfJoinTieBucket<TTie>(entries.Finish());

            var hasDuplicates = false;
            entries.Entries.Sort(
                (left, right) =>
                {
                    var comparison = comparer.Compare(left.Key, right.Key);
                    if (comparison != 0)
                        return comparison;

                    hasDuplicates |= left.Ordinal != right.Ordinal;
                    comparison = tieBreakComparer.Compare(left.TieBreakKey, right.TieBreakKey);
                    return comparison != 0 ? comparison : left.Ordinal.CompareTo(right.Ordinal);
                }
            );

            if (hasDuplicates && PrimitiveTypeResolver.IsPrimitiveType(typeof(TKey)))
                return Compact(entries.Entries, comparer);

            return new AsOfJoinTieBucket<TTie>(entries.Finish());
        }

        public T? Find(TKey probeValue, BinaryOpKind comparisonKind, IComparer<TKey> comparer) =>
            FindInSortedEntries(_entries, probeValue, comparisonKind, comparer);
    }

    private readonly record struct AsOfJoinTieEntry<TTie>(TKey Key, T Row, TTie TieBreakKey, int Ordinal)
        : IOrderedEntry;

    private static T? FindInSortedEntries<TEntry>(
        TEntry[] entries,
        TKey probeValue,
        BinaryOpKind comparisonKind,
        IComparer<TKey> comparer,
        bool keysMayRepeat = true
    )
        where TEntry : struct, IOrderedEntry
    {
        if (entries.Length == 0)
            return null;

        var index = comparisonKind switch
        {
            BinaryOpKind.GreaterOrEqual => FindLastCandidateBeforeProbe(
                entries,
                probeValue,
                comparer,
                includeEqual: true,
                keysMayRepeat
            ),
            BinaryOpKind.GreaterThan => FindLastCandidateBeforeProbe(
                entries,
                probeValue,
                comparer,
                includeEqual: false,
                keysMayRepeat
            ),
            BinaryOpKind.LessOrEqual => FindFirstCandidateAfterProbe(entries, probeValue, comparer, includeEqual: true),
            BinaryOpKind.LessThan => FindFirstCandidateAfterProbe(entries, probeValue, comparer, includeEqual: false),
            _ => throw new InvalidOperationException($"Unsupported ASOF comparison kind '{comparisonKind}'."),
        };

        return index < 0 ? null : entries[index].Row;
    }

    private static int FindLastCandidateBeforeProbe<TEntry>(
        TEntry[] entries,
        TKey probeValue,
        IComparer<TKey> comparer,
        bool includeEqual,
        bool keysMayRepeat
    )
        where TEntry : struct, IOrderedEntry
    {
        var low = 0;
        var high = entries.Length - 1;
        var result = -1;

        while (low <= high)
        {
            var middle = low + ((high - low) / 2);
            var comparison = comparer.Compare(probeValue, entries[middle].Key);
            var matches = includeEqual ? comparison >= 0 : comparison > 0;

            if (matches)
            {
                result = middle;
                low = middle + 1;
            }
            else
            {
                high = middle - 1;
            }
        }

        return keysMayRepeat ? FirstEqual(entries, result, comparer) : result;
    }

    private static int FindFirstCandidateAfterProbe<TEntry>(
        TEntry[] entries,
        TKey probeValue,
        IComparer<TKey> comparer,
        bool includeEqual
    )
        where TEntry : struct, IOrderedEntry
    {
        var low = 0;
        var high = entries.Length - 1;
        var result = -1;

        while (low <= high)
        {
            var middle = low + ((high - low) / 2);
            var comparison = comparer.Compare(probeValue, entries[middle].Key);
            var matches = includeEqual ? comparison <= 0 : comparison < 0;

            if (matches)
            {
                result = middle;
                high = middle - 1;
            }
            else
            {
                low = middle + 1;
            }
        }

        return result;
    }

    private interface IOrderedEntry : IJoinEntry<TKey>
    {
        T Row { get; }
    }

    private static int FirstEqual<TEntry>(TEntry[] entries, int index, IComparer<TKey> comparer)
        where TEntry : struct, IOrderedEntry
    {
        if (index <= 0)
            return index;

        var key = entries[index].Key;
        if (comparer.Compare(key, entries[index - 1].Key) != 0)
            return index;

        var low = 0;
        var high = index - 1;
        while (low < high)
        {
            var middle = low + ((high - low) / 2);
            if (comparer.Compare(entries[middle].Key, key) < 0)
                low = middle + 1;
            else
                high = middle;
        }

        return low;
    }
}
