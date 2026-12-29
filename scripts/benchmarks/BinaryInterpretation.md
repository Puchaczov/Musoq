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
