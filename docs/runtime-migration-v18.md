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

## Rebuild stored queries

Keep the original SQL, schema inputs, options and typed output contracts. Invalidate
old caches and regenerate table artifacts in format 6 and typed artifacts in version 4.
Use `InstanceCreator` in Converter for compilation and loading. A version mismatch
requires recompilation. Changing an old artifact's version field leaves its old
assembly references intact.

## Deploy an execution-only host

Keep Evaluator, Converter and their compiler dependencies on machines that compile
SQL or load artifacts through the public loading APIs. An ordinary application
using these APIs can keep deploying its complete build output.

For a separate host that already has a newly generated runnable, deploy the query
assembly, Runtime, Schema, Plugins, Parser and the required provider, user libraries
and their dependencies. Bind the provider, source execution plans, runtime settings
and logger before executing. Preserve the compilation's source identities, parameter
contract and typed result shape. The generated code can execute without Evaluator,
Converter, the target assemblies or Roslyn. A provider or host that references any
of these directly will still require them.

## Check datasource compatibility

Providers using only the Schema and Plugins contracts need no source migration for
this split. Test existing binaries with the upgraded host, including dependency
resolution and any package version constraints. Rebuild providers that directly
use moved Evaluator types using the mappings above. Keep the host, provider and
compiled query on the same Runtime assembly identity.

For rollback, restore the previous host and its matching packages and query
artifacts together. Keep the previous cache separate until the upgrade is complete.
