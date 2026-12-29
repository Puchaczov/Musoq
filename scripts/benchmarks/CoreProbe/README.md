# Core execution probes

Build once from the repository root with `dotnet build scripts/benchmarks/CoreProbe -c Release --nologo --verbosity quiet`.
Use a fresh process for each invocation, with no debugger and no overlapping builds, tests or measurements.

```powershell
$probe = 'scripts/benchmarks/CoreProbe/bin/Release/net10.0/CoreProbe.dll'
foreach ($shape in 'half', 'page', 'empty') {
    foreach ($settings in 'default', 'custom', 'declared') {
        1..7 | ForEach-Object { dotnet $probe compile cold $shape $settings }
        dotnet $probe compile warm $shape $settings
        dotnet $probe compile trace $shape $settings
    }
}
```

The range fixture contains 100,000 consecutive integers starting at zero. The three shapes select the upper half,
the top 16 descending values and an empty result. Each uses the same public provider type, SQL within the pair,
assembly name and instrumentation options. The custom resolver supplies no settings. The declared case
supplies a required execution setting.

Cold measures the first preparation in a fresh process. Warm reports separate preparation and disposal,
in-memory artifact loading and disposal, full execution including enumeration, and provider construction.
Compilation and input generation precede execution timing. Results are checked against the range outside
measurement and the timed read consumes every projected value. Trace enables compilation events and
counts metadata and resolver calls across one initial and eight subsequent compilations. Nested phase
intervals overlap their parent. Exclude traces from latency comparisons.

Standard output contains one JSON object per line. Each measured series records milliseconds and
process-wide allocated bytes per operation after six warmups. Compare medians and interquartile ranges
on matching runtime, processor and GC settings. Preserve raw runs and repeat noisy comparisons in reverse
order. These development probes are separate from the canonical benchmark catalog.

## Quantified subqueries

Run `dotnet $probe reuse` for 4,096 outer integers compared with ALL over the integers 0 through 5.
The first two cases differ only in provider permission. The correlated control uses the outer value
modulo seven as its bound. The untimed check counts source openings and reads one row per chunk
to observe early termination. Timing uses ordinary 4,096-row chunks without diagnostic counters.

Run `group` for full grouped COUNT over 100,000 rows. Severity and ServiceName use the engine.
The two string loops isolate ordinal dictionary counting versus per-run ID assignment, counting
and key reconstruction for non-null names. Compare these loops to each other. The separate
liveBytes diagnostic samples the managed heap delta at first result for queries and just before
enumerating dictionaries for the loops. This is noisy and excludes fixture data.

Run `page` for shuffled scores with seed 244 and immutable 257-character output inputs.
Each first-row measurement includes enumerator disposal. The diagnostic samples live managed
memory after chunks 6, 12, 18, 24 and 25 and at first yield, relative to a collected heap with
fixtures already live. This sampled high-water mark can miss short-lived allocations. Inspect
the printed plan and generated call sites alongside first and full consumption.

Run `filter` for service membership. The 50,000 event rows span 1,000 service IDs plus NULLs.
Full reads check every body and the joined multiset. The first-read sink checks existence without
assuming an order. The conditional provider adapter compiles only with the optional Core contract.
Earlier revisions execute the same source, inputs and SQL with no offer. Compare disabled, provider
decline and acceptance within each selectivity. Timings include the build and offer.
The accepting provider stops testing keys if at least 250 of its first 256 events survive.
This local heuristic permits extra candidates and leaves the join responsible for final checks.

Run `size` to compare 20,000 256-byte structs with 60,000 16-byte structs, including
a one-sided projection, equal widths, duplicates, NULLs and low confidence. Seed the left build
with exact row counts and no key statistics. Withhold the left count for the stable right-side
fallback, keeping the right count exact. Each control checks the actual build side. The automatic
case supplies optional typed statistics on supporting revisions. The diagnostic estimates live
managed bytes at the first yielded row after a full warmup, with fixture arrays already live.
Check the recorded generated dictionary declaration for payload and capacity.

## Grouped observation disassembly

Build CoreProbe in Release. From the repository root run the following with a trusted ILSpy command line DLL (tested with 10.1.1.8388).

```powershell
./scripts/benchmarks/Inspect-Observations.ps1 -IlSpyDll $ilSpyDll -Output .artifacts/p1/disassembly
```

The probe compares every materialized value after artifact reload with ordinary execution. Match the assembly name in query.json to ComputeShapeRows_compiled_0 in query.il and the corresponding assembly listing. Look for Accumulate on partitioned paths. The two processes use default tiering and forced full optimization respectively. Inspect the JIT header for the actual tier. Dynamic methods can receive FullOpts immediately even in a tiered process. Keep binaries, disassembly and machine-specific measurements outside Git. Use the local benchmark runner for timing.

## Text interpretation disassembly

Build CoreProbe in Release and use a fresh destination for each comparison.

```powershell
./scripts/benchmarks/Inspect-Observations.ps1 -Text -IlSpyDll $ilSpyDll -Output .artifacts/txt/before
```

The text manifest selects the primary and extended scenarios. Use `-Cases Main_Fixed,Main_Optional`
for a subset. Text inputs accept 1000, 10000 and 100000 rows. Each process warms eight times,
runs 32 executions and checks values after artifact reload and again after the final execution.
Compare the assembly identity in query.json with the matching query type in query.il and the
native listing. Ignore the reference query. Follow BuildCte and iterator MoveNext into ReadAt
and its field readers. Check the actual JIT tier and allocations in the caller when a helper
has been inlined. Use Local benchmark timings separately.

## Binary interpretation disassembly

Build CoreProbe in Release and use `Inspect-Observations.ps1 -Binary` with the same ILSpy and output
parameters as for text. The manifest selects all binary readers. Use `-Cases Main_Header,Main_Nested`
for a smaller selection. The supported sizes are 1,000, 10,000 and 100,000. Warmup runs eight times
before 16 measured executions. The probe verifies the reloaded query against ordinary compilation before
and after execution. Independent expected results live in the benchmark tests.

Inspect the aggregate and APPLY loops, generated ReadAt methods, array copies, status calls and allocation
helpers in each native listing. Check for inlining in the caller. Count distinct allocation sites separately
from sampled or measured allocations. See [binary controls](../BinaryInterpretation.md) and the
[offline procedure](observations/README.md#binary-sensor-runs).

## Search query disassembly

Run the following command after building CoreProbe and setting the ILSpy path as above.

~~~powershell
./scripts/benchmarks/Inspect-Observations.ps1 -Search -IlSpyDll $ilSpyDll -Output .artifacts/search-disassembly -Size 1000
~~~

Use a fresh destination. The default selection covers all twelve classified Search scenarios.
The input sizes are 1000, 10000 and 100000. Inspect the iterator, count branches, source
row construction and cancellation in the optimized and tiered listings. Verify the actual JIT tier
and query assembly identity. See [offline profiles](observations/README.md#classified-search-records).
