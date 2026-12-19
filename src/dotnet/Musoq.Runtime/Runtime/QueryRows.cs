using System.Collections.Generic;
using Musoq.Runtime.Tables;

namespace Musoq.Runtime;

public static class QueryRows
{
    public static QueryShardedEnumerable<T> FromShards<T>(IReadOnlyList<ValueShard<T>> shards)
    {
        return new QueryShardedEnumerable<T>(shards);
    }

    public static QueryRowShardedEnumerable<TRow> FromRowShards<TRow>(IReadOnlyList<RowShard<TRow>> shards)
        where TRow : Row
    {
        return new QueryRowShardedEnumerable<TRow>(shards);
    }
}
