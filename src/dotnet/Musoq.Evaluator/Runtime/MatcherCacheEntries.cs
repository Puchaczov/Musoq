namespace Musoq.Evaluator.Runtime;

internal struct MatcherCacheEntries<T>
    where T : class
{
    private const int Capacity = 8;
    private const int MaximumConsecutiveSpillMisses = 16;
    private T[]? _extra;
    private int _nextReplacement;
    private int _consecutiveSpillMisses;
    private bool _expansionDisabled;

    internal T? First { get; private set; }
    internal T? Second { get; private set; }
    internal int Count { get; private set; }

    internal readonly ReadOnlySpan<T> ExtraEntries => _extra is null ? [] : _extra.AsSpan(0, Count - 2);

    internal void RecordSpillHit() => _consecutiveSpillMisses = 0;

    internal void Add(T entry)
    {
        if (_expansionDisabled)
        {
            First = Second;
            Second = entry;
            return;
        }

        var isFull = Count == Capacity;
        if (isFull && ++_consecutiveSpillMisses == MaximumConsecutiveSpillMisses)
        {
            KeepTwoEntries(entry);
            return;
        }

        var index = isFull ? _nextReplacement : Count;

        switch (index)
        {
            case 0:
                First = entry;
                break;
            case 1:
                Second = entry;
                break;
            default:
                (_extra ??= new T[Capacity - 2])[index - 2] = entry;
                break;
        }

        if (isFull)
            _nextReplacement = (_nextReplacement + 1) % Capacity;
        else
            Count++;
    }

    private void KeepTwoEntries(T entry)
    {
        var previousIndex = (_nextReplacement + Capacity - 1) % Capacity;
        First = previousIndex switch
        {
            0 => First,
            1 => Second,
            _ => _extra![previousIndex - 2],
        };
        Second = entry;
        Count = 2;
        _extra = null;
        _expansionDisabled = true;
    }
}
