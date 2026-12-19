# Parser publication checks

From the repository root, use PowerShell 7.2 or newer and the Windows x64 .NET 10 Native AOT prerequisites described in the [parser guide](../../../docs/parser-native-aot.md).

```powershell
pwsh -NoProfile -File scripts/compatibility/ParserAot/Test-ParserAot.ps1 -Configuration Release -RuntimeIdentifier win-x64
```

Use `-UseEnvironmentalTools` only when the shell already has the Visual C++ linker on PATH and the MSVC, Windows SDK and UCRT x64 libraries on LIB. Use `-Measure` for local timing and allocation samples. The runner measures whole process duration separately from in-process parsing and traversal. Timings are descriptive and depend on the machine.

The runner publishes each client independently as an untrimmed managed application, a fully trimmed managed application and a Native AOT executable. Keep the minimal application limited to the public parse result. Keep expected type names outside the inspection executable so they cannot make missing type metadata available.

Add a named SQL fixture in [Cases/Corpus.ps1](Cases/Corpus.ps1) with its expected facts and exit status. Use exact `field=` or `projection=` lines for type checks. Every mode must satisfy those independent expectations. The trimmed and native snapshots must also match the managed snapshot exactly after removing the dynamic-code capability line.

The output directory printed at startup contains the source revision, SDK information, case inputs, publication logs, arguments, per-case snapshots and a CSV summary. Check `failures.txt` and the appropriate `publish.log` or `.stderr` file first. The default destination is `.artifacts/issue231/qualification/`. Each run uses fresh directories. CI retains the diagnostic files on failure.

## Reviewing warning boundaries

- `ParserTypes.JaggedVector` has a member-specific IL3050 exception. The first vector for each built-in leaf is statically available. Additional vectors have reference-type elements and the consumer inspects their type and element chain. Verify all leaf families and mixed repetitions after runtime upgrades. Do not extend this exception to provider types or array allocation.
- `AstChildren.Describe` scopes IL2026 to the external-member call because the C# analyzer cannot see the embedded ILLink substitution. The linker still checks reachability. Native execution also excludes the call through the dynamic-code check. The extension probe checks both sides of this boundary.
- Bound indexer constructors accept arbitrary provider metadata. Their trimming annotations communicate the requirement at construction. Only those constructors install the legacy lookup delegate. Token-only parser nodes do not discover indexers.

When changing the structure of a node, update the matching typed rule in `Musoq.Parser/Nodes/Structure` and its behavioral tests. The source guard in `ParserStructuralTraversalTests` checks child coverage, intentional aliases, inherited shapes and leaves.
