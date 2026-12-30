# Musoq.Benchmarks

The complete catalog has **411 canonical cases**. The 122 full-read scenarios supply 366 dynamic
executions. Nine typed, 18 compilation and artifact-load, and 18 preview measurements
complete the catalog. The previews include two basic projection scenarios outside the
122 full-read scenarios.

The suite measures 35 feature families and ten composed pipelines. Results are individual elapsed times
and allocations, with separate execution, first-compilation, warmed-compilation, artifact-load and typed-output
cases. There is no overall score. The runner and tests are non-packable. The shared scenarios ship as a separate package.

The four B35 Search scenarios use 1,000, 10,000 or 100,000 preclassified input records.
They measure rare and dense counts, the sum of per-file line counts and a first-line request.
The engine fixture starts after file classification. It measures typed result delivery, including
the optional exact-count contract. It excludes directory traversal, IO, decoding and pattern matching.
Use the Local filter `B35_Search*` for the 12 canonical cases and `EP_Search_*` for all 36 focused
cases. The [Search measurement guide](../../../scripts/benchmarks/SearchPerformance.md) maps the cases
to SQL workloads and explains the separate file-backed harness.

The five B29 binary batch scenarios consume 1,000, 10,000 or 100,000 synthetic sensor frames.
Each frame holds one to seven observations with a mixed-endian header and a variable byte payload.
The scenarios reduce signed readings, total payload lengths, read exact nested substreams, skip damaged
frames or return complete observations including the bytes. The tolerant case damages every seventeenth
frame starting at frame zero. Use the Local filter `B29_Binary*Batch*-*` to select all 15 cases.
The focused `EP_Binary_*` cases also include packed bits, projection controls and calibration schemas.

## Projects

- **Musoq.Benchmarks.Scenarios** owns all SQL, IDs, specification references, sizes and deterministic fixtures.
- **Musoq.Benchmarks** contains ordinary BenchmarkDotNet classes and the campaign infrastructure.
- **Musoq.Benchmarks.Tests** independently checks complete small resultsets using those exact shared queries.

## Workload scope and overnight budget

The canonical suite represents real query workflows. Deterministic generated fixtures may model those
workflows. Artificial conversion round trips and isolated optimizer stress expressions belong in focused
development experiments and correctness regression tests outside the canonical catalog.

The complete Official campaign targets **ten hours**, with a **twelve-hour overnight ceiling**, on its
declared machine/runtime profile. Include preflight, compilation, process launches and every standard
input size in that wall-clock budget. Workload admission requires a representative use case and measured
runtime cost, with headroom for normal variation. Qualify the budget with a complete Official campaign;
Local measurements or removing cases alone do not certify overnight completion.

The runner has no overall timeout. Meet the budget through catalog selection and engine improvements,
while preserving fixed measurement settings, input sizes and immutable evidence. An interrupted campaign
remains incomplete.

## Run

Use PowerShell 7 on Windows or Linux with the repository's pinned/compatible .NET 10 SDK:

```powershell
./scripts/benchmarks/Run-Benchmarks.ps1 -Action List -Json
./scripts/benchmarks/Run-Benchmarks.ps1 -Mode Local -Filter '*Join*' -Size 1_000 -Job Short -Json
./scripts/benchmarks/Run-Benchmarks.ps1 -Mode Local -Filter '*Join*' -Size 1_000 -Job Dry -InProcess -Json
./scripts/benchmarks/Run-Benchmarks.ps1 -Mode Official -MachineProfile reference-desktop
./scripts/benchmarks/Run-Benchmarks.ps1 -Mode Official -Resume <run-directory>
dotnet test src/dotnet/Musoq.Benchmarks.Tests -c Release --nologo --verbosity quiet
```

Official mode builds the benchmark tests/dependencies, runs the small tests before timing. It uses a clean checkout, all cases, one parallel engine profile,
the effective processor limit, two process launches and adaptive throughput settings. First compilation uses
eight fresh processes with one compilation each. There is no overall timeout or serial matrix.

Local mode builds only benchmarks/dependencies, allows dirty source, and defaults to Short. Dry is an
execution check; `-InProcess` accelerates local smoke checks only. Neither mode starts the full solution tests.
Filters are case-insensitive globs over case IDs or benchmark class names. `-Output` chooses a new empty
directory. Resumes restore the saved mode, filter, size, machine profile and job. Conflicting overrides are rejected. Commands never commit, push or change branches.
Do not overlap measurements with builds, tests or other heavy work.

For optimizer work, use the [benchmark verification workflow](DEVELOPMENT.md#verifying-performance-changes) to regenerate snapshots, resolve affected cases, and compare saved runs.

## Frequent measurements

Run these commands from the repository root in PowerShell 7.

```powershell
./scripts/benchmarks/Run-Benchmarks.ps1 -Preset Quick -Json
./scripts/benchmarks/Run-Benchmarks.ps1 -Job Balanced -Json
```

Quick selects the ten Large composed workflows, Large streaming scan, typed grouping and first row of
the one-percent filter, plus warmed scan compilation. It uses Local Short sampling. Use it for early
feedback and confirm potential regressions with matched repeats. Balanced uses two launches with
15 measured iterations per launch for full execution. It keeps adaptive warmup and the Official
settings for previews and lifecycle cases. Only Official runs qualify for history.

After regenerating snapshots, run `-Action Affected -BaselineRef <commit> -Json` and save stdout
under `.artifacts/`. Review the snapshot changes, per-case reasons and unmapped paths. Add missing
coverage with `-AdditionalCaseIds` (comma-separated exact IDs). The mappings are suggestions.
Shared code and fixture changes can require extra measurements even if generated code is identical.
Use `-Action List -SelectionFile <receipt> -Json` to preview and omit `-Action List` to measure.
Use the same IDs on the baseline where available. Resume restores saved IDs without the receipt.
An empty selection cannot start a campaign. Use Quick and selection files separately from filters
and custom sizes.

Compatible cases share builds in batches of up to 20. Measurements run sequentially in isolated
processes. Check `costs.json` for elapsed time since campaign creation, estimated remaining seconds,
executable count, shared build time and slowest cases first. Per-case wall time excludes shared builds.
Other time includes process startup, diagnostics, overhead and export. Use
`-Action Estimate -RunDirectory <verified-run> -Json` with matching mode, job, machine and runtime to
estimate a selection. The estimate excludes preflight and wrapper startup. Missing exact matches use
the middle observed duration for matching phase, API, size and settings. Missing groups prevent a total.
Legacy timings include individual builds and can overestimate batched runs.

## Local basic query workloads

The Local filter `BQ_*` measures projection, filter selectivity, bounded ordering, paging, counting and joins.
Use `BQ_Loop*` to compare constant and filtered counts, unique-key joins and duplicate-key joins.
Projection cases have matching stream and typed outputs. Use `BQ_*-execution-Stream-*` for full dynamic reads.
Use `*-first-row-Stream-*` and `*-first-100-Stream-*` for previews on `BQ_Project`, `BQ_Filter1` and
`B01_Scan`. Each includes opening the reader, visiting the returned columns and disposing the reader.
The query is unchanged. For example, the small sparse scan ends after ten matching rows.
The exported arguments give the requested limit and expected result count.

Use an explicit Local filter containing `StreamAsync` to time asynchronous enumeration.
`*-execution-StreamAsync-*` covers the preview scenarios plus `B14_Group` and `B16_RowsFrame`.
The two preview filters also accept `StreamAsync`. These fixtures supply synchronous chunks and
can block during an asynchronous read. The `sourceRead` argument identifies this fallback.

## Local vectorization workloads

Use the Local filter `V_*` to select the experimental execution matrix, or select one case such as
`V_In32_1-execution*`. The normal Local and Official catalogs retain their existing workloads.
The matrix exercises collection-parameter membership, nested text fields, window capture, and
filtered projections and aggregates over streamed rows and joined intermediates. Membership IDs
encode the number of parameter keys and the target hit percentage. Empty allowlists always miss.

```powershell
./scripts/benchmarks/Run-Benchmarks.ps1 -Mode Local -Filter 'V_In32_1-execution*' -Size 100000 -Job Short -Json
```

## Measurement boundaries

Use the Local filter `EP_Agg*` at 1,048,576 rows to compare nullable global, keyed and composite
aggregates. Each pair uses the same typed observations in resident chunks and source-owned partitions.
`EP_AggMixed*` adds a second input column. `EP_AggMany*` and `EP_AggSkew*` change the key distribution.
Use the existing `B14_Group` lifecycle cases for cold and warmed compilation and artifact loading.

The Local filter `EP_*` selects paired distributions for correlated ALL, full outer inequality
joins, bounded RANGE frames, and partitioned top-two queries. Use 1,000, 2,000 and 4,000
rows for the first three families, and `EP_Rank*` at 100,000 rows for ranking.
The dense join applies eight fixed thresholds to every observation.

Use `B33_*` for the eight endpoint workloads and `B34_*` for floating-point
filtering, interval values, algebra and aggregates. Compare `B34_IntervalCte`
with `B34_EndpointCte` to isolate the cost of passing one interval through a
CTE instead of two columns. `B34_FragmentedCoverage` keeps every segment
disjoint to expose allocation growth as coverage becomes fragmented.
Compare `B34_UnorderedCoverage` with `B34_IntervalCoverage` to measure the
cost of shuffled input. `B34_TemporalDuration` filters timestamp and duration
pairs. `B34_GapExpansion` returns the gaps between pauses, while
`B34_GroupedPeakConcurrency` counts simultaneous processes after merging
each process's execution intervals.
Compare `B33_InequalityOverlap` with `B33_OverlapsJoin` for the same nonempty
pairs. The remaining cases cover a process partition, point lookup, a fixed
filter window, intersection projections, containment and bounded distance.
The fixture repeats every eighth pause to expose lost duplicate matches.

Use the Local filter `EP_Interval*` at 1,000 rows for paired inequalities, including
nullable endpoints, partition skew, computed bounds, semi and anti joins.
The same filter exercises empty and long-lived ranges, decimal and timestamp
endpoints, composite keys, residual filters and mixed intersection projections.
`EP_IntervalScalarReuse*` includes execution, first compilation and warmed
compilation. The two compilation controls use the fixed four-row fixture.
`EP_IntervalMalformed*` measures the first reversed row and construction of
the expected `MQ7021` diagnostic separately from successful execution. Use
`EP_IntervalSparse*` at 16 rows to check overhead on small inputs.

- Execution prepares data and compilation in setup. Full `Stream` cases
  visit each projected column once as the rows arrive. Typed cases consume each typed value.
  Both include enumeration and reader disposal. Preview cases stop at the requested row or end of input.
  Compare like measurements within a suite. For the specific 17.1.0 to 18.x upgrade comparison,
  see [native execution comparisons](DEVELOPMENT.md#compare-native-execution-across-versions).
- Structured sources forward the records materialized by SQL argument binding; they generate no synthetic
  fixture data during execution. Source construction and argument conversion remain part of query execution.
- First compilation prepares inputs without compiling and measures one compile-and-dispose operation per
  fresh process. Its allocation metric stays unavailable because a memory rerun would observe warmed state.
- Warmed compilation compiles once in setup before the framework's warm-up, then measures compile-and-dispose.
  Artifact reuse depends on the compilation contract and cache state.
- Artifact load compiles an in-memory artifact in setup, then loads/disposes an executable without Run.

Correctness tests use four-row fixtures (plus focused empty/eight-row edge fixtures) and independent expected columns/types/nullability and complete rows.
Ordered results are compared in order; other results use multiset equality including duplicates. There are
no timing thresholds or automatic expectation updates. Added workloads also have independent standard-size
cardinality/checksum checks and empty/partition/frame edge coverage.

Use Local filter `EP_Text_*` to separate event scans, validation, selected fields, full records and filtered counts.
The canonical workloads B30_TextFixed, B31_TextPattern, B32_TextOptional and B32_TextPartial use the same event
source with a truncated message every seventeenth row. The optional canonical case additionally decodes escapes.
B32_TextEscaped exports the full decoded event. B32_TextNested, B32_TextRepeatChild, B32_TextInheritance
and B32_TextChained count matching events with dedicated input profiles at all three standard sizes.

## Artifacts and graphs

Official runs write `benchmarks/history/<suite>/<run-id>/`. Each bundle contains `definition.json`,
`manifest.json`, `measurements.json`, `summary.md`, `complete.json`, `attempts/`, `raw/` and `sessions/`.
Raw evidence lives under `raw/<attempt-id>/`; the attempt records identify its scenario and case.
Machine profiles and engine versions are recorded in metadata rather than repeated directory components.
Working reports/logs stay under ignored root `.artifacts/benchmarks/`. Review and commit Official bundles manually.
Git attributes preserve history bundle bytes across commits and cross-platform checkouts.

Before collection starts, the runner rejects repository-relative artifact paths longer than 180 characters
and absolute paths longer than 240 characters, including atomic-write temporary suffixes. Custom output
directories obey the same absolute limit. Choose a shorter checkout or output location when rejected.

Plot each case and input size using mean nanoseconds (divide by 1,000,000 for milliseconds), optionally
with its confidence interval. Allocations belong on a separate graph. Lower time is better; JSON null
means unavailable. Point metadata includes engine version, commit, branch, timestamp, CPU/cores/RAM,
runtime and measurement settings. Each measured process records its source revision, exact SQL, input
count, runtime, effective processors and actual server-GC state during setup, outside timing.
Dry and in-process smoke timings must not be presented as performance baselines.

Latest chooses one complete, validated Official campaign per engine version. Machine, runtime and suite
metadata remain visible, but do not partition selection. Changes in those values can affect comparisons;
there is no hardware normalization, fingerprint grouping or aggregate score.

## Refreshing README performance charts

When a new Official benchmark train has been retained and Verify reports `verified: true` with no
qualification reasons, refresh the [repository README](../../../README.md#performance) charts before
reporting the benchmark work complete. This is a local documentation maintenance step after collection;
the read-only Verify/Latest actions themselves do not modify the README or generated SVGs.

1. Use the runner's Latest receipt to identify the selected campaign for the new engine version. Retain
   the Verify receipt and campaign path. Local, Dry, incomplete, or unverified runs are not chart points.
2. Choose two to four distinct recorded engine versions in chronological order, including the new train.
   Keep the existing baseline when compatible and use recent versions for the remaining points.
   Match CPU model, architecture, physical and logical core counts, effective processors, RAM rounded
   to the nearest GiB and maximum parallelism. Keep different machine configurations separate.
   Compare fully consumed `Table` (engine-v3) and `Stream` (engine-v4) results by workflow.
   Preserve each release’s native case ID for raw timing ranges. The comparison CSV uses the scenario
   ID to group the same Large execution workload across releases. SQL, inputs, arguments and job
   settings must match. Only SQL line endings outside literals may be normalized.
   Show suite, API, runtime and SDK changes alongside the series. Changes across that boundary
   reflect the combined upgrade. If the machine or workload differs, retain the current charts
   and report the incompatibility.
3. Update `DEFAULT_RUN` and `DEFAULT_HISTORY` in the
   [chart generator](../../../scripts/benchmarks/Generate-ReadmeCharts.py) to the selected retained
   campaigns, then run it from the repository with Python 3 and the pinned .NET SDK. The generator builds
   the repository benchmark runner and executes SQL through its engine and CSV example in process.
   The [comparison SQL](../../../scripts/benchmarks/Compare-ReadmeBenchmarks.sql) uses `LAG` to compute
   preceding-version changes; Python validates campaign compatibility, exports the selected measurements
   to CSV, checks returned evidence, and renders the SVGs. Its `--run-directory` and `--history-directories` options
   can preview a selection, but passing overrides alone does not update the defaults used next time.
   Regenerate the SVGs under [images/benchmarks](../../../images/benchmarks/) without changing source
   campaign bundles. Keep the nine selected nonrecursive workflow comparisons and three panels per row;
   recursive decoding remains excluded. Retain both improvements and regressions.
   The generator uses repository-owned projects throughout. The CSV, bound SQL, build log, diagnostics,
   and result JSON are retained under root `.artifacts/benchmarks/readme-charts/`; `--work-directory` selects a new directory
   under root `.artifacts/` for a reproducible run. Comparison failure stops before any SVG is written;
   there is no fallback to Python-computed percentages. Keep these files when needed to reproduce a
   refresh. Focused Python checks live in
   [Test-ReadmeBenchmarkComparisons.py](../../../scripts/benchmarks/Test-ReadmeBenchmarkComparisons.py).
   Its `--integration` option also checks the SQL against independently specified increases, decreases,
   unchanged allocations, and separate benchmark cases through the repository runner.
4. Update README version labels, campaign links, chart descriptions, input counts, environment details,
   and the expandable single-version summary to match the selected campaigns. State that time excludes
   compilation and source I/O, and that allocations are cumulative managed bytes rather than peak memory.
5. Check plotted values and adjacent-version changes against retained measurements, regenerate to confirm
   reproducibility, and inspect SVG rendering, units, labels, clipping, and three-column layout at README
   width. Check affected Markdown links, formatting, and preservation of unrelated edits. Report the
   selected versions, paths, and checks; distinguish campaign success from a blocked chart refresh.

A new software release without a new verified Official campaign does not create a chart point or require
a new benchmark run. Refreshing charts does not authorize committing, pushing, publishing, or modifying
an already-qualified release commit; preserve the release workflow's exact-commit gates.

## Sizes and expensive cases

Every execution scenario, including typed output, uses Small **1,000**, Medium **10,000** and Large
**100,000**. There are no smaller caps for joins, interpretation or recursion. `InputUnit` distinguishes
rows, traversal depth and binary chunks. Counts describe fixture inputs, not necessarily output rows;
the non-equality join compares each main row against a fixed three-row lookup and emits at most two
matches per main input row. The main input still uses the full selected size; the dimension has no hidden cap.
Large recursive chunk decoding can take substantial time.
Recursive scenarios declare their termination steps in the shared catalog. Their iteration limit is the
actual input count plus those steps: linear traversal uses N; chunk decoding uses N + 2 for its malformed
tail and empty terminating frontier. Empty fixtures allow at least one iteration. Effective recursion limits
are recorded in each case's arguments; row and snapshot limits retain the engine defaults.
The structured source allows at least `1 + 3 * N` nodes: one collection root and one record plus two
scalar fields per input row. Its node budget keeps the engine default as a minimum, and depth/string
budgets retain their defaults. Effective structural limits are included in case arguments.
Full-campaign wall-clock qualification must include these expensive cases; see the overnight budget above.

Local `-Size 1_000` replaces all selected execution sizes with one exact count. Underscores are accepted.
Use `-Filter` for a subset or omit it for all workloads. Compilation and artifact-load cases retain the
small contract fixture; custom execution size does not multiply them. Use List to inspect exact cases/counts.

## Suite identity and expensive workloads

The current suite is `engine-v4`. Campaign files still use schema version 3. Its non-equality workload uses N main rows and a fixed three-row lookup
with `r.Key < d.Key`, bounding both candidate comparisons and output per main row. Packet analytics
widens binary values to `long` before SUM; its nullable total has type `long?`. The optional fixture payload
value offset defaults to zero and exists for deterministic small overflow regression tests, without adding
a benchmark dimension.

Recursive chunk decoding keeps its SQL round trip over the remaining buffer. The engine can replace
the round trip with an owned snapshot of the readable prefix when it proves the schema read bound.
Before this optimization, a native Local Dry probe at 100,000 chunks took about 88 seconds for one
measured execution and allocated about 136.7 GiB cumulatively. The figures describe a single historical
probe and report cumulative allocation.

Artifact schema is v3. The suite label describes workloads; Latest selection uses the engine version.
Recorded SQL and parameters let consumers review which work each point represents.

## Recovery and durable artifacts

Schema v3 stores immutable `definition.json` (including the saved invocation), `sessions/`, unique
`attempts/<id>/start.json` and `result.json`, and a final `complete.json` completion marker. The marker
records schema version, run ID, completion UTC and expected/completed case counts. Once it exists,
collection refuses to resume or rewrite the campaign. Manifest, measurements and Markdown summary
are derived views. Each case includes its full SQL script, external execution options, actual input count
and workload unit. SQL includes all CTE/schema declarations and script parameter defaults.
No external query parameter overrides are currently exposed.

BenchmarkDotNet's successful report and statistics supply metrics. Raw native JSON is retained;
verification checks readable report structure without comparing statistics copied into measurements.

Attempt starts are flushed before measurement. Raw JSON and process metadata are persisted before a
successful result is finalized. Aggregate JSON uses invariant, ordered serialization, flushed writes and
atomic replacement. The completion marker is written last. A storage device can lose its last write during
a power cut: uncertain cases rerun rather than count as successful. Temporary files are ignored on recovery.

Resume reconstructs structurally valid completed work from the definition and finalized attempts. It
retains orphaned or damaged evidence, reports it, and reruns unfinished/failed/damaged cases with fresh
attempt IDs. There is no mid-measurement resume. Damaged authoritative definitions require a new campaign.
Preflight and session history are retained. Resume directly compares source commit, engine revision,
hardware, runtime/SDK, GC/workers, exact cases/SQL/arguments and job settings. Conflicting saved-invocation
options are rejected. Source metadata is checked before and after each case; the parent validates the
measured process's source, SQL, count and runtime. Generated builds are cleaned up normally.

There are no file checksums, binary hashes or suite/query/fixture fingerprints. Verify detects missing
files, malformed JSON and inconsistent structures, not plausible edits to metrics or evidence. A completion
marker prevents accidental runner writes; it does not authenticate the files. Historical inspection does
not require the original checkout, binaries or hardware.

Configure the machine to stay awake before running a campaign. The runner neither inhibits nor detects
suspension. Discard a run that survives suspension because its timings may be affected. After a power failure
or process termination, resume unfinished cases from their beginning in the same environment. This version
assumes one writer and sequential measurement; do not launch overlapping campaigns.

## Inspect, verify and select results

```powershell
./scripts/benchmarks/Run-Benchmarks.ps1 -Action Status -RunDirectory '<directory>' -Json
./scripts/benchmarks/Run-Benchmarks.ps1 -Resume '<directory>' -Json
./scripts/benchmarks/Run-Benchmarks.ps1 -Action Verify -RunDirectory '<directory>' -Json
./scripts/benchmarks/Run-Benchmarks.ps1 -Action Latest -HistoryRoot benchmarks/history -Json
```

Status reads checkpoint/session metadata and reports the active process/attempt, last progress, counts,
resume eligibility and saved resume command. It does not read raw reports and always returns
`verified: false`. Resume checks compatibility and checkpoint evidence.
Verify checks completion-marker consistency, finalized attempts, finite metrics, referenced JSON,
measured-process metadata and Official preflight. Inspection commands never build, run tests or rewrite
bundles. They require an existing Release runner binary and print its build prerequisite when missing.
Only schema-v3 bundles are supported; unsupported formats receive an error and remain untouched.

JSON receipts are emitted on stdout; measurement diagnostics go to stderr with `-Json`. Retain the startup
`Results:` directory when launching long-running work. A tool/session timeout does not mean the benchmark stopped:
use Status rather than launching another campaign. Exit codes are 0 success, 1 unexpected/build failure,
2 incomplete (including running Status), 3 incompatible resume, 4 invalid artifacts and 5 invalid invocation/prerequisite.

Keep every campaign. Latest selects the latest **validated complete Official campaign by completion UTC**
for each engine version, across all machines, runtimes and suite labels. Equal completion times use
ascending ordinal run ID. Selection is whole-campaign, never per-case. Incomplete or invalid runs do not
displace valid results. Branch, full commit and hardware remain visible even when versions repeat.
Latest requires verified Official campaigns with no qualification reasons; Local/Dry campaigns remain excluded.
It never writes a mutable pointer. Result consumers use the engine version, selected run directory,
case identity and `measurements.json`. Inspection receipts describe benchmark state without product-specific
eligibility fields.

The repository skill is `.agents/skills/musoq-benchmarks/SKILL.md`; it delegates state and verification to
these commands. It never commits or pushes collected results.

## Add a workload

1. Establish the real query workflow and its runtime cost within the complete overnight budget. Add SQL,
   description, input unit, specification reference and fixtures in the shared scenario project.
2. Add independently authored small expected columns/rows in the test project. The normal catalog automatically
   participates in mirrored tests and streaming benchmarks. Register specialized benchmark types in `BenchmarkRegistrations`.
3. Run its small test and a filtered Dry check, then proper measurements when needed.
4. Regenerate the [benchmark snapshot collection](DEVELOPMENT.md#verifying-performance-changes) and review the new case mappings.

Inventory tests check unique IDs, complete expectations and benchmark registrations. Preserve historical
bundles and use a new suite label for intentionally incompatible methodology changes. Exact sizes,
distributions and consumption contracts
are exported in case definitions. AI inference is outside this suite.

## Current engine boundaries

X09 uses the supported stream-frontier recursive shape and disables primitive-only validation for its
byte-array frontier. Other scenarios retain primitive validation. Reconciliation uses a nullable fixture
column and explicit presence classification; coalescing non-nullable decimal properties introduced by
a FULL JOIN currently produces a generated-code compilation error. These cases measure supported paths
without modifying engine behavior. Structured-source queries use distinct aliases across CTE scopes because
reusing an alias with different source row types can produce an incompatible generated typed-source call.
Benchmark classes remain unsealed for BenchmarkDotNet generated hosts.
