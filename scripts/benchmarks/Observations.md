# Reproducing grouped observation performance

Run from the Core repository root. The local EP_P1 cases synthesize typed readings
and never read an external dataset. Use 100, 10000 and 100000 as custom sizes.
Each row cycles through 413 station keys. Temperature in tenths is
`(i * 97 % 1999) - 999` for zero-based row index `i`. Each batch holds up to
4,096 rows. [The case catalog](../../src/dotnet/Musoq.Benchmarks.Scenarios/ObservationScenarios.cs)
defines the SQL and permissions.

## Time the engine

Choose a fresh output directory for each run. Run one job at a time on an idle
machine. Run the same command with the other sizes for the full 252-case matrix.

```powershell
$size = 100000
$run = ".artifacts/observations/$size"
./scripts/benchmarks/Run-Benchmarks.ps1 -Action List -Filter 'EP_P1_*' -Size $size -Json
./scripts/benchmarks/Run-Benchmarks.ps1 -Mode Local -Job Short -Filter 'EP_P1_*' -Size $size -Output $run -Json
./scripts/benchmarks/Run-Benchmarks.ps1 -Action Verify -RunDirectory $run -Json
```

A01 through A07 isolate count, sum, average, extrema and combinations.
A08 computes minimum, average, maximum and count. A09 adds sum.
A10 through A12 exercise explicit parallel floating-point aggregates.
Use `-Filter 'EP_P1_A08_DecimalAllPartitions*'` with `-Job Balanced` for
a longer check of a single query. Review `measurements.json` for uncertainty,
allocations, sample counts and raw reports. Follow the
[comparison procedure](../../src/dotnet/Musoq.Benchmarks/DEVELOPMENT.md#verifying-performance-changes)
for clean baselines and source patches.

Resident permits concurrent row processing. Partitions offers ordered partition
consumption. Neither guarantees a parallel plan. Positive adds a residual
temperature filter here. Ordinary floating-point average retains input order.
ParallelAvg permits regrouping and can produce a different rounded result.

## Check the executed loop

Compare the [tracked C# and plans](../../src/dotnet/generated-code-samples/observations)
with instrumentation disabled and full. Full instrumentation can change the
strategy. Run ObservationSampleTests to verify the manifest and sample bytes.
Set MUSOQ_OBSERVATION_PREVIEW to 1 only when generating a preview under
`.artifacts/p1/observations`. Clear it before verification.

Build scripts/benchmarks/CoreProbe in Release. Supply the path of a trusted
ilspycmd.dll to [Inspect-Observations.ps1](Inspect-Observations.ps1) using
`-IlSpyDll`, and a fresh directory under `.artifacts` using `-Output`.
Check each query manifest, assembly, IL and native listing. Follow
ComputeShapeRows through TryConsumePartitions and TryAdd to Accumulate.
For new keys, inspect FindGroup, ReserveBytes and TryCharge in Musoq.Runtime.
A method may be inlined. Check the caller and JIT tier before drawing conclusions.

Use the separate [offline Musoq trace recipes](CoreProbe/observations/README.md)
to attribute sampled allocation and GC events. Keep timing runs free of tracing,
disassembly and competing builds.

## Check CSV delivery separately

In a matching Musoq.DataSources checkout, build
`Musoq.DataSources.SeparatedValues.Benchmark` in Release against the intended
Core packages. Verify the runtime DLL against the selected private feed when
comparing unpublished builds sharing a package version. Invoke the benchmark
DLL with `observations <fresh-output-directory> 21` and redirect stdout to JSONL.
The probe generates its own CSV files and checks every output after timing.
Compare medians for identical size, variant, width, block mode and worker count.

Check AcceptedPredicate, Offered, Accepted, Committed, Rejected and Chunks.
An accepted filter is distinct from an accepted partition request. Wide rows
exercise automatic parallel framing. Small blocks force multiple partitions on
a narrow synthetic file. Keep these results separate from automatic narrow scans.
CSV timings include parsing, materialization and execution. They cannot establish
a billion-row time or a comparison against another engine.
