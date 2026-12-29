# Changelog

All notable Musoq package releases are documented here. Release entries are grouped by NuGet package because minor and patch releases may publish a single package.

## Unreleased

## 18.0.0-alpha.4

See the [release notes](release-notes/v18.0.0-alpha.4.md) and [provider upgrade guide](docs/runtime-migration-v18.md) before rebuilding hosts and providers.

- **Schema and Plugins** — Providers can offer ordered partitions and exact row counts. Use `ParallelSum` and `ParallelAvg` for floating-point inputs when changes in rounding are acceptable.
- **Evaluator and Converter** — Reduce intermediate storage for grouped aggregates, joins, numeric CTEs and text and binary readers. Reuse typed parameters within each execution and overlap compiler startup with planning.
- **Runtime fixes** — Consume borrowed aggregate buffers before the source reuses them. Report completion once the root query finishes, even when subqueries run repeatedly.
- **Benchmark scenarios** — Compare grouped aggregates, text and binary interpretation, and search counts against deterministic inputs.

## 18.0.0-alpha.3

See the [release notes](release-notes/v18.0.0-alpha.3.md) for upgrade and provider rebuild guidance.

- **Evaluator** — Keep separate indexes when joins on the same CTE use different key types (#247). Preserve script parameters in recursive inner joins so a compiled query respects the current recursion limit (#246).
- **Benchmark tooling** — Share builds across cases and add Quick and Balanced options for local measurements.

## 18.0.0-alpha.2

See the [release notes](release-notes/v18.0.0-alpha.2.md) and [datasource migration steps](docs/runtime-migration-v18.md#upgrading-from-alpha1-to-alpha2).

- **Converter** — Reuse emitted code after validating an empty custom settings result on a versioned provider.
- **Evaluator** — Summarize eligible quantified subqueries with fixed integral arguments, count small integral groups directly and defer eligible output casing until a bounded page is selected.
- **Schema and Evaluator** — Allow providers to skip decoding definite misses using completed integer join keys and to supply optional statistics for choosing a smaller hash index.

## 18.0.0-alpha.1

See the [release notes](release-notes/v18.0.0-alpha.1.md) and [migration guide](docs/runtime-migration-v18.md) before upgrading to this experimental .NET 10 prerelease.

- **Breaking changes** — Rebuild hosts and providers against the new `Musoq.Runtime` and `Musoq.Abstractions` contracts. Replace table-based result consumption with single-use synchronous or asynchronous streams. Regenerate stored queries.
- **Execution** — Deploy compiled queries independently of Parser and Evaluator. Use provider ordering and reuse guarantees to reduce repeated work in streaming pipelines, windows and subqueries.
- **Source planning** — Inspect accepted and residual filters, including eligible `BETWEEN` bounds and right-side `LEFT JOIN` conditions.
- **Diagnostics** — [Trace compilation and reader activity](docs/execution-events.md) through EventPipe.

## 17.1.0

See the curated release notes for [Musoq Core Engine 17.1.0](release-notes/v17.1.0.md).

- Match half-open intervals with `OVERLAPS` and calculate the shared bounds and duration.
- Preserve duplicate rows, NULLs, and ordinals through nested APPLY, JOIN, and UNPIVOT operations. Improve column spelling suggestions using datasource metadata.
- Reduce repeated parsing, unnecessary field reads, and intermediate allocations in interpretation, projections, and joins.

## 17.0.25

See the curated release notes for [Musoq Core Engine 17.0.25](release-notes/v17.0.25.md).

- Improve SQL diagnostics and source locations. Add opt-in query-intent hints for callers that want advice about potentially unintended results.
- Preserve query results and result types across grouping, correlation, set operations, windows, indexing, and interpretation.
- Preserve SQL semantics when serializing and reparsing query trees, including quoted names, interpretation declarations, UNPIVOT, and authored parameters.

## 17.0.24

See the curated release notes for [Musoq Core Engine 17.0.24](release-notes/v17.0.24.md).

- Reduce repeated semantic planning and artifact validation work while binding each request to its current provider.
- Improve execution costs for segmented projection, selected window aggregates, pattern matching, and ASOF joins with repeated keys.

## 17.0.23

See the curated release notes for [Musoq Core Engine 17.0.23](release-notes/v17.0.23.md).

- Preserve SQL result types, grouping and sorting bindings, window boundaries, scalar subquery cardinality, and independent CTE results.
- Preserve declared binary and text record shapes, nullability, cursor behavior, and field diagnostics across query operators.
- Speed up backward ASOF tie handling, standard binary decoding, and typed record APPLY.
- Add opt-in per-record APPLY streaming and safe datasource field-conversion details.
- Publish seven aligned stable packages with datasource ABI validation for Musoq.Schema and Musoq.Plugins.

## 17.0.22

See the curated release notes for [Musoq Core Engine 17.0.22](release-notes/v17.0.22.md).

- Improve record sorting and tolerant text parsing performance.
- Preserve source bindings across reused aliases, and fix grouped joins, row presence, and nullable interpreted members.
- Correct generic scalar binding and support typed nulls in radix and byte conversions.
- Improve CASE, binary field offset, ORDER BY alias, and invalid operand diagnostics. Add opt-in tolerant interpretation observations.
- Verify benchmark regressions against canonical generated snapshots and provenance-checked run comparisons.
- Publish seven aligned stable packages with datasource ABI validation for Musoq.Schema and Musoq.Plugins.

## 17.0.21

See the curated release notes for [Musoq Core Engine 17.0.21](release-notes/v17.0.21.md).

- Reduce repeated execution work in numeric filters, quantified subqueries, range joins and windows, bounded ordering, filtered projections, paging, and global counts.
- Lower allocation and interpretation overhead while preserving query result semantics and datasource contracts.
- Publish seven aligned stable packages with datasource ABI validation for Musoq.Schema and Musoq.Plugins.

## 17.0.20

See the curated release notes for [Musoq Core Engine 17.0.20](release-notes/v17.0.20.md).

- Preserve typed grouping keys through ordering and paging when result projections format or hide those keys.
- Resolve interpreted collection fields against the active alias scope across CTEs and UNION branches.
- Keep nested aggregate UNION results available outside generated query phase blocks.
- Correct composite APPLY source resolution when interpretation is combined with scalar subqueries.
- Preserve nullable-index diagnostics and datasource public contracts, with reduced query regressions and unchanged-provider binary checks.
- Publish seven aligned stable packages with datasource ABI validation against the preceding published same-major versions.

## 17.0.19

See the curated release notes for [Musoq Core Engine 17.0.19](release-notes/v17.0.19.md).

- Preserve bindings across wildcard projections, joins, CTEs and DISTINCT.
- Correct CASE and interpreted-record nullability, indexed source arguments, computed members and generic scalar bindings.
- Clarify language and interpretation specifications and strengthen query regression coverage.
- Add retained-campaign README benchmark comparison tooling.
- Publish seven aligned stable packages with datasource ABI compatibility validation.

## 17.0.18

See the curated release notes for [Musoq Core Engine 17.0.18](release-notes/v17.0.18.md).

- Preserve portable enum descriptors and source-read types in deferred ordered and window results.
- Keep static result-column metadata when selecting owned row carriers, and share the complete column constructor with the fallback path.
- Add in-memory ordered enum regression coverage without changing datasource APIs, query strategy, or runtime contract versions.

## 17.0.17

See the curated release notes for [Musoq Core Engine 17.0.17](release-notes/v17.0.17.md).

- Publish seven aligned stable .NET 10 packages with supported datasource binary compatibility checks.
- Add opt-in computed source projections with planner-owned eligibility and strict execution contracts.
- Reduce interpretation, byte-buffer, terminal-row, and computed-projection materialization overhead.
- Preserve executable inspection receipts on exact compilation-cache hits.
- Expand representative benchmark coverage and retain campaign lifecycle and provenance evidence.
- Strengthen deterministic query verification and reorganize Converter and Plugins regression suites.
- Establish pinned CSharpier formatting and CI checks while preserving generated and historical content.
- Advance Execution IR to 14 and host ABI to 10 while retaining package format 2; recompile persisted query artifacts.

## 17.0.16-beta.1

See the curated full-train release notes for [Musoq 17.0.16-beta.1](release-notes/v17.0.16-beta.1.md).

- Promote the seven-package datasource diagnostics train to beta, retaining provider-defined MQ7020 errors and per-execution MQ5027 warnings.
- Enforce published datasource binary compatibility for Musoq.Schema and Musoq.Plugins through the non-alpha package validation gate.
- Split evaluator regression coverage into focused test projects and isolate filesystem fixtures and generated-code sample discovery from checkout location.
- Fix a shared type-hint-cache test race and deferred-result cleanup in incremental-rename tests, standardize package output under .artifacts, and make package manifests portable between CI jobs.
- Bundle target assemblies and symbols from the selected build output so isolated release packing cannot include stale files from another layout.
- Make generated sample tests independent of host culture and restore maintainability coverage for the split evaluator test projects.
- Expand the SQL language tour and SQLite interpretation examples.

## 17.0.16-alpha.1

See the curated full-train release notes for [Musoq 17.0.16-alpha.1](release-notes/v17.0.16-alpha.1.md).

- Add provider-defined public datasource diagnostics with stable provider codes, categories, shared failure kinds, correction guidance, and advisory retry information.
- Preserve recognized errors through discovery, planning, construction, synchronous/asynchronous collection, deferred execution, and cleanup using the MQ7020 envelope.
- Collect non-throwing MQ5027 warnings per execution, including metadata/planning reports, concurrent sources, deduplication, retention limits, and suppression counts.
- Bound and sanitize public reports while keeping arbitrary exception details private. Document authoring and host consumption separately from downstream presentation.
- Align all seven packages at 17.0.16-alpha.1. This experimental alpha does not certify prior datasource binary compatibility; rebuild providers and recompile stored query artifacts.

## 17.0.15-alpha.1

See the curated full-train release notes for [Musoq 17.0.15-alpha.1](release-notes/v17.0.15-alpha.1.md).

- Publish the new parser-only Musoq.Formatter package and source-capture APIs for complete, source-preserving SQL script formatting.
- Reduce execution allocations in regex captures, scalar APPLY with ordinality, owned terminal buffers, tolerant parsing, and intermediate projections.
- Publish Musoq.Benchmarks.Scenarios and add representative workloads, deterministic fixtures, reproducible campaigns, and retained engine-v3 evidence.
- Remove obsolete code and package-smoke infrastructure while retaining ordinary tests, release-tooling checks, packaging, and exact-commit CI qualification.
- Align all seven packages at 17.0.15-alpha.1. This experimental alpha does not certify prior datasource binary compatibility; rebuild and qualify downstream providers.

## 17.0.14-alpha.2

See the curated full-train release notes for [Musoq 17.0.14-alpha.2](release-notes/v17.0.14-alpha.2.md).

- Fix residual `NOT LIKE '%'` compilation while preserving null and missing-value behavior.
- Carry each compiled query's configured regex timeout into negotiated provider predicates and recognize public provider regex timeouts as MQ7017.
- Fix inferred source columns and duplicate generated row declarations for query-scoped source self-correlation.
- Preserve the alpha.1 provider contracts and existing LIKE/RLIKE transfer boundaries; upgrade all five Core packages together.

## 17.0.14-alpha.1

See the curated full-train release notes for [Musoq 17.0.14-alpha.1](release-notes/v17.0.14-alpha.1.md).

### Language, interpretation, and coupling

- Implement language and interpretation specifications 2.0.0, including lazy Boolean and null semantics, correlated subqueries, numeric binding, aggregate/window/set behavior, computed source arguments, and parameterized paging.
- Correct binary/text composition, repetition limits, partial-result state, typed result shapes, and query-boundary behavior; reconcile TABLE/COUPLE and settings contracts.
- Add capability-negotiated constant RLIKE pushdown and streamline compiler identities, traversal, and generated execution.

### Compatibility, coverage, and documentation

- This intentionally breaking alpha advances predicate capability contract version to 2; rebuild datasource providers and upgrade all five Core packages together. Recompile incompatible stored artifacts.
- Expand regression coverage and provider-independent examples; advance the specifications and refresh generated samples.
- Reset benchmarks to one self-contained query-execution case, removing the old suites and qualification drivers for later redesign.

## 17.0.13-alpha.1

See the curated full-train release notes for [Musoq 17.0.13-alpha.1](release-notes/v17.0.13-alpha.1.md).

### Binary interpretation

- Correct binary schema expression typing, nullability, nested and indexed access, repeated elements, and parent-scope references.
- Preserve typed computed values and row scope through interpretation and generated query execution; handle byte and bit alignment, numeric conversions, and checked sizes and positions consistently.
- Add upstream-derived Kaitai conformance coverage with independent expected-value assertions, covering 200 cases across 204 SQL queries and 47 fixture binaries.

### Documentation and compatibility

- Expand the README and its SQL examples with executable binary parsing and file-search workflows.
- Keep the five Core packages version-aligned. No intentional datasource contract break was identified; `BytesInterpreterBase<TOut>` adds a protected helper for checked expression sizes and positions.

## 17.0.12-alpha.1

See the curated full-train release notes for [Musoq 17.0.12-alpha.1](release-notes/v17.0.12-alpha.1.md).

### Native typed execution and public APIs

- Carry concrete source rows, parameters, records, collections, keys, aggregate/window state, and results through planning, storage, generated code, and typed result consumption.
- Add library-owned immutable SQL catalogs and explicitly registered concrete aggregate/window kernels. Custom sources and functions execute serially unless their declared permissions permit concurrency.
- Remove legacy object-valued execution and aggregate/window factory contracts; reject incompatible execution artifacts.

### SQL correctness and diagnostics

- Correct correlated APPLY/subqueries, CTE schema binding, nullable joins and ASOF probes, set operations, scalar-subquery cardinality, window frames, and structured input ownership/defaults.
- Preserve safe negated-predicate transfer and SQL membership semantics, including nulls and promoted numeric comparisons.
- Bound LIKE/RLIKE execution with a configurable regex timeout, defaulting to two seconds, and report MQ7017 safely.
- Improve TABLE/provider type and nullability validation, binary/text interpretation, and structured diagnostic locations.

### Compatibility and documentation

- Implicit simple-column and wildcard outputs now use unqualified names. Use explicit aliases to preserve qualified labels or ensure unique names.
- Integral Avg returns nullable decimal; Sum/Min/Max preserve nullable numeric input types, Count returns long, and empty non-count aggregates return null.
- This intentionally breaking alpha requires providers and libraries to rebuild against the complete five-package train and adopt native typed execution. Converter continues to bundle the execution targets.
- Refresh portable language specifications and executable SQL examples. The earlier 17.0.11-alpha.2 entry records local preparation; that version was not published to NuGet.

## 17.0.11-alpha.2

See the curated package release notes for [Musoq.Parser](release-notes/parser/v17.0.11-alpha.2.md), [Musoq.Plugins](release-notes/plugins/v17.0.11-alpha.2.md), [Musoq.Schema](release-notes/schema/v17.0.11-alpha.2.md), [Musoq.Evaluator](release-notes/evaluator/v17.0.11-alpha.2.md), and [Musoq.Converter](release-notes/converter/v17.0.11-alpha.2.md).

### Musoq.Parser

- Added structured runtime-input diagnostic locations and safe diagnostic exceptions, including MQ7014 for malformed runtime input and MQ7101-MQ7115 for interpretation failures.

### Musoq.Plugins

- Routed current local and UTC date reads through internal clock accessors so tests can control time deterministically while preserving the default system-clock behavior.

### Musoq.Schema

- Preserved runtime-input failure reasons and byte or character offsets through interpretation and datasource lifecycle diagnostics, with safe messages and source context.

### Musoq.Evaluator

- Reject a source at compile time with MQ3071 when it advertises QueryScopedRows but its described runtime schema does not implement IQueryScopedRowSourceSchema. Preserve descriptor diagnostics and the runtime guard for execution-only mismatches.
- Carry generated row shapes through join and window lowering so generated-row buffers remain available to direct-index rendering.

### Musoq.Converter

- Include the bundled C# renderer fix for generated rows in direct-index paths while continuing to reject untyped object rows and support ExpandoAdapter.
- Align the package dependency on Musoq.Evaluator 17.0.11-alpha.2.

### Compatibility and verification

- This full-train alpha aligns Musoq.Parser, Musoq.Plugins, Musoq.Schema, Musoq.Evaluator, and Musoq.Converter at 17.0.11-alpha.2. Parser and Schema add structured diagnostic APIs; no datasource provider interface contract change is intended.
- Release validation and local package verification are recorded in the curated package notes.

## 17.0.11-alpha.1

See the curated full-train release notes for [Musoq 17.0.11-alpha.1](release-notes/v17.0.11-alpha.1.md).

### Musoq.Parser, Musoq.Schema, and structured datasource contracts

- Added structured datasource inputs for typed parameters, `let` declarations, records, arrays, nested values, and direct CTE arguments with presence-aware defaults and validation.
- Added the corresponding parser, schema conversion, source registration, metadata, ownership, lifecycle, and diagnostics contracts.

### Musoq.Evaluator, Musoq.Converter, and execution targets

- Added planner-owned LIKE/RLIKE specialization with literal, prepared, and dynamic execution strategies carried through Execution IR and generated C#.
- Added Execution IR and Host ABI version 8 metadata for the new execution capabilities and preserved evaluator ownership of residual string matching.
- Avoided the .NET runtime crash in struct-key window sorting by replacing the pooled sort-key buffer with a regular array; this trades some allocation/performance efficiency for runtime stability.

### Compatibility and verification

- Published as a full five-package alpha train. `Musoq.Schema` and `Musoq.Plugins` intentionally do not claim binary compatibility with the preceding train; datasource providers must rebuild against this alpha.
- The C# target implementation remains bundled through `Musoq.Converter`; no standalone target package is introduced.

## 17.0.10-alpha.1

See the curated full-train release notes for [Musoq 17.0.10-alpha.1](release-notes/v17.0.10-alpha.1.md).

### Musoq.Converter, Musoq.Evaluator, and compile-time execution

- Added cooperative cancellation across Core compilation, analysis, execution, typed execution, diagnostics, inspection, profiling, artifact storage/loading, target rendering, Roslyn emission, and activation APIs.
- Propagated invocation cancellation through metadata discovery, runtime-settings resolution, source planning, query analysis, transformation, Execution IR lowering, target finalization, artifact packaging, and generated-code inspection.
- Hardened semantic-template, execution-compilation, and canonical-artifact cache publication, waiter cancellation, cache-hit rebinding, reader leases, and disposable artifact ownership.
- Preserved legacy overloads and exception behavior while exposing cancellation-aware overloads; cancellation remains an `OperationCanceledException` rather than a compiler diagnostic.

### Musoq.Schema and target contracts

- Added cancellation state to transient source-planning and runtime-settings resolution requests without persisting invocation tokens in reusable plans, cache keys, semantic artifacts, or portable artifact contracts.
- Added cancellation-aware target rendering, finalization, artifact-package creation, C# emission, and rendered-query inspection while retaining legacy target contracts.

### Documentation and verification

- Documented compile-time cancellation boundaries, cooperative-provider limitations, compatibility behavior, and cache-token rules.
- Corrected the ASOF JOIN diagnostic-catalog cross-reference.
- Published as a full five-package Core train so the cross-package cancellation contract and bundled C# target remain version-aligned.

## 17.0.9-alpha.2

See the curated package release notes for [Musoq.Evaluator](release-notes/evaluator/v17.0.9-alpha.2.md) and [Musoq.Converter](release-notes/converter/v17.0.9-alpha.2.md).

### Musoq.Evaluator

- Corrected source-shape field identity so dense output slots are distinct from physical schema indices, preserving positional access and qualified dictionary/name lookup while preventing duplicate indices at the compiled-artifact ABI boundary.
- Stopped advisory analysis from treating valid `CROSS JOIN` and uncorrelated derived `CROSS APPLY`/`OUTER APPLY` operations as synthetic `ON true` predicates; explicit `INNER JOIN ... ON true` warnings remain intact.

### Musoq.Converter

- Released the matching converter package so compiled artifact consumers resolve the corrected `Musoq.Evaluator` dependency and receive dynamic-source self-join packaging and load/execute parity fixes.

### Compatibility and verification

- This is a package-specific alpha release for `Musoq.Evaluator` and `Musoq.Converter`. `Musoq.Parser`, `Musoq.Plugins`, and `Musoq.Schema` remain at `17.0.9-alpha.1`; no full-train compatibility break was found.
- Release validation, the Release build, the complete solution test gate, package packing, and selected-package smoke tests passed.

## 17.0.9-alpha.1

See [release-notes/v17.0.9-alpha.1.md](release-notes/v17.0.9-alpha.1.md) for the curated full-train release notes.

### Musoq.Parser

- Added query-local `enum` and `flags enum` declarations with structured parsing and semantic diagnostics.
- Expanded language, specification, generated-code, and source-location coverage across the Runtime V2 query surface.

### Musoq.Schema

- Added portable enum descriptors, scalar values, underlying-kind metadata, and enum-aware datasource planning contracts.
- Added column-stability, replayability, and computed-projection metadata for safe planner-owned scalar reuse.
- This alpha intentionally permits breaking datasource ABI changes; providers should rebuild against the five-package 17.0.9-alpha.1 Core train.

### Musoq.Evaluator

- Added first-class enum binding, intrinsic operations, integral execution carriers, native-enum normalization, and accepted/residual source-predicate planning.
- Added default-on loop-invariant code motion and stability-aware scalar reuse with conservative volatile and boundary handling.
- Strengthened diagnostic classification, source locations, error envelopes, and cross-feature regression coverage.

### Musoq.Converter and generated execution

- Carried enum, source-contract, scalar-reuse, and diagnostic semantics through compilation, Execution IR, generated C#, and target compatibility analysis.
- Added generated-code samples, qualification baselines, and guardrails for enum carriers, stable/volatile reuse, and execution shape.

### Tooling and verification

- Added specification coverage evidence, a consolidated diagnostic regression inventory, and expanded parser/evaluator/converter/schema/benchmark tests.
- Published the full train: `Musoq.Parser`, `Musoq.Plugins`, `Musoq.Schema`, `Musoq.Evaluator`, and `Musoq.Converter`.

## 17.0.8-alpha.1

See [release-notes/v17.0.8-alpha.1.md](release-notes/v17.0.8-alpha.1.md) for the curated full-train release notes.

### Musoq.Parser

- Hardened wildcard and star-modifier metadata semantics across query scopes and added migration guidance for set-result modifier placement.
- Extended parser and diagnostic coverage for source parameters, range frames, set operations, and the current Runtime V2 language surface.

### Musoq.Evaluator

- Added required runtime datasource-parameter binding and nested source-argument traversal while preserving deterministic defaults, diagnostics, and existing positional behavior.
- Isolated wildcard discovery and interpretation-schema caches by query scope and strengthened dynamic metadata behavior.
- Added registry-backed sibling fusion, complete-set-tree ordering/slicing, standardized range frames, distribution ranking windows, and planner-to-generated-code guard preservation for `CROSS APPLY` and `OUTER APPLY`.
- Added engine-owned, opt-in query row progress with source-chunk counting, configurable cadence, monotonic snapshots, terminal flushing, and low-overhead disabled behavior.

### Musoq.Converter and generated execution

- Carried the new source-parameter, set, window, apply-guard, and telemetry semantics through physical planning, Execution IR, contextual execution, profiling, asynchronous execution, and generated C#.
- Replaced phase-entry heuristics with explicit Execution IR boundaries so `PhaseChanged` reports truthful clause entry without per-row-loop calls.

### Tooling and verification

- Added executable feature-coverage evidence, generated-code shape/runtime checks, apply-guard and telemetry integration coverage, benchmark qualification, and telemetry documentation.
- Regenerated the complete corpus of 250 current samples, 13 profiled samples, and the tracked manifest.
- Published the full train: `Musoq.Parser`, `Musoq.Plugins`, `Musoq.Schema`, `Musoq.Evaluator`, and `Musoq.Converter`.

## 17.0.7-alpha.1

See [release-notes/v17.0.7-alpha.1.md](release-notes/v17.0.7-alpha.1.md) for the curated full-train release notes.

### Musoq.Schema

- Added the optional query-scoped row transfer contracts for exact dynamic-source shapes, including immutable field metadata, deterministic shape fingerprints, concrete field readers, and generic materializers.
- Preserved the existing declared-row datasource contract as the compatibility fallback whenever a provider, target, metadata shape, or query requires it.

### Musoq.Evaluator and Musoq.Converter

- Added planner-owned query-scoped transfer selection with source identity, projected fields, lifetime, carrier kind, capability checks, deterministic fallback reasons, cache identity, and runtime capability mismatch diagnostics carried through physical planning and Execution IR.
- Added private generated row carriers and materializers that use readonly structs for conservative scan-local payloads and sealed classes for wider or escaping lifetimes, without object-array storage, reflection, delegates, or boxed readers in the hot loop.

### Musoq.Targets.CSharpClr and examples

- Added target support for the query-row-source host import and generated-code coverage for legacy fallback, readonly structs, sealed classes, empty shapes, special names, and escaping lifetimes.
- Added an opt-in-capable CSV example with concrete ref-struct readers, dynamic header/ordinal metadata, source planning, pushdown, chunking, diagnostics, cancellation, and the explicit `enableQueryScopedRows: false` legacy comparison path.

### Tooling and verification

- Added format-neutral provider guidance, lifecycle and collectible-context ownership rules, exact CLR eligibility requirements, architecture guardrails, generated samples, benchmark baselines, and qualification gates.
- Published the full train: `Musoq.Parser`, `Musoq.Plugins`, `Musoq.Schema`, `Musoq.Evaluator`, and `Musoq.Converter`.

## 17.0.6-alpha.1

See [release-notes/v17.0.6-alpha.1.md](release-notes/v17.0.6-alpha.1.md) for the curated full-train release notes.

### Musoq.Parser

- Added adjacent `r`/`R`-prefixed raw SQL string literals with exact backslash, whitespace, quote, separator, and Unicode preservation.
- Added context-aware alias and source-boundary grammar contracts, contextual `params(...)` compatibility, and structured syntax diagnostics.
- Added advisory diagnostics for suspicious ordinary-string escapes and high-confidence query hazards.

### Musoq.Evaluator

- Added context-aware advisory analysis across literals, predicates, joins, applies, CTEs, CASE/coalesce expressions, and declaration scopes.
- Added structured diagnostic propagation for symbol resolution, datasource lifecycle, runtime execution, source origins, spans, and safe envelopes.
- Hardened direct execution and generated-code diagnostic behavior while preserving cancellation, parameter binding, and datasource diagnostics.

### Musoq.Converter

- Carried raw literals, source aliases, parameters, and structured diagnostics through compilation, inspection, caching, generated C#, and execution.
- Added end-to-end coverage for raw literals, advisory warnings, required aliases, diagnostic replay, and precision propagation.

### Tooling and verification

- Published the descriptor-backed diagnostic catalog, language-spec contracts, migration guidance, and active warning/error documentation.
- Full-train release validation covers `Musoq.Parser`, `Musoq.Plugins`, `Musoq.Schema`, `Musoq.Evaluator`, and `Musoq.Converter`.

## 17.0.5-alpha.1

See [release-notes/v17.0.5-alpha.1.md](release-notes/v17.0.5-alpha.1.md) for the curated full-train release notes.

### Musoq.Evaluator

- Preserved schema ownership and provider-method binding across table transformations, nullable outer joins, CTEs, set operations, and downstream projections.
- Required alias qualification for source-injected provider methods when more than one source alias can provide the method, and documented the resulting MQ3035 ambiguity rule.
- Added comprehensive `COUNT(DISTINCT)` coverage across overloads, compositions, grouping, empty aggregates, streaming, parallel execution, and generated query inspection.

### Musoq.Converter

- Added demand-driven CLR reference discovery from execution-plan requirements, including external CLR types, nested property paths, and deterministic missing-reference diagnostics.
- Prevented broad CLR reference loading and strengthened generated C# compilation and execution-target compatibility analysis.

### Tooling and verification

- Added external CLR fixtures, architecture guardrails, generated-code samples, performance benchmarks, and solution registration for the new end-to-end coverage.
- Full-train release validation covers `Musoq.Parser`, `Musoq.Plugins`, `Musoq.Schema`, `Musoq.Evaluator`, and `Musoq.Converter`.

## 17.0.4-alpha.4

See [release-notes/evaluator/v17.0.4-alpha.4.md](release-notes/evaluator/v17.0.4-alpha.4.md) for the curated `Musoq.Evaluator` release notes.

### Musoq.Evaluator

- Preserved schema-indexed positional field bindings across materialized row carriers, CTEs, set operations, joins, and downstream projections without changing datasource or renderer contracts.
- Centralized metadata-preserving row-carrier rebinding and added a target-neutral invariant guard against unresolved indexed bindings before rendering.
- Added broad generated-code and execution coverage for `UNION`, `UNION ALL`, `INTERSECT`, `EXCEPT`, sidecar CTE modes, nullable and permuted positional schemas, nested cells, opaque names, repeated compilation, and carrier controls.

## 17.0.4-alpha.3

See [release-notes/v17.0.4-alpha.3.md](release-notes/v17.0.4-alpha.3.md) for the curated full-train release notes.

### Musoq.Evaluator and Musoq.Converter

- Enabled generated execution for publicly referenceable `DynamicObject` source roots without changing datasource source-row contracts.
- Lowered schema-advertised runtime members, including nested dynamic values, to typed DLR `GetMember` reads while preserving concrete source, chunk, loop, join, and method argument types.
- Added canonical schema-name resolution, type-hint enforcement, null guards, per-row read reuse, and explicit MQ3084 rejection for inaccessible or unsupported dynamic contracts.

### Tooling and verification

- Added behavior-focused regression coverage for constant projections, runtime names, nested nullable values, typed operators and calls, joins, contract failures, and warm-cache schema isolation.
- Added four catalogued generated-code review samples under `RuntimeDynamic`, refreshed the SHA-256 manifest, and expanded the current inventory from 233 to 237 samples.
- Added runtime-dynamic cold-compilation, cache-hit, generated hot-execution, and handwritten DLR benchmarks plus documentation of the generated-execution contract and performance boundary.

## 17.0.4-alpha.2

See [release-notes/v17.0.4-alpha.2.md](release-notes/v17.0.4-alpha.2.md) for the curated full-train release notes.

### Musoq.Evaluator

- Restored generated-execution compatibility for schema-driven positional datasource rows represented by one-dimensional `object[]` values.
- Added shared row classification and validation for public CLR members, supported dictionaries/`ExpandoObject`, and schema-indexed positional columns, including non-negative index and publicly referenceable cell-type checks.
- Preserved direct generated indexing for runtime schemas, opaque bracketed column names, dotted metadata names, nested typed-cell traversal, CTEs, joins, grouping, aggregates, and repeated compilation.

### Musoq.Converter and Musoq.Parser

- Extended MQ3084 guidance with the schema-indexed positional row contract while retaining dictionary/`ExpandoObject` guidance for flexible name-based sources.
- Kept unsupported carriers such as `object[][]`, arbitrary lists, inaccessible entities, custom dynamic objects, invalid indexes, and inaccessible cell types on the diagnostic path.

### Tooling and verification

- Added a comprehensive positional datasource contract suite and structural generated-code guardrails against reflection, dictionary adapters, and per-read helpers.
- Documented the performance boundary: typed CLR rows for fixed schemas, direct `object[]` indexing for runtime schemas, and dictionaries/`ExpandoObject` for flexible name access.
- Release verification covers the full train of five packages and the complete Release solution test gate.

## 17.0.4-alpha.1

See [release-notes/v17.0.4-alpha.1.md](release-notes/v17.0.4-alpha.1.md) for the curated full-train release notes.

### Musoq.Parser

- Added C# postfix cast alias parsing and expanded lexer span/string-escape handling while preserving diagnostics and existing SQL syntax.

### Musoq.Evaluator

- Reduced repeated compilation work with parsed-query, semantic-template, and canonical execution artifact caches.
- Added typed execution shapes, direct projections, reusable row carriers, reflection-free field access, and stricter cast behavior for scalar, method, aggregate, and window expressions.

### Musoq.Converter

- Added batched execution compilation, shared C# compilation and assembly-loading infrastructure, purpose-aware rendering, artifact telemetry, and generated-code optimization paths.
- Raised the host ABI contract to v2 with canonical portable symbol comparison, equivalent-import deduplication, and conflicting-contract detection.

### Tooling and verification

- Added evaluator performance samples, benchmarks, phase measurements, cache/batch safety tests, generated-code guardrails, and release packaging coverage.
- Release validation passed with 16,923 total tests: 16,919 passed, 4 skipped, and 0 failed.

## 17.0.3-alpha.3

See the curated package release notes for [Musoq.Evaluator](release-notes/evaluator/v17.0.3-alpha.3.md) and [Musoq.Converter](release-notes/converter/v17.0.3-alpha.3.md).

### Musoq.Evaluator

- Removed read-side lock contention from bounded runtime caches by publishing immutable lookup snapshots while preserving bounded insertion and eviction behavior.
- Removed read-side locking from weak type caches and kept cache resets atomic.
- Reduced dynamic nested-value lookup overhead with direct cached-accessor fast paths while preserving dictionary, dynamic-object, indexed-path, and missing-member behavior.

### Musoq.Converter

- Made contextual artifact rendering an explicit `BuildItems` invariant instead of relying on raw build-item dictionary access.
- Applied the same reusable-artifact render context during compilation and strict artifact validation so validation regenerates artifacts under the original execution assumptions.

### Tooling and verification

- Added evaluator cache and nested-value correctness coverage, converter artifact compatibility tests, four generated performance samples, benchmark separation, and duration-reporting tooling.
- Documented evaluator performance baselines and validation evidence for reflected joins, correlated subqueries, window/CTE/set operations, and table projection.
- Fixed package smoke validation so an Evaluator-only consumer requires only the bundled target abstractions, while Converter consumers still require the complete bundled target set.
- Release validation passed with 16,795 total tests: 16,791 passed, 4 skipped, and 0 failed. Both package-specific manifests contain the expected `.nupkg` and `.snupkg`, and clean consumer smoke tests passed.

## 17.0.3-alpha.2

See [release-notes/v17.0.3-alpha.2.md](release-notes/v17.0.3-alpha.2.md) for the curated GitHub Release text.

### Musoq.Evaluator

- Fixed root `DESC #schema` and `DESC FUNCTIONS #schema` metadata binding so they do not dispatch the filtered raw-constructor overload with an empty method name.
- Preserved method-specific binding for constructor, table, column, settings, query, and ordinary datasource paths.

### Tooling and verification

- Added an end-to-end raw-constructor dispatch matrix that fails on empty-name filtered lookups and covers the complete `DESC` surface.
- Release validation passed with 16,779 total tests: 16,775 passed, 4 skipped, and 0 failed. The five registered packages are validated through Release packaging and package smoke tests.

## 17.0.3-alpha.1

See [release-notes/v17.0.3-alpha.1.md](release-notes/v17.0.3-alpha.1.md) for the curated GitHub Release text.

### Musoq.Parser

- Added contextual `WITH RECURSIVE`, CTE column lists, recursive shape diagnostics, and keyed recursive `UNION` syntax.
- Added named datasource argument syntax with source-only parser metadata and stable invalid-form diagnostics.

### Musoq.Evaluator

- Added iterative breadth-first semi-naive recursive CTE execution with typed reusable frontiers, full-row/keyed identity, stable typed invariant snapshots, direct reusable indexes, cancellation, and independently configurable row, iteration, and snapshot-row limits.
- Added ordinary and recursive CTE composition, strict anchor-derived output typing, optimizer containment, and fixed-point column liveness.
- Added compile-time binding of case-insensitive named datasource arguments, reflected optional defaults, deterministic overload diagnostics, and canonical positional lowering across direct, coupled, APPLY, and DESC source surfaces. Existing positional datasource calls and public `Musoq.Schema` signatures remain compatible.
- Hardened named datasource maintenance paths: canonical vectors are reused by metadata/planning and property-source re-resolution, hidden or mismatched reflection parameters cannot become public names, unsupported function-shaped sources report `MQ2034`, and positional APPLY overloads remain compatible.

### Musoq.Converter

- Added dedicated recursive logical, physical, and execution plans plus CSharp CLR generation with context-free value-type frontier rows and cache/artifact signatures for effective recursive limits.

### Tooling and verification

- Expanded the corpus to 229 current generated-code samples and 13 profiled samples, with 68 supported recursive result contracts, 51 unsupported diagnostic contracts, computed pair coverage, Roslyn shape checks, and scoped mutation checks.
- Added six-tier performance gates over three cohorts for eight handwritten-equivalent scenarios, full-mode and overhead regression, recursive compilation, and ordinary CTE regression.

## 17.0.2-alpha.3

See [release-notes/v17.0.2-alpha.3.md](release-notes/v17.0.2-alpha.3.md) for the curated GitHub Release text.

### Musoq.Parser

- Extended correlated subquery support across predicate, quantified, scalar, and `CROSS APPLY` forms, including null-aware semantics.

### Musoq.Plugins

- Added typed correlated scalar-subquery results and aggregate kernels used by indexed execution.

### Musoq.Evaluator

- Added a phase-aware correlated-subquery pipeline covering equality and bounded range correlation, composite keys, hash/single/mark/semi/anti join strategies, per-key scalar shaping, and CTE sidecar indexes.
- Added deterministic empty-result, scalar-cardinality, null-key, set-operator, window, `QUALIFY`, `PIVOT`, `UNPIVOT`, and `ASOF` composition handling.

### Musoq.Converter

- Updated generated C# execution support for correlated subquery joins, typed scalar carriers, range frames, and bundled target assemblies.

### Tooling and verification

- Added correlated-subquery generated samples, integration coverage, performance gates, and benchmark report comparison tooling.
- Unsupported correlated shapes are rejected with `MQ2024_InvalidSubquery` instead of falling back to hidden per-row execution.

## 17.0.2-alpha.2

See [release-notes/v17.0.2-alpha.2.md](release-notes/v17.0.2-alpha.2.md) for the curated GitHub Release text.

### Release Infrastructure

- Added datasource ABI package compatibility validation for `Musoq.Plugins` and `Musoq.Schema`.
- Added release-script tests and packaging guardrails that prevent test-only projects from being packed.
- Hardened full-train package validation and consumer smoke coverage for the release artifact set.

## 17.0.2-alpha.1

See [release-notes/v17.0.2-alpha.1.md](release-notes/v17.0.2-alpha.1.md) for the curated GitHub Release text.

### Musoq.Evaluator

- Added a portable execution core with stable type, callable, constant, operation, semantics, and host ABI contracts.
- Added deterministic target capability validation, portable subset conformance coverage, and target-aware execution semantics/cache fingerprints.
- Intentionally changed the public-looking Execution IR surface to use portable descriptors instead of CLR reflection and arbitrary object payloads.

### Musoq.Converter

- Added the internal execution-target composition pipeline while preserving the existing CSharpClr public compilation and execution APIs.
- Bundled the internal target implementation assemblies in `Musoq.Converter` instead of publishing them as separate NuGet packages.
- Added release package validation that verifies the bundled assemblies, symbols, dependency graph, and clean consumer restore path.

## 17.0.1-alpha.2

See [release-notes/evaluator/v17.0.1-alpha.2.md](release-notes/evaluator/v17.0.1-alpha.2.md) for the curated GitHub Release text.

### Musoq.Evaluator

- Optimized runtime-v2 chunked parallel aggregate rendering with query-specific chunk workers, local shard loops, and fused aggregate result emission.
- Added weather-measurement generated-code and benchmark coverage for runtime-v2 single aggregate fast paths.
- Tracked the generated-code sample corpus so code generator changes produce reviewable Git diffs.
- Tightened generated-code snapshot validation so missing tracked samples fail instead of being skipped.

## 17.0.0-alpha.4

See [release-notes/v17.0.0-alpha.4.md](release-notes/v17.0.0-alpha.4.md) for the curated GitHub Release text.

### Musoq.Parser

- Added canonical runtime-v2 script parameter type cataloging and `MQ7006_UnknownScriptParameter`.

### Musoq.Schema

- Added public runtime-v2 contract signature constants for artifact and cache compatibility.

### Musoq.Evaluator

- Added strict unknown runtime parameter validation while preserving missing/null/type-mismatch precedence.
- Added canonical `ScriptParameterContract` metadata for declared type names, canonical engine type names, CLR types, nullability, collection elements, and defaults.
- Fixed CTE sidecar join-chain lowering for final projection filters over aliases introduced by sidecar probes.

### Musoq.Converter

- Exposed canonical parameter contracts through compiled query, typed/profile query, generated runnable, and typed artifact APIs.
- Included the runtime-v2 contract signature and CTE sidecar option in artifact validation, semantic hashes, and execution compilation cache keys.

## 17.0.0-alpha.3

See [release-notes/v17.0.0-alpha.3.md](release-notes/v17.0.0-alpha.3.md) for the curated GitHub Release text.

### Musoq.Evaluator

- `CompiledQuery` now supports disposal so artifact-loaded queries can release loader-owned lifetimes.

### Musoq.Converter

- Updated runtime-v2 compiled artifacts to format version `2` with planning-shape validation for fast artifact loads.
- Added strict generated-code hash validation as an opt-in artifact load mode.
- Added a lifecycle-aware artifact loader result API and collectible default artifact byte loader.
- Strengthened persisted artifact engine signatures with informational versions and module IDs.

## 17.0.0-alpha.2

See [release-notes/v17.0.0-alpha.2.md](release-notes/v17.0.0-alpha.2.md) for the curated GitHub Release text.

### Musoq.Parser

- Added `MQ8002_CompiledArtifactIncompatible` diagnostics for runtime-v2 compiled artifact validation and loading failures.

### Musoq.Converter

- Added the runtime-v2 compiled artifact API for host-managed cross-process compiled query persistence.
- Added artifact loading from bytes with an optional per-call custom runnable type loader for host-owned `AssemblyLoadContext` strategies.
- Artifact loading now revalidates current script, schema, compilation options, and generated code shape before creating a fresh executable query.

## 17.0.0-alpha.1

See [release-notes/v17.0.0-alpha.1.md](release-notes/v17.0.0-alpha.1.md) for the curated GitHub Release text.

### Release Infrastructure

- Added secure tag-driven release planning for full-train and package-specific NuGet publishing.
- First alpha release train using tag-driven NuGet publishing.

### Musoq.Parser

- Added Runtime V2 grammar coverage for strict postfix casts, script parameters, script variables, SELECT alias visibility, star modifiers, derived tables, inline `VALUES`, richer subqueries, set-operation keys, full/semi/anti/cross joins, APPLY ordinality, aggregate `FILTER`, `PIVOT`, `UNPIVOT`, window frames, `NULLS FIRST` / `NULLS LAST`, and `QUALIFY`.
- Updated interpretation schema calls to generic syntax such as `Interpret<Header>(bytes)` and `Parse<LogEntry>(text)`.
- Added grammar coverage for TABLE column read modifiers and COUPLE source runtime settings profiles.

### Musoq.Plugins

- Added source-contract and source-runtime-settings specification coverage for datasource authors.
- Documented datasource read modifiers for TABLE columns, including `encoding`, `culture`, `format`, `trim`, and `source <key> '<value>'`.
- Documented source contract diagnostics reported from `DescribeSource` and `TryPlanSource`, including warning `MQ5013` and blocking error `MQ3071`.

### Musoq.Schema

- Added TABLE/COUPLE metadata contract updates for source runtime settings profiles, read modifiers, and source contract diagnostics.
- Added per-column read-modifier metadata semantics and duplicate-modifier validation rules.

### Musoq.Evaluator

- Added Runtime V2 query behavior coverage for script values, projection shaping, grouping, joins, APPLY, VALUES sources, subqueries, set operations, aggregate filtering, pivoting, unpivoting, windows, `QUALIFY`, null handling, row-presence predicates, and metadata description statements.
- Added binary/text interpretation schema behavior for value validations, `repeat until eof`, switch payloads, and bounded substreams.

### Musoq.Converter

- Added full-train Runtime V2 conversion surface notes covering the new parser/evaluator query features, TABLE/COUPLE source contracts, and interpretation schema syntax.

### Runtime architecture

- Completed the runtime-v2 execution ownership split across semantic phases, portable execution IR, physical lowering, target composition, generated-code rendering, and execution-plan dispatch.
- Added immutable handoffs for execution artifacts and runtime metadata, per-run query state isolation, true asynchronous row execution, deferred-result lifetime leasing, generated assembly ownership, and bounded runtime caches.
- Preserved diagnostic exception taxonomy and explicit compatibility boundaries while removing legacy lowering-kernel and interpreter lifetime coupling.

- Added contextual-keyword collision catalogs, parser recovery coverage, named-source documentation ratchets, architecture budgets, and release guardrails for the completed runtime-v2 boundaries.
