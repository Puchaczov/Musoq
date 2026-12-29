using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;

namespace Musoq.Runtime;

internal sealed class BoundedRuntimeCache<TKey, TValue>
    where TKey : notnull
{
    private readonly object _gate = new();
    private readonly object[]? _factoryGates;
    private int _clearVersion;
    private readonly ConcurrentDictionary<TKey, TValue> _values;
    private readonly Queue<TKey> _insertionOrder = new();
    private readonly int _maxSize;

    internal Action<object>? EnterMutationGate { private get; init; }

    public BoundedRuntimeCache(int maxSize, IEqualityComparer<TKey>? comparer = null)
        : this(maxSize, comparer, concurrentFactories: false) { }

    internal BoundedRuntimeCache(int maxSize, IEqualityComparer<TKey>? comparer, bool concurrentFactories)
    {
        if (maxSize <= 0)
            throw new ArgumentOutOfRangeException(nameof(maxSize), "Cache size must be positive.");

        // Keep a fixed bound on construction locks even under high key churn.
        if (concurrentFactories)
        {
            _factoryGates = new object[32];
            for (var index = 0; index < _factoryGates.Length; index++)
                _factoryGates[index] = new object();
        }

        _maxSize = maxSize;
        _values = new ConcurrentDictionary<TKey, TValue>(comparer ?? EqualityComparer<TKey>.Default);
    }

    public int Count
    {
        get
        {
            lock (_gate)
                return _insertionOrder.Count;
        }
    }

    public TValue GetOrAdd(TKey key, Func<TKey, TValue> factory)
    {
        ArgumentNullException.ThrowIfNull(factory);

        return _values.TryGetValue(key, out var existing) ? existing : AddOrReplace(key, factory, static _ => true);
    }

    public TValue GetOrAdd(TKey key, Func<TKey, TValue> factory, Func<TValue, bool> isCurrent)
    {
        ArgumentNullException.ThrowIfNull(factory);
        ArgumentNullException.ThrowIfNull(isCurrent);

        if (_values.TryGetValue(key, out var existing) && isCurrent(existing))
            return existing;

        return AddOrReplace(key, factory, isCurrent);
    }

    private TValue AddOrReplace(TKey key, Func<TKey, TValue> factory, Func<TValue, bool> isCurrent)
    {
        var gate =
            _factoryGates == null
                ? _gate
                : _factoryGates[(uint)_values.Comparer.GetHashCode(key) % (uint)_factoryGates.Length];
        if (EnterMutationGate is { } enter)
            enter(gate);
        else
            Monitor.Enter(gate);

        try
        {
            if (_values.TryGetValue(key, out var existing) && isCurrent(existing))
                return existing;

            if (_factoryGates != null)
                return CreateOutsideMutationGate(key, factory);

            var value = factory(key);
            Publish(key, value);
            return value;
        }
        finally
        {
            Monitor.Exit(gate);
        }
    }

    public bool TryGetValue(TKey key, out TValue value)
    {
        return _values.TryGetValue(key, out value!);
    }

    public void Clear()
    {
        lock (_gate)
        {
            _values.Clear();
            _insertionOrder.Clear();
            Interlocked.Increment(ref _clearVersion);
        }
    }

    private TValue CreateOutsideMutationGate(TKey key, Func<TKey, TValue> factory)
    {
        var version = Volatile.Read(ref _clearVersion);
        var value = factory(key);
        lock (_gate)
        {
            // A concurrent clear must not repopulate the cache with an old result.
            if (version == _clearVersion)
                Publish(key, value);
        }
        return value;
    }

    private void Publish(TKey key, TValue value)
    {
        if (_values.ContainsKey(key))
        {
            _values[key] = value;
            return;
        }

        EvictOneIfFull();
        if (!_values.TryAdd(key, value))
            throw new InvalidOperationException("A cache key was added outside the serialized mutation path.");
        _insertionOrder.Enqueue(key);
    }

    private void EvictOneIfFull()
    {
        // The FIFO has one entry per published key. Using its count under the
        // gate avoids taking all ConcurrentDictionary locks on every miss.
        if (_insertionOrder.Count < _maxSize)
            return;

        while (_insertionOrder.Count > 0)
        {
            var oldestKey = _insertionOrder.Dequeue();
            if (_values.TryRemove(oldestKey, out _))
                return;
        }
    }
}
