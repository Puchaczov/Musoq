# Runtime ownership

Read the [repository instructions](../../../AGENTS.md) and [architecture rules](../../../.claude/rules/architecture.md).
This assembly owns the execution contracts and operations used by compiled queries. Keep planning,
code generation, artifact loading and Roslyn outside this assembly. Pass execution decisions through
typed values. Avoid introducing allocations or indirection on row paths.

The Evaluator package supplies the runtime assembly. Keep it independently buildable and non-packable.
Use the evaluator runtime and code generation test projects for execution and generated-code coverage.
