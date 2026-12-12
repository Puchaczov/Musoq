using Musoq.Runtime.Tables;

namespace Musoq.Runtime.Helpers;

public readonly record struct TypedRowOrderKey<TRow>(Func<TRow, object?> Selector, bool Descending, int NullOrdering)
    where TRow : Row;
