# Direct 1BRC CSV queries

These historical snapshots explain the Medium direct-engine comparison. They use
the same City and Temperature schema, aliases, 24-worker setting and semicolon
reader as the measured queries. They are separate from the synthetic resident
observations. The path in each query refers to the benchmark container's data
volume. Inspecting the samples requires no local copy of that input.

| Sample | Where to look |
| --- | --- |
| [Decimal](decimal.cs) | The ordered partition attempt precedes the chunk fallback. The generated worker checks decimal bounds and accumulates local groups. |
| [Double](double.cs) | The original ordinary average uses an ordered loop over chunks. Each row visits the group dictionary before the floating-point addition. |
| [Filtered decimal](filtered.cs) | The source accepts the predicate with no residual. The query attempts the same partition transfer as unfiltered decimal. |

Compare [the revised double loop](double-ordered.cs) with [the original](double.cs).
Both queries use ordinary Avg over the same double column. The revised plan
passes the configured parallelism to the provider. Workers collect non-null
values in pages and recycle storage across keys within each partition. Apply
visits each key's values in source order across all blocks. Count(*) receives
the total row count separately so nulls still count.

## When the engine can use ordered aggregation

With full parallel execution, a source offering query-scoped rows and ordered
partitions can use this strategy for a direct scan grouped by one or more
supported stable keys. Use ordinary Sum or Avg on a stable double column.
Min, Max, Count of that column and Count(*) can accompany the totals.
These examples use a semicolon-delimited file with a header row and the
columns Account, Branch and Delta. Run each query separately.

```sql
table Ledger { Account: string, Branch: int, Delta: double };
couple separatedvalues.semicolon with table Ledger as Records;
select Account, Avg(Delta)
from Records('/tmp/ledger', true, 0)
group by Account order by Account
```

```sql
table Ledger { Account: string, Branch: int, Delta: double };
couple separatedvalues.semicolon with table Ledger as Records;
select Account, Branch, Sum(Delta), Avg(Delta), Count(*), Count(Delta)
from Records('/tmp/ledger', true, 0)
group by Account, Branch order by Account, Branch
```

The planner uses the column types and source capabilities. Input names, file
paths and row counts play no role in selecting this strategy. Separate value
columns, residual predicates, aggregate filters and global totals stay on
existing paths. A provider can decline before consuming rows. When a block
exceeds the memory budget, the provider replays that uncommitted block and
continues in order.

A partition attempt can return false. The historical CSV reader declined scans
with an accepted predicate before reading the first block. The chunk loop then
performed the reduction. Inspect both the generated branch and the provider
when diagnosing a similar slowdown. Changing Avg to ParallelAvg permits
different rounding and changes the query contract.

To reproduce the captures, use the direct worker's declared SQL with the
corresponding SeparatedValues schema, invariant culture and the normal
CompileForInspection options. Set the assembly name to Weather_ followed by the
lowercase variant. Keep the logical, physical, planning and execution sections
alongside the C# source. Normalize LF and replace the schema diagnostic `elapsedMs`
value with `<omitted>`. The manifest hashes the resulting UTF-8 files.
These captures document the original strategy and remain fixed as the engine evolves.
