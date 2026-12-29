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
