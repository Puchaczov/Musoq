# Upgrade query hosts and providers to Musoq 18.0.0-alpha.1

## Upgrade the host

1. Keep the .NET 10 target. Align the Core packages you use on `18.0.0-alpha.1`.
   Keep the existing Converter or Evaluator package reference. The Evaluator package
   includes `Musoq.Runtime.dll` and its XML documentation. Its symbol package includes
   the Runtime PDB. There is no separate Runtime package to install.
2. Rebuild consumers of Evaluator and Converter. Public signatures now use types
   from a different assembly. Recompile libraries that expose those types even if
   they infer local variables with `var`. When building from project references,
   add a direct reference to `Musoq.Runtime.csproj` where you consume those types.
3. Update source imports, fully qualified names, exception filters and any stored
   assembly-qualified type names. Keep the Evaluator import for compilation options
   and planning. Use the following mappings for execution.

| API | Previous namespace | New namespace |
| --- | --- | --- |
| `CompiledQuery`, `CompiledTypedQuery<TOut>`, runnable contracts, progress and execution limits | `Musoq.Evaluator` | `Musoq.Runtime` |
| `Table`, `Row`, `Column` | `Musoq.Evaluator.Tables` | `Musoq.Runtime.Tables` |
| `QueryExecutionException`, `ScriptParameterBindingException` | `Musoq.Evaluator.Exceptions` | `Musoq.Runtime.Exceptions` |
| Execution helpers such as `TableProjectionRows` | `Musoq.Evaluator.Helpers` | `Musoq.Runtime.Helpers` |
| Query row streams such as `QueryTableEnumerable<T>` | `Musoq.Evaluator.Runtime` | `Musoq.Runtime` |
| Execution profiling types such as `QueryProfileRecorder` | `Musoq.Evaluator.Diagnostics` | `Musoq.Runtime.Diagnostics` |
| Roslyn reference services such as `MetadataReferenceCache` | `Musoq.Evaluator.Runtime` | `Musoq.Evaluator.CompilerServices` |

## Update datasource and diagnostic code

Use the public `Musoq.Abstractions` package at `18.0.0-alpha.1` for shared
types. Schema brings it in transitively. Add a direct package reference if
your project exposes those types or previously referenced Parser just to use
them. Retain Parser when you parse SQL or work with syntax nodes.

| Previous API | Replacement |
| --- | --- |
| `Musoq.Parser.TextSpan` | `Musoq.Abstractions.TextSpan` |
| `Musoq.Parser.Diagnostics` types such as `Diagnostic`, `DiagnosticCode`, `SourceText`, `SourceLocation`, `DiagnosticInputLocation`, `IDiagnosticException` and `RuntimeInputFailureReason` | Same type names in `Musoq.Abstractions.Diagnostics` |
| `MusoqErrorEnvelope`, `MusoqErrorEnvelopeFormatter`, `ErrorMetadataCatalog` and exception conversions | `Musoq.Abstractions.Diagnostics` |
| `Musoq.Parser.ScriptParameterTypeCatalog` and `ScriptParameterTypeDescriptor` | `Musoq.Abstractions.Types` |
| `Musoq.Parser.Nodes.NullNode.NullType` | `Musoq.Abstractions.Types.SqlNullType` |

Use `SqlNullType.Instance` for an untyped SQL NULL and `SqlNullType.IsNull`
to recognize either the marker or its CLR type token. Use `ExecutionDiagnosticCatalog`
for shared execution messages. Parser retains `ErrorCatalog`, `DiagnosticBag`,
syntax formatting and the `AddError` extension for bags. Keep both namespace
imports when a compiler tool needs those services alongside shared diagnostics.

Rebuild providers and hosts against the same package set. The new assembly and
namespace identities break binary compatibility even when source still builds.
For example, an old call to `DataSourceException.Code` can throw
`MissingMethodException` because the getter now returns the shared diagnostic
code. Rebuild the caller and replace any cached copies of its dependencies.
Exercise schema discovery, parameter binding, provider failures and warnings
before deployment.

Predicate pushdown still uses `Musoq.Schema.Optimization`. Inspect
`SourcePlanRequest.Predicate` as a `SourcePredicateExpression` and report
`AcceptedPredicate` and `ResidualPredicate` on `SourcePlanResult`. Leave
unsupported conditions for Core to evaluate. Providers need no syntax tree
or Parser reference for this negotiation.

## Rebuild stored queries

Keep the original SQL, schema inputs, options and typed output contracts. Invalidate
old caches and regenerate table artifacts in format 7 and typed artifacts in version 5.
This includes queries built with earlier local 18.0.0-alpha.1 binaries.
Use `InstanceCreator` in Converter for compilation and loading. A version mismatch
requires recompilation. Changing an old artifact's version field leaves its old
assembly references intact.

## Deploy an execution-only host

Keep Evaluator, Converter and their compiler dependencies on machines that compile
SQL or load artifacts through the public loading APIs. An ordinary application
using these APIs can keep deploying its complete build output.

For a separate host that already has a newly generated runnable, deploy the query
assembly, Runtime, Abstractions, Schema, Plugins and the required provider, user libraries
and their dependencies. Bind the provider, source execution plans, runtime settings
and logger before executing. Preserve the compilation's source identities, parameter
contract and typed result shape. The generated code can execute without Parser,
Evaluator, Converter, the target assemblies or Roslyn. A provider or host that references any
of these directly will still require them.

## Roll back

Restore the previous host and its matching packages and query
artifacts together. Keep the previous cache separate until the upgrade is complete.
