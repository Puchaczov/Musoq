using System.Collections.Concurrent;
using System.Linq;
using System.Runtime.CompilerServices;
using Musoq.Evaluator.Runtime;

namespace Musoq.Evaluator;

/// <summary>Holds a bounded set of prepared RLIKE matchers for one serial region or parallel worker.</summary>
public sealed class RLikeMatcherCacheSlot
{
    private readonly Func<string, PreparedRLikeMatcher> _matcherFactory;
    private readonly SlotState _serialState;
    private readonly ConcurrentDictionary<int, SlotState>? _workerStates;

    /// <summary>Initializes a serial bounded matcher cache.</summary>
    public RLikeMatcherCacheSlot()
        : this(false) { }

    /// <summary>Initializes a bounded matcher cache, optionally partitioned by worker thread.</summary>
    public RLikeMatcherCacheSlot(bool workerLocal)
        : this(workerLocal, Musoq.Runtime.RuntimeCacheOptions.DefaultRegexTimeout) { }

    /// <summary>Initializes an execution-local matcher cache with a finite per-match budget.</summary>
    public RLikeMatcherCacheSlot(bool workerLocal, TimeSpan timeout)
        : this(workerLocal, CreateMatcherFactory(timeout)) { }

    internal RLikeMatcherCacheSlot(bool workerLocal, Func<string, PreparedRLikeMatcher> matcherFactory)
    {
        _matcherFactory = matcherFactory ?? throw new ArgumentNullException(nameof(matcherFactory));
        _serialState = new SlotState(_matcherFactory);
        _workerStates = workerLocal ? new ConcurrentDictionary<int, SlotState>() : null;
    }

    internal int Count =>
        _workerStates is null ? _serialState.Count : _workerStates.Values.Sum(static state => state.Count);

    internal int MatcherConstructionCount =>
        _workerStates is null
            ? _serialState.MatcherConstructionCount
            : _workerStates.Values.Sum(static state => state.MatcherConstructionCount);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal bool IsMatch(string input, string pattern) => GetState().IsMatch(input, pattern);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private SlotState GetState() =>
        _workerStates is null
            ? _serialState
            : _workerStates.GetOrAdd(
                Environment.CurrentManagedThreadId,
                static (_, factory) => new SlotState(factory),
                _matcherFactory
            );

    private static Func<string, PreparedRLikeMatcher> CreateMatcherFactory(TimeSpan timeout)
    {
        var budget = Runtime.RegexMatchBudget.Create(timeout);
        return pattern => Operators.PrepareRLikeForExecution(pattern, budget);
    }

    private sealed class SlotState(Func<string, PreparedRLikeMatcher> matcherFactory)
    {
        private MatcherCacheEntries<PreparedRLikeMatcher> _entries;

        public int Count => _entries.Count;

        public int MatcherConstructionCount { get; private set; }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsMatch(string input, string pattern)
        {
            var matcher = GetMatcher(pattern);
            if (ReferenceEquals(input, pattern) && matcher.IsUnanchoredLiteral)
                return true;
            return matcher.IsMatch(input);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private PreparedRLikeMatcher GetMatcher(string pattern)
        {
            if (_entries.First is { } first && string.Equals(first.Pattern, pattern, StringComparison.Ordinal))
                return first;
            if (_entries.Second is { } second && string.Equals(second.Pattern, pattern, StringComparison.Ordinal))
                return second;

            return GetOrAddExtended(pattern);
        }

        private PreparedRLikeMatcher GetOrAddExtended(string pattern)
        {
            foreach (var cached in _entries.ExtraEntries)
            {
                if (!string.Equals(cached.Pattern, pattern, StringComparison.Ordinal))
                    continue;

                _entries.RecordSpillHit();
                return cached;
            }

            var matcher = matcherFactory(pattern);
            if (!string.Equals(matcher.Pattern, pattern, StringComparison.Ordinal))
                throw new InvalidOperationException("The RLIKE matcher factory returned a different pattern.");
            MatcherConstructionCount++;
            _entries.Add(matcher);
            return matcher;
        }
    }
}
