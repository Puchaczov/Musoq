# Local 18.0.0-alpha.1 qualification

Use this record with the [migration guide](../runtime-migration-v18.md) and
[performance review](runtime-performance.md). The reference source is
`20cd2d395e91de5545949882221a20def153cf45` (17.1.0).
The release metadata and product code are at `43e830dc1`. The final local
candidate adds this record. Use the repository commit inside each package
and the SHA-256 manifest to identify the exact build.

## Acceptance checks

- Restore and build the Release solution with the pinned SDK policy and check
  CSharpier. Run all Release tests, including the archive and generated-code
  guards. Four opt-in sample refresh utilities are skipped during normal testing.
- Run the [isolated host](../../scripts/compatibility/Standalone/Test-StandaloneRuntime.ps1).
  It compiles fixtures in one process and executes them with direct constructor
  calls in another. Check all 22 results, forbidden dependencies and the
  missing-Runtime control. The fixture binder is specific to these providers.
- Inspect the assembly references of Runtime, Plugins, Schema and Parser.
  None may reference Evaluator, Converter, target assemblies or Roslyn.
- Compare public APIs against 17.0.25 and 17.1.0. Changes in Converter and
  Evaluator require host migration. Schema and Plugins must pass independently
  even when the alpha packer skips its automatic ABI baseline check.
- Run the [provider checks](../../scripts/compatibility/Test-IntervalProvider.ps1)
  with the original 17.0.25 package binary, the frozen 17.1.0 build and a rebuilt
  fixture. Verify each file hash before and after the nine interval checks.
  This covers Core fixtures. Third-party providers can have additional dependencies.
- Test release scripts and validate the full-train input `v18.0.0-alpha.1`.
  Pack offline from the Release build. Verify the seven package pairs and
  their source commit against the manifest. Only the Evaluator pair should
  contain the Runtime DLL, XML documentation and PDB. Compare those payloads
  byte for byte with the build. Reject a Runtime package dependency.

## Local evidence

The local evidence root is `.artifacts/runtime-extraction/wave14`.
The release definition, archive checksums and manifest are `validate.json`,
`hashes.csv` and `packages/release-package-files.txt`. The test, packaging,
provider and isolation logs sit beside them. The isolation log identifies
the separate fixture directory with file and load inventories. The baseline
and earlier wave directories preserve the frozen inputs and measurement evidence.

This scope excludes hosted CI, tagging, publication and downstream repository
changes. Recheck the two workload sensitivities in the performance review before
promoting beyond this experimental line.
