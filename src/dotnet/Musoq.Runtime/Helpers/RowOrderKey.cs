using Musoq.Runtime.Tables;

namespace Musoq.Runtime.Helpers;

public sealed record RowOrderKey(Func<Row, object> Selector, bool Descending, int NullOrdering = 0);
