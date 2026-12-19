using System.Collections;
using System.Numerics;
using System.Runtime.CompilerServices;
using Musoq.Runtime.Tables;

namespace Musoq.Testing.Results;

/// <summary>Keeps small snapshots in one array and allocates a page directory only when they outgrow it.</summary>
internal sealed class PagedRowCollection : IReadOnlyList<Row>
{
    private const int PageShift = 12;
    private const int PageSize = 1 << PageShift;
    private const int OffsetMask = PageSize - 1;

    private Row[] _active = [];
    private Row[][]? _pages;
    private int _allocated;
    private int _used;
    private int _version;

    public int Count { get; private set; }

    public Row this[int index]
    {
        get => PageFor(index)[index & OffsetMask];
        set
        {
            PageFor(index)[index & OffsetMask] = value;
            _version++;
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private Row[] PageFor(int index)
    {
        if ((uint)index >= (uint)Count)
            throw new ArgumentOutOfRangeException(nameof(index));
        return _pages == null ? _active : _pages[index >> PageShift];
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Add(Row row)
    {
        if (_used == _active.Length)
            Grow();
        _active[_used++] = row;
        Count++;
        _version++;
    }

    private void Grow()
    {
        EnsureCapacity(checked(Count + 1));
        if (_used == PageSize)
        {
            _active = _pages![Count >> PageShift];
            _used = 0;
        }
    }

    public void EnsureCapacity(int capacity)
    {
        if (capacity <= _active.Length)
            return;
        if (_active.Length < PageSize)
        {
            var required = Math.Clamp(capacity, 4, PageSize);
            Array.Resize(ref _active, (int)BitOperations.RoundUpToPowerOf2((uint)required));
        }
        if (capacity <= PageSize)
            return;

        var pages = 1 + ((capacity - 1) >> PageShift);
        if (_pages == null || pages > _pages.Length)
            Array.Resize(ref _pages, (int)BitOperations.RoundUpToPowerOf2((uint)pages));
        if (_allocated == 0)
            _pages[_allocated++] = _active;
        while (_allocated < pages)
            _pages[_allocated++] = new Row[PageSize];
    }

    public void Append(IReadOnlyList<Row> rows, int count)
    {
        if (rows is Row[] array)
        {
            CopyRows(array, count);
            return;
        }

        for (var i = 0; i < count; i++)
            Add(rows[i]);
    }

    private void CopyRows(Row[] rows, int count)
    {
        var offset = 0;
        while (offset < count)
        {
            if (_used == _active.Length)
                Grow();
            var length = Math.Min(count - offset, _active.Length - _used);
            Array.Copy(rows, offset, _active, _used, length);
            offset += length;
            _used += length;
            Count += length;
            _version++;
        }
    }

    public bool Contains(Row row)
    {
        for (var index = 0; index < Count; )
        {
            var length = Math.Min(PageSize, Count - index);
            if (Array.IndexOf(PageFor(index), row, 0, length) >= 0)
                return true;
            index += length;
        }
        return false;
    }

    public IEnumerator<Row> GetEnumerator() => Enumerate(_version);

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    private IEnumerator<Row> Enumerate(int version)
    {
        CheckVersion(version);
        for (var start = 0; start < Count; )
        {
            var page = PageFor(start);
            var length = Math.Min(PageSize, Count - start);
            for (var i = 0; i < length; i++)
            {
                yield return page[i];
                CheckVersion(version);
            }
            start += length;
        }
    }

    private void CheckVersion(int version)
    {
        if (version != _version)
            throw new InvalidOperationException("The collection was modified during enumeration.");
    }
}
