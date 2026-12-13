# Runtime extraction performance review

The [per-case measurements](runtime-extraction.csv) compare the engine at
`20cd2d395` with the extraction at `c4c0d9592` and the two runtime changes
described below. These are local measurements on Windows, Core Ultra 9 285K,
.NET 10.0.16 and SDK 10.0.405. They do not form an Official history train.

## How to read the measurements

Each row gives the elapsed mean in nanoseconds, coefficient of variation in
percent and allocated bytes per operation. Positive time deltas mean slower
execution. The last column compares the reported confidence intervals.
Cold compilation has no allocation metric. A few Short runs reported zero
allocations for workloads that build tables. Treat those readings as missing
and inspect the repeat measurements.

- `all` covers the 303 out-of-process Local Short cases on both clean revisions.
  The runner verified both runs and found every case comparable. The benchmark
  source edits only import moved types. Generated C# changed across the catalog.
- `a` repeats 63 pairs in reverse order, including slowdowns of at least 5%,
  allocation increases over 64 bytes and the wide query. `b` and `c` use the
  longer Default job on lifecycle and execution cases with persistent differences.
- `p` and `q` compare all 18 affected serial scan and filter cases against
  the original baseline after allowing the JIT to inline the array segment loop.
  `r` includes fresh reverse-order Short pairs. The medium unordered scan changed
  from 151.7 to 131.9 microseconds in this repeat.
- `x` compares the three affected consolidation sizes after copying generated
  rows into a fixed-size typed array. Exact list type identity protects the
  enumeration contract of derived lists. The fallback handles other enumerables.
  The two optimizations produced no generated snapshot changes.
- `z` records fresh reverse-order Default pairs for the remaining timing
  concerns. The small consolidation case measured 23.2 to 20.0 microseconds.
  The medium 50% filter measured 105.3 to 81.7 microseconds. The 4 KiB binary
  case measured 7.2% slower with overlapping intervals.

## Interpretation

The initial median per-case time change was −0.5%. Allocations decreased in
281 cases. The small wide table repeatedly saved 11,296 bytes per operation.
Loading the group artifact added about 1% in allocations in the longer run.
An experimental change to the public table enumerator was rejected after
a separate 303-case run and 61 repeat pairs showed a larger scan regression.

Warm scan compilation and the large scalar aggregate deserve monitoring.
Both were slower in the Default pairs, by 7.6% and 7.7% in the last pair.
To check process variability, six additional fresh process pairs alternated
revision order and called the same benchmark methods with server GC. Each
process ran ten windows of at least 800 ms. The median of the final six windows
per process gave cross-process medians of 412.6 to 402.8 microseconds for
compilation and 9.99 to 9.53 ms for the aggregate. The direction varied across
processes. These controls do not establish a general speedup or rule out a
regression under BenchmarkDotNet. Retain the two cases for release follow-up.

## Deployment probe

[Measure-Runtime.ps1](../../scripts/compatibility/RuntimeProbe/Measure-Runtime.ps1)
compares the same ordered 1,000-row query and checks every ID on each execution.
The separate host binds a previously compiled runnable. Its preparation omits
SQL compilation. The process time includes startup, preparation, a first run,
ten warmups, 1,000 measured iterations and reporting. Payload counts DLLs
and JSON files in these two build outputs, including dependencies.

| Median | Compile in process | Standalone |
| --- | ---: | ---: |
| Preparation | 1,684.09 ms | 68.78 ms |
| First execution | 10.79 ms | 8.86 ms |
| Warm execution | 88.51 µs | 86.46 µs |
| Allocated bytes per run | 60,479 | 60,293 |
| Working set | 204,513,280 B | 62,402,560 B |
| Whole process | 1,869.08 ms | 229.26 ms |
| Payload | 42,724,795 B | 2,354,353 B |

These five-process medians precede the package version bump. The original
17.1.0 in-process probe measured 93.03 µs warm and 60,768 bytes per run
across three processes. The principal benefit here is the smaller execution
deployment. A host that still compiles SQL incurs compilation costs.

Raw run receipts, patch hashes and control measurements for this review are
retained locally under `.artifacts/runtime-extraction/wave12`, `.artifacts/r18*`,
`.artifacts/r12*` and the pinned baseline worktree at `.artifacts/b18`.
The probe logs identify the individual output directories.
