# Checking text interpretation performance

Start with the [measurement contract](../../src/dotnet/Musoq.Benchmarks/README.md)
and [performance workflow](../../src/dotnet/Musoq.Benchmarks/DEVELOPMENT.md#verifying-performance-changes).
Use a new output directory for each run. Keep both revisions on the same host, runtime, GC,
job and input size. Finish any builds, tests and profiling before starting a measurement.

## Choose a workload

[TextEventScenarios](../../src/dotnet/Musoq.Benchmarks.Scenarios/TextEventScenarios.cs) prepares
deterministic event strings in 4,096-row chunks. The base profile alternates thermal states,
varies payload length and truncates every seventeenth record. Specialized profiles exercise
composition and matching. [TextEventTests](../../src/dotnet/Musoq.Benchmarks.Tests/TextEventTests.cs)
checks expectations independently. Keep these checks separate from timing.

| Local filter | What the comparison measures |
| --- | --- |
| `EP_Text_Scan-*` | Read resident messages and IDs without interpretation |
| `EP_Text_Validate_*` | Count successful parses without exporting fields |
| `EP_Text_Field_*` | Return the selected field and source ID |
| `EP_Text_Full_*` | Return all declared values and source ID |
| `EP_Text_Project_*` | Export one inherited, nested or partially parsed field |
| `EP_Text_Main_*` | Count matches for delimiters, escapes, fixed widths, malformed records, optional fields, regex and Unicode |
| `EP_Text_Feature_*` | Check balanced delimiters, unmatched switch arms, captures, chaining, inheritance, nested records, partial parsing, repeat, repeated children, switch and tokens |

Each execution case has 1,000, 10,000 and 100,000 input rows. The number of output rows depends
on the SQL. The permanent catalog also tracks `B30_TextFixed`, `B31_TextPattern`, `B32_TextOptional`
(with escape processing) and `B32_TextPartial`. Use the exact IDs when comparing. The local
optional case and the permanent one use different readers.

## Run locally

From the repository root, preview the seven large cases, measure them, then check the complete
local text matrix. The standard size suffix preserves the recorded case IDs.

```powershell
$runner = './scripts/benchmarks/Run-Benchmarks.ps1'
$out = '.artifacts/text-review'
& $runner -Action List -Filter 'EP_Text_Main_*-Large' -Json
& $runner -Mode Local -Job Balanced -Filter 'EP_Text_Main_*-Large' -Output "$out/main" -Json
& $runner -Action Verify -RunDirectory "$out/main" -Json
& $runner -Mode Local -Job Short -Filter 'EP_Text_*' -Output "$out/all" -Json
& $runner -Action Verify -RunDirectory "$out/all" -Json
```

Compare execution means, intervals and allocated bytes for each case. Report the ratio of
baseline time to candidate time. Keep raw attempts and rerun ambiguous changes in reverse
order. Treat zero allocated bytes alongside collections as missing evidence. Short runs help
locate changes, while longer runs check their magnitude. Recheck relevant cases even if the
generated source is identical because runtime helpers can change independently.

## Inspect the generated path

Compare the disabled and fully instrumented [samples](../../src/dotnet/generated-code-samples/text)
with the planned field demand, reader ownership and aggregation. To inspect the measured assembly,
provide a trusted ILSpy command-line DLL in `$ilSpy` and use a fresh destination.

```powershell
dotnet build scripts/benchmarks/CoreProbe -c Release
./scripts/benchmarks/Inspect-Observations.ps1 -Text -IlSpyDll $ilSpy -Output "$out/code"
```

By default the manifest selects primary, feature, projection and full-output cases. Use `-Cases Main_Fixed,Feature_Repeat`
to narrow the selection. Compare each `query.json` and its assembly digest, `query.il`, and the tiered
and optimized native listings. Look for intermediate row constructors, list growth, array copies,
string creation and repeated parsing. Count allocation sites separately from allocations per row.
Several sites can implement mutually exclusive ways to read a chunk.

For a scalar count, check whether a safe predicate runs inside the APPLY loop and whether the
reader can be reused without exporting mutable state. Verify failure and rollback behavior too.
A requested child array must survive, even when an unused array can be omitted. Partial parsing
still exposes the cursor, completed fields and failure location. Preserve the regular execution
path for unsupported projections and predicates.

Use the [offline trace procedure](CoreProbe/observations/README.md#text-event-runs) for allocation,
GC and JIT evidence. Record missing observations and event loss before attributing a cost.
Compare a file-backed provider separately with the same input values and an unparsed scan control.
Isolate each case in a fresh process, repeat in both orders and retain a mixed sequence to expose
sensitivity to earlier work. File-backed timings include decoding and row delivery.
