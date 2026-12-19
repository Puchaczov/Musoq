# Runtime ownership

Read the [repository instructions](../../../AGENTS.md) and [architecture rules](../../../.claude/rules/architecture.md).
This assembly owns the execution contracts and operations used by compiled queries. Keep planning,
code generation, artifact loading and Roslyn outside this assembly. Pass execution decisions through
typed values. Avoid introducing allocations or indirection on row paths.

The Evaluator package supplies the runtime assembly. Keep it independently buildable and non-packable.
Use the evaluator runtime and code generation test projects for execution and generated-code coverage.

Keep Parser out of execution dependencies. Share diagnostics and type identities through Musoq.Abstractions. Check both file and load inventories in the isolated host.

## Metadata boundaries

Execution receives typed rows, parameter slots and preselected operations. The compiler owns
Roslyn references, visitors and plan annotation. Its services live under
`Musoq.Evaluator.CompilerServices`.

Datasource descriptions consume the constructor and method metadata provided by the schema
contract. The description code reads parameter defaults, attributes and documentation identifiers
when the provider supplies reflection metadata. The contract does not expose all of those facts
as typed values. Keep this inspection confined to metadata requests. Verify overload selection,
optional arguments and structural limits whenever the provider metadata changes.

Runtime type names and legacy parameter descriptors can receive CLR types and type names at
binding time. Their nullable, nested and generic identities require CLR metadata. Keep type-name
resolution out of row loops and retain bounded weak caches so collectible query types can unload.
