# Measuring binary interpretation

The Local workload family `EP_Binary_*` uses resident byte buffers. Compilation, buffer generation and reference
checking take place outside the measured query. Each standard size supplies 1,000, 10,000 or 100,000 frames.
Frame i contains 1 + (i modulo 7) observations. Each observation contains

- one flag byte, with low three mode bits and high five quality bits
- a signed big-endian 16-bit channel and a signed little-endian 32-bit measurement
- a byte count and zero through 31 payload bytes

The damaged profile truncates every seventeenth frame, including frames with valid preceding observations.
Discard the entire failed frame. The separate Dense control packs N observations into buffers of at most
1,000. Feature controls use 22-byte calibration headers for independent cursor, type and composition checks.

Use `-Action List -Filter 'EP_Binary_*' -Json` with the [runner](Run-Benchmarks.ps1) to inspect the matrix.
Compare Local Short measurements at the same size, then confirm the primary cases using Local Balanced.
Verify each result directory. For timing and admission rules see the [measurement contract](../../src/dotnet/Musoq.Benchmarks/README.md).

Build [CoreProbe](CoreProbe/README.md) in Release and run `binary All 100000 1` for the raw reader comparison.
Replace All with Header, Bits, Variable, Conditional, Nested, Malformed or Selective to isolate one case.
The last argument limits Musoq workers. Each JSON line records the input volume, accepted count and sum,
and eleven fully consumed execution times in milliseconds after six warmups. The raw reader performs direct
field access with bounds checks. Compare it with the paired probe measurements and report BenchmarkDotNet
results separately. The raw reader has no SQL planning, row abstraction or reusable schema model.

## Choosing a control

The [scenario definitions](../../src/dotnet/Musoq.Benchmarks.Scenarios/BinaryEventScenarios.cs) include
the SQL, aliases and synthetic input generator. For a permanent regression check, choose the workload
that exercises the part of execution under review. Each has all three standard sizes.

| Catalog workload | Local equivalent | What the consumer needs |
| --- | --- | --- |
| `B29_BinaryBatchAggregate` | `EP_Binary_Main_Header` | Count and sum of signed measurements |
| `B29_BinaryBatchLength` | `EP_Binary_Main_Variable` | Count and sum of payload lengths |
| `B29_BinaryNestedBatch` | `EP_Binary_Main_Nested` | Count and sum from an exact nested substream |
| `B29_BinaryTolerantBatch` | `EP_Binary_Main_Malformed` | Count and sum after discarding damaged frames |
| `B29_BinaryBatchFull` | `EP_Binary_Full` | All output columns, including owned bytes |

Check the [generated header query](../../src/dotnet/generated-code-samples/binary/EP_Binary_Main_Header_Disabled.cs)
for `binary batch reduction`. This plan validates the whole frame before consuming any records.
It can reuse storage when a single expansion feeds only supported built-in count and integer sum
expressions. It also handles a direct payload length, a simple integer conditional and a fixed
nested field. Validation still checks record lengths and the configured iteration limit.

Filters, ordinality, arbitrary calls and escaping records keep their ordinary consumption paths.
The [full output query](../../src/dotnet/generated-code-samples/binary/EP_Binary_Full_Full.cs)
retains its records and payloads across later reads. Constraints, dynamic offsets and layouts
without a provable record boundary require general decoding. Use strict failures and an observed
tolerant run to verify diagnostic codes. A damaged frame must contribute zero records, including
any valid prefix.

## Local measurements on 28 December 2026

The baseline was `456b6586e` with the new fixtures and unchanged engine. The candidate used the
engine sources committed as `03a675143`. Both ran on Windows x64, an Intel Core Ultra 9 285K with
24 logical processors and .NET 10.0.16. BenchmarkDotNet used server GC and the Stream API.
The runner matched 139 pairs across three verified Local comparisons. All 15 new catalog entries
passed Local checks and had no historical counterpart. Running those 15 cases together on Local
Balanced took 10 min 54 s. The full overnight budget remains unverified. Execution timings exclude
file input, compilation and CLI startup. No Official campaign or external benchmark dataset was used.

### Primary queries at 100,000 frames

Local Balanced means cover one execution per operation. The valid input held 9,399,871 bytes and
399,995 observations. The damaged input held 9,388,105 bytes and yielded 376,463 observations.
The before and after confidence intervals were disjoint for all seven cases. Speedup divides
the baseline mean by the candidate mean. Allocations are bytes per query.

| Query | Before ms | After ms | Speedup | Before bytes | After bytes |
| --- | ---: | ---: | ---: | ---: | ---: |
| Header | 85.27 | 1.90 | 44.93× | 137,563,028 | 4,682 |
| Bits | 95.85 | 1.91 | 50.27× | 143,964,768 | 4,905 |
| Variable | 88.32 | 1.90 | 46.48× | 137,564,309 | 4,681 |
| Conditional | 84.68 | 1.95 | 43.40× | 137,563,191 | 4,682 |
| Nested | 122.71 | 1.96 | 62.58× | 195,164,453 | 6,698 |
| Malformed | 84.37 | 3.08 | 27.37× | 138,276,532 | 10,450,582 |
| Selective | 85.52 | 1.88 | 45.46× | 137,564,823 | 4,681 |

The six valid workloads saved over 99.99% of allocated bytes. The damaged workload saved 92.44%.
These measurements predate [reader reuse across failures](#reader-reuse-across-failures).
At the measured revision a rejected frame reset the reader, forcing the next valid frame to rebuild
its storage.

### Raw C# reference

[BinaryProbe](CoreProbe/BinaryProbe.cs) independently walks the buffers with spans and checks
the count and sum on every invocation. It reads only the fields needed for each reduction.
Both revisions agreed with the reference at all three sizes. The table shows medians at 100,000
frames with a worker limit of 24. The ratio divides the candidate query median by the span loop
median from the same probe process. This separate harness used workstation GC and a short warmup.
Avoid comparing these ratios with the BenchmarkDotNet times above.

| Query | Before ms | After ms | Raw C# ms | After / raw |
| --- | ---: | ---: | ---: | ---: |
| Header | 230.979 | 5.079 | 0.420 | 12.1× |
| Bits | 226.783 | 4.736 | 0.520 | 9.1× |
| Variable | 229.400 | 5.247 | 0.498 | 10.5× |
| Conditional | 218.089 | 4.983 | 0.531 | 9.4× |
| Nested | 315.351 | 4.763 | 0.474 | 10.0× |
| Malformed | 210.538 | 4.653 | 0.470 | 9.9× |
| Selective | 202.981 | 4.878 | 0.596 | 8.2× |

The probe also checked limits of 1, 4 and 12 on the candidate. A higher limit gave no consistent
improvement. The generated plan still validates record boundaries, decodes into typed storage and
iterates that storage to reduce it. The specialized reader accumulates directly during one traversal.

### Wider coverage

Local Short covered all 29 synthetic scenarios at all three sizes. Across the primary seven, the
speedup range was 11.05–25.87× at 1,000 frames and 23.79–56.04× at 10,000 frames. The remaining
controls use 100,000 inputs each. Dense uses 100,000 observations in 100 buffers. The scan omits
interpretation. Small differences in Short means can fall within overlapping intervals.

| Control | Before ms | After ms | Speedup | Before bytes | After bytes |
| --- | ---: | ---: | ---: | ---: | ---: |
| `Dense_Header` | 9.44 | 0.57 | 16.67× | 25,615,012 | 82,297 |
| `Validate` | 33.42 | 2.62 | 12.75× | 109,970,972 | 4,500,049 |
| `Field` | 81.72 | 40.56 | 2.02× | 133,173,393 | 79,000,031 |
| `Full` | 77.30 | 40.84 | 1.89× | 136,370,953 | 82,200,041 |
| `Group` | 87.48 | 48.82 | 1.79× | 137,567,267 | 83,394,699 |
| `Ordinal` | 82.66 | 41.68 | 1.98× | 133,172,049 | 79,000,097 |
| `Scan` | 1.33 | 1.29 | 1.03× | 4,021,695 | 4,021,704 |
| `Feature_Counted` | 3.57 | 2.15 | 1.66× | 20,002,152 | 5,602,127 |
| `Feature_Embedded` | 6.91 | 6.35 | 1.09× | 35,202,188 | 28,802,163 |
| `Feature_Fixed` | 2.70 | 2.02 | 1.33× | 12,802,100 | 5,602,127 |
| `Feature_Generic` | 15.07 | 12.12 | 1.24× | 69,602,737 | 54,402,420 |
| `Feature_Inheritance` | 2.75 | 1.40 | 1.96× | 15,202,120 | 2,402,086 |
| `Feature_Lax` | 4.81 | 3.98 | 1.21× | 22,402,174 | 15,202,203 |
| `Feature_Offset` | 2.22 | 1.64 | 1.35× | 8,802,072 | 2,402,092 |
| `Feature_Optional` | 2.95 | 1.60 | 1.84× | 15,202,120 | 2,402,092 |
| `Feature_Parent` | 6.96 | 6.66 | 1.05× | 41,602,270 | 34,402,321 |
| `Feature_Partial` | 20.86 | 1.12 | 18.57× | 98,402,964 | 2,402,060 |
| `Feature_Primitives` | 2.70 | 1.94 | 1.39× | 11,202,091 | 3,202,125 |
| `Feature_Sentinel` | 5.26 | 3.62 | 1.45× | 27,202,277 | 12,802,214 |
| `Feature_String` | 4.34 | 2.92 | 1.49× | 19,202,152 | 6,402,125 |
| `Feature_Switch` | 3.51 | 2.78 | 1.26× | 20,802,154 | 13,602,107 |
| `Feature_Unaligned` | 3.58 | 2.27 | 1.57× | 15,202,121 | 2,402,092 |

Full output saved 39.72% of allocated bytes. All 15 feature cases allocated less. Most feature cases
fell short of a twofold speedup. Generic arrays still construct child objects, and parent-dependent
reads retain their binding requirements. Partial metadata reads benefit when the consumer needs
only cursor and status information. The existing `B32_Partial` control stayed near its baseline.
The large recursive chunks control took 19.07 ms versus 18.60 ms with overlapping intervals.

Another 45 Local Short controls covered existing binary execution, compilation and artifact loading.
Eight warm compilation cases were repeated in reverse revision order using Local Balanced.
Changes ranged from 2.62% faster to 2.94% slower. Wide scan and correlated fallback compilation were
2.94% and 2.84% slower with disjoint intervals. Substream compilation allocated 3.38% more.

### Diagnosing changes

Use [Inspect-Observations](Inspect-Observations.ps1) with `-Binary` and follow the
[offline profiling procedure](CoreProbe/observations/README.md#binary-sensor-runs).
The 56 generated samples cover 28 interpreter queries in both Disabled and Full instrumentation modes.
The separate IL and native inspection used 1,000 frames in tiered and optimized processes on each
revision. These modes describe different settings from query instrumentation.

In the baseline header IL, look for `List<Sensor>.ToArray` and `newobj` for `Statement1Row0`.
The candidate IL checks `__MusoqCountRecords` and iterates `__MusoqBatchRows` without constructing
that intermediate row. In optimized x64 code the valid branch checks capacity and slot occupancy,
loads the length byte at offset 7 and reads the 32-bit measurement at offset 3. The list copy is
still present on the failure path. Static allocation sites alone cannot show their runtime frequency.

Offline profiling used 16 executions of 100,000 frames per capture. The baseline header trace
sampled about 917 MB of sensor objects, 275 MB of byte arrays, 248 MB of sensor arrays and
152 MB of intermediate rows of type `Statement1Row0`. The optimized header trace sampled
about 0.11 MB of sensor arrays. Sampling estimates cover all 16 executions. Use the per-query
allocations above for totals.

All 20 captures had matching start and stop markers and zero lost events. Header went from 132
observed GC pauses inside the markers to none, malformed from 132 to 9 and full output from
126 to 77. There were no CPU samples. Thread sampling was incomplete in 18 captures. The baseline
partial, unaligned and full controls each lacked one allocation stack. Use these profiles to
locate allocations and GC activity. They cannot establish CPU shares or absence of contention.

### Reader reuse across failures

The damaged-input trace at `03a675143` attributed about 136 MB to sensor objects, 23 MB to sensor
arrays and 8 MB to readers across 16 executions. The
[current tolerant loop](../../src/dotnet/generated-code-samples/binary/EP_Binary_Main_Malformed_Disabled.cs)
keeps the private reader separate from its nullable result. Look for `retain reader on failure`
in the execution plan. The first attempt initializes the reader even if it rejects the frame.
A failed attempt produces no rows. The next valid frame overwrites every required field and exposes
only its own record count. The buffer can keep capacity for the largest accepted batch until the
execution ends. The configured repeat limit still applies.

Check `B29_BinaryTolerantBatch` at each size and use `EP_Binary_Main_Header` as a valid control.
Include consecutive failures, an invalid final observation after a valid prefix, an empty frame
and a small frame following a large one. Verify counts, sums, cancellation and observed failure
codes across executions. A projection that returns records or payloads must retain independent
storage. Its plan must omit this reuse decision.
