using System.Collections;
using System.Collections.Generic;

namespace Musoq.Schema.DataSources;

internal interface IRetainedSourceChunks
{
    bool RetainsSuppliedChunks { get; }
}

internal sealed class RetainedSourceChunks<T>(IEnumerable<IReadOnlyList<T>> chunks)
    : IEnumerable<IReadOnlyList<T>>,
        IRetainedSourceChunks
{
    public bool RetainsSuppliedChunks => true;

    public IEnumerator<IReadOnlyList<T>> GetEnumerator() => chunks.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
