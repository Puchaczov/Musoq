# Measuring Search queries

## Choose the boundary

[Classified records](../../src/dotnet/Musoq.Benchmarks.Scenarios/SearchEventScenarios.cs) isolate
the work between a provider's match decisions and a consumed SQL result. The source reads one byte of
multiplicity per input record. It can count the classified input in cancellable blocks or return typed
rows. Counts are recomputed for each execution. A classified run cannot measure file traversal, decoding,
case folding or the cost of the regex engine.

For the whole query, run `measure-workloads` in the Search benchmark project in Musoq.DataSources.
Use the same input size and a fresh output directory for each run. Its generator creates independent
log and tree inputs. No recorded benchmark dataset or third-party search engine is required.

| Case | Search operation | Expected value at 100,000 inputs |
| --- | --- | ---: |
| S01 | Lines containing an absent literal | 0 |
| S02 | Lines containing a rare literal | 101 |
| S03 | Lines containing a frequent literal | 49,950 |
| S04 | Lines matching a mixed-case literal, ignoring case | 99,899 |
| S05 | Lines matching a sparse regex | 101 |
| S06 | Lines matching an anchored regex | 101 |
| S11 | Lines matching a common term across a directory | 100,000 |
| S13 | Lines matching a rare term across a directory | 572 |
| S15 | Files matching that rare term | 572 |
| S16 | Sum of per-file matching line counts | 572 |
| S17 | Individual occurrences of the rare term | 1,144 |
| S18 | Line number of the first rare hit | 17 |

The rare line begins at 17 and recurs every 997 lines. The directory representation has 25 lines per
file and two occurrences on one line in every seventh file, starting with the first file. This
distinguishes a count of occurrences from a count of lines. All sizes refer to input rows.

## Run locally

From the Core repository root, use fresh output directories. Both selections include 1,000, 10,000
and 100,000 input rows.

~~~powershell
$runner = './scripts/benchmarks/Run-Benchmarks.ps1'
& $runner -Mode Local -Job Short -Filter 'EP_Search_*' -Output .artifacts/search-focused -Json
& $runner -Action Verify -RunDirectory .artifacts/search-focused -Json
& $runner -Mode Local -Job Short -Filter 'B35_Search*' -Output .artifacts/search-canonical -Json
& $runner -Action Verify -RunDirectory .artifacts/search-canonical -Json
~~~

The canonical B35 scenarios cover S02, S04, S16 and S18. Use the same
[comparison procedure](../../src/dotnet/Musoq.Benchmarks/DEVELOPMENT.md#verifying-performance-changes)
for shared compilation helpers and affected result consumers. Compare warm runs in both orders and
keep allocation, first-row and full-consumption results separate.

## Review a change

1. Inspect the [generated samples](../../src/dotnet/generated-code-samples/search/manifest.sha256)
   for both disabled and full instrumentation. For a single global wildcard count over an eligible
   source, check the [exact count contract](../../src/dotnet/Musoq.Schema/DataSources/IExactCountSource.cs)
   and the chunk-count fallback. Full instrumentation still enumerates the source.
2. Follow the [disassembly procedure](CoreProbe/README.md#search-query-disassembly). Match the query
   identity in the IL and JIT listing. Look for an interface call before the fallback. S16 must still
   read file totals and S18 must preserve the accepted slice.
3. For file-backed measurements, check opens, bytes, decoded characters, coordinate construction, regex
   calls, provisional hits and replays. A first result can still require validating the entire file.
   Verify ordered and filtered queries, line text, multiplicity, cancellation, Unicode and invalid tails.
4. Use the [offline trace procedure](CoreProbe/observations/README.md#classified-search-records)
   with one query per trace. Inspect marker coverage and lost events first. Thread samples are
   insufficient to infer CPU percentages. Retain the full allocation measurement separately from
   sampled allocation groups.
