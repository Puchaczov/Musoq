# Profiling grouped observations

Use a disposable offline Linux container with no host mounts. Provide dotnet 10,
dotnet-trace under /tools, a published CoreProbe under /tmp/probe, the Musoq CLI
with the dotnet diagnostics datasource under /tmp/cli and this directory under
/tmp/observations. Use LF for collect.sh. Run once per case in a fresh workspace.

```sh
sh /tmp/observations/collect.sh EP_P1_A08_DecimalAllPartitions
```

Also capture A08_DecimalPositive, A08_DoubleAll and A12_DoubleAll with the same
EP_P1_ prefix and Partitions suffix. Inspect the JSON inside the container.
Keep traces, stacks, paths and process information private. Discard the container
after reviewing coverage and recording aggregate findings.

Check quality and the two marker rows first. Require one start followed by one
stop in the same process, zero lost events and the expected measurements.
The marked interval covers 500 executions at 100,000 rows after eight warmups.
Caller and JIT summaries include setup. Sampled threads can be waiting and include
runtime threads. Allocation ticks are estimates. Empty contention results do not
establish zero contention. Use the uninstrumented benchmark runner for timing.

In the initial four captures CPU samples were unavailable. Partitioned decimal
and explicit ParallelAvg showed about 608 and 502 MB of sampled group allocations
and 66 and 58 GC pauses. Filtered serial decimal and ordered double showed about
24 and 21 MB and 5 and 4 pauses. Check partition state reuse and cardinality
before increasing parallelism. These resident inputs exclude CSV decoding.

## Text event runs

Use the same isolated environment and the same working directory as above. For example, run
`sh /tmp/observations/collect.sh EP_Text_Main_Fixed`. The text profile measures 80 executions of
100,000 rows after eight warmups. Each ID needs a fresh output location. Select the seven Main
cases and Feature_Nested, Feature_RepeatChild, Feature_Switch and Feature_Partial from the text
sample manifest. Keep the CLI and the diagnostic provider outside the measured process.

Verify matching start and stop markers and capture coverage for each process. Compare sampled
allocations for strings, generated types, intermediate rows and arrays. Nested generated types may
appear without a namespace. Group by type within a single query. Divide sampled bytes by 8 million
for an estimate per input record. Use Local execution results for allocation totals.

The text-stacks query counts matching frames during execution. Multiple frames may belong to one
sample. Inspect leaves and workers separately. The text-jit query includes warmup and reference
executions. Check method names against the selected assembly. Missing CPU samples and incomplete
thread coverage restrict attribution to observed stacks. Avoid drawing CPU utilization conclusions
from these counts. Check for GC pauses that overlap the interval when interpreting boundaries.

### Check parallelism limits

Build CoreProbe in Release, then run each limit in a separate process outside the trace session.

```powershell
$probe = 'scripts/benchmarks/CoreProbe/bin/Release/net10.0/CoreProbe.dll'
foreach ($limit in 1, 2, 4, 8, [Environment]::ProcessorCount) {
    dotnet $probe text-degree EP_Text_Feature_Chained 100000 $limit
}
```

The probe compares every column in sequence with a separate single-worker compilation before
and after timing. It consumes rows into a list, checks the count and reports 11 batches of five
executions after six warmups. Use the same input size and repeat in reverse order. A degree
limit alone does not establish that workers ran. Inspect the physical plan, generated loop and
trace coverage. Use the Local runner for end-to-end benchmark comparisons.

## Binary sensor runs

Use the same disposable offline environment as for text. Run `sh /tmp/observations/collect.sh EP_Binary_Main_Header`
for the first case. Repeat with Bits, Conditional, Variable, Malformed, Selective and Nested. Include
`EP_Binary_Feature_Partial`, `EP_Binary_Feature_Unaligned` and `EP_Binary_Full` as additional controls.

Check the process and start and stop markers and validate trace quality before interpreting the results.
There are 16 measured executions after eight warmups. At 100,000 input frames per execution the denominator
is 1,600,000 frames. Divide by the decoded observation count separately when comparing batch sizes.
Group sampled allocations by generated child, container, byte array, repeat storage and intermediate rows.
The stack query counts observed frames within the markers. JIT results include setup and reference compilation.
Use the paired Local measurements for allocation totals and elapsed time.

## Classified Search records

Run each EP_Search_Snn ID in its own directory with the offline procedure above.
The probe executes 80 times after warmup. These workloads start with classified
records. A line with two hits contributes one line or two occurrences according to
the selected scenario. Compare the number of classified inputs, emitted rows and
result rows separately. Query the marked interval with allocations.sql, gc.sql,
contention.sql and search-stacks.sql. The search-jit query includes startup.

For an external source probe, reuse the same event provider and start/stop convention.
Check the trace for exactly one pair of markers per process. Report file scanning
and decoding separately from the classified workloads.
