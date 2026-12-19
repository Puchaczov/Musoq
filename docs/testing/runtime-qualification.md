# Local 18.0.0-alpha.1 qualification

Use the [migration guide](../runtime-migration-v18.md) for deployment. Compare the
[provider API review](abstractions-compatibility.md) and [limited measurements](abstractions-performance.md)
with the [earlier Runtime performance review](runtime-performance.md). The reference
for the Abstractions split is `36f1296dd`. The two splits share the same prerelease
version. Identify the candidate by its Git commit and archive SHA-256 values.

## Acceptance checks

- Restore and build the Release solution with the pinned SDK policy and check
  CSharpier. Run all Release tests, including the archive and generated-code
  guards. Four opt-in sample refresh utilities are skipped during normal testing.
- Run the [isolated host](../../scripts/compatibility/Standalone/Test-StandaloneRuntime.ps1).
  It compiles fixtures in one process and executes them with direct constructor
  calls in another. Check all 38 results, including both DESC paths, recursive
  limits, nullable outputs, profiling and typed execution. Check the missing
  Runtime and missing Abstractions controls separately.
- Inspect [assembly references](../../scripts/compatibility/Get-ExecutionReferences.ps1),
  deployment files and loaded names. The isolated host uses Abstractions,
  Plugins, Schema, Runtime and the scenario provider. Exclude Parser, Formatter,
  Evaluator, Converter, target assemblies and Roslyn.
- Check artifact rejection through ordinary format 11 and typed version 9. Generate
  fresh artifacts with ordinary format 12 and typed version 10.
- Compare public APIs against 17.0.25, 17.1.0 and the pre-split alpha.
  Run the [provider checks](../../scripts/compatibility/Test-IntervalProvider.ps1)
  with the five fixture DLLs described in the API review. Verify their hashes.
- Test release scripts and validate the full-train input `v18.0.0-alpha.1`.
  Pack offline from the Release build. Verify all eight package pairs with
  [Test-ExecutionPackages.ps1](../../scripts/release/Test-ExecutionPackages.ps1).
  Check source revisions, dependency versions, the manifest and the Release
  payload hashes for Abstractions and the Runtime bundled in Evaluator.
- Restore fresh Schema-only and all-package applications, verify the restored
  archives against the local feed and run both. Exclude Parser from the
  Schema-only output.

## Local evidence

The candidate evidence root is `.artifacts/abstractions-extraction/w15`.
Use `head.txt`, `validate.json`, `hashes.csv`, `packages/release-package-files.txt`
and the archive metadata to match a build. The Release, provider and isolation
logs sit beside them. The isolation log identifies the separate fixture directory
with the generated assemblies and file and load inventories.

This scope excludes hosted CI, tagging, publication and downstream repository
changes. Recheck cold compilation and the earlier workload sensitivities before
promoting beyond this experimental line.
