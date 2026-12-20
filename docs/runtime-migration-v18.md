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
| `Row`, `Column` | `Musoq.Evaluator.Tables` | `Musoq.Runtime.Tables` |
| `QueryExecutionException`, `ScriptParameterBindingException` | `Musoq.Evaluator.Exceptions` | `Musoq.Runtime.Exceptions` |
| Execution helpers such as `TableProjectionRows` | `Musoq.Evaluator.Helpers` | `Musoq.Runtime.Helpers` |
| Row stream contract `IQueryRows<T>` | `Musoq.Evaluator.Runtime` | `Musoq.Runtime` |
| Execution profiling types such as `QueryProfileRecorder` | `Musoq.Evaluator.Diagnostics` | `Musoq.Runtime.Diagnostics` |
| Roslyn reference services such as `MetadataReferenceCache` | `Musoq.Evaluator.Runtime` | `Musoq.Evaluator.CompilerServices` |

## Consume values synchronously

For callers that can process a result one row at a time, implement
`Musoq.Runtime.IQueryValueConsumer` on a struct and pass it by reference to
`CompiledQuery.Consume`. The optional `Begin` callback receives columns once,
including for an empty result. `Visit<T>` receives each value in column order
with its projected type, including nullable values. Copy anything you need
after the callback. Return `false` from `EndRow` to stop reading. Consumer
exceptions propagate to the caller. Supply a cancellation token to interrupt
an active read.

Use `CompilationOptions.WithDirectConsumption()` to generate an additional
entry point for eligible single-source serial projections. This increases
generated code size. Other plans and queries compiled without the option
deliver callbacks through the row stream. Continue using `Run` to retain
individual rows or `RunAsync` for asynchronous providers.

## Replace table results

Remove dependencies on `Table`, `Musoq.Schema.IReadOnlyTable`, `ForceTableResultMaterialization` and
`WithTableResultMaterialization`. Keep `ISchemaTable` for datasource metadata.

| Operation | New API |
| --- | --- |
| Read an ordinary query | `CompiledQuery.Run()` returns `IQueryResult<IReadOnlyRow>`. Read values with `GetValue<T>(ordinal)` or `VisitColumns`. |
| Read a typed query | `CompiledTypedQuery<T>.Run()` and the typed builder return `IQueryResult<T>`. |
| Inspect the schema before reading rows | Use `result.Columns`, including for an empty result. |
| Count, index or replay rows | Use `Count()` for a single count or collect once with `ToArray()` for random access and replay. |
| Read asynchronously | Use `await foreach` on `RunAsync(...)`, which returns `IAsyncQueryResult<T>`. |
| Integrate generated code | Bind an ordinary runnable through `IRowRunnable`. Profiling receives a `QueryRunContext`. |

### Read one execution

A result implements `IEnumerable<T>` and the non-generic `IEnumerable` through
`IQueryRows<T>`. Prefer the generic interface to keep value types unboxed.
Keep the result interface when you need the column names, ordinals and types.
Reading `Columns` also works for an empty result.

For an existing `Musoq.Runtime.CompiledQuery` with an integer ID in column zero,
read the header and the first ten rows in one pass.

```csharp
var result = query.Run();
Console.WriteLine(result.Columns[0].ColumnName);
foreach (var row in result.Take(10))
    Console.WriteLine(row.GetValue<int>(0));
```

Use a fresh `Run()` for each execution. Calling `Any()`, `First()` or `Count()`
consumes that result's one enumeration. For indexing or replay, call
`var snapshot = query.Run().ToArray();` once. Rows remain readable after
advancing the reader. A reference-valued cell still refers to its original object.

Keep the compiled query alive until reading starts. Disposing a `CompiledQuery`
prevents new readers and releases its resources once all active readers close.
Use `foreach` or `await foreach` so a break or exception closes the reader.
Wrap invocation and enumeration in your error handler. Parameter errors or
cancellation can surface at invocation, and source or expression failures can
follow successful rows. Collect before sending if your client needs atomic output.

A scan can yield the first matching row while later chunks are still unread.
A provider can prepare a whole chunk at once. Ordering, grouping and windowing
may require a complete input or partition before a result is available.
A join can build an index first, and a reused common table expression may
need storage. Account for these operations when estimating memory and latency.

### Plan for early termination

A direct serial projection reads until it finds a match. Calling `First()`
can still scan every input row if the last row is the first match. For an
eligible parallel projection, the first match is produced inline. Continuing
the enumeration can start bounded work on later rows. Results stay in input
order. Breaking out disposes the reader and stops further scheduling. Work
already started can finish, so a ten-row response may read more than ten
source rows. Provider chunk sizes also affect the amount read ahead.

Use `RowsKind` on a typed inspection result to distinguish `DirectRows`,
`OrderedParallelRows` and `BufferedRows`. Use `BuffersFinalRows` to check
for a separate result buffer. A direct output can still wait for an upstream
sort or a group to finish. Inspect those operators when diagnosing first-row
latency. If your application matched the former `MaterializedTableRows` or
`RequiresComputeTableMethod` members, update those checks and rebuild it.

Use the public result interfaces for host integrations. Remove uses of
`QueryEnumerable<T>`, `QueryRows.FromShards`, `QueryRows.FromRowShards` and
the eager typed shard helpers. Keep any application-specific collection or
indexing at the consumer boundary.

### Use a typed projection

In a .NET 10 console project with implicit usings and a Converter reference,
map SQL aliases to public output members. This example prints `Name` and `Ada`.

```csharp
using MusoqApi = Musoq.Converter.Musoq;

IReadOnlyList<Person>[] chunks = [[new Person("Ada", 38), new Person("Tom", 27)]];
var names = MusoqApi.CompileAndRun<Person, NameRow>(
    "select p.Name as Name from #A.entities() p where p.Age > 30",
    chunks
);
Console.WriteLine(names.Columns[0].ColumnName);
foreach (var person in names)
    Console.WriteLine(person.Name);

public sealed record Person(string Name, int Age);
public readonly record struct NameRow(string Name);
```

For repeated runs, compile once with `MusoqApi.Compile<Person, NameRow>(sql)`
and pass `MusoqApi.Source("#A", "entities", chunks)` after the cancellation
token on each `Run` or `RunAsync` call.

### Read asynchronously

For the same integer projection, pass the caller's cancellation token to
`RunAsync`. Start an asynchronous enumeration directly.

```csharp
await foreach (var row in query.RunAsync(cancellationToken))
    Console.WriteLine(row.GetValue<int>(0));
```

Direct projections can await chunks from an asynchronous provider.
Synchronous sources and other operators execute inline and may block
`MoveNextAsync`. Cancellation from `RunAsync` or `WithCancellation` is
cooperative. The same rules apply to typed results. The in-memory builder
and shorthand also offer `CompileAndRunAsync`.

### Choose rows with profiling or a completed report

When compiling an ordinary query, set the `instrumentationMode` argument of
`Musoq.Evaluator.CompilationOptions` to `QueryInstrumentationMode.Full` for
operator statistics or `QueryInstrumentationMode.SourceBoundaries` for source
statistics alone. Consume the profiled rows
before reading the snapshot.

```csharp
var run = query.RunWithProfile();
foreach (var row in run.Rows)
    Console.WriteLine(row.GetValue<int>(0));
Console.WriteLine(run.RowCount);
Console.WriteLine(run.ProfileText);
```

`IsFinalized` signals that `Profile` and `ProfileText` are available.
`IsComplete` requires successful exhaustion. After an early stop, cancellation
or failure, the finalized snapshot is partial and `RowCount` counts only rows
delivered to the reader. `Exception` records an execution failure.
Typed profile queries follow the same lifetime through `RunWithProfile`.

For a complete report without consuming rows yourself, use
`InstanceCreator.ExplainAnalyze(...)` or `CompileForExplainAnalyze(...).Run()`.
These execute to completion. The returned `ExplainAnalyzeResult` contains
`RowCount`, `Profile`, `ExecutionPlanText` and `ExplainAnalyzeText`.
Use `RunWithProfile` when you also need the data from that execution.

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

Check each inclusive bound of a `BETWEEN` predicate independently. If your
source enforces only one bound, leave the other for Core. A right-side
source in a `LEFT JOIN` can also receive conditions from `ON`. Core retains
the join guard and evaluates post-join filters separately. Test unmatched
left rows and null keys when enabling these optimizations.

To diagnose repeated planning or incomplete reads, [trace compilation and
execution](execution-events.md) and correlate events by activity ID.

### Declare a guaranteed stream order

Set `SourcePlanResult.GuaranteedOrder` only when every execution of the plan
returns those keys in order across all chunks. The comparison must agree with
Core, including string comparisons and nulls first for ascending keys or last
for descending keys. Equal keys retain their encounter order. Core can stop
reading as soon as the requested rows arrive.

Leave the list empty for per-chunk sorting, unstable keys or sources that
may change order between runs. Keep reporting accepted and residual
`ORDER BY`, `SKIP` and `TAKE` operations separately. Recompile stored queries
when changing a provider's guarantees.

### Permit reuse of an independent source

Leave `SourcePlanResult.EnumerationReuseKey` unset for live, volatile or
side-effecting sources. Replayability alone still allows Core to open the
source on each invocation.

For an immutable snapshot, set the same `Replayability` on the planning
result and its execution plan to `Replayable` or `Materialized`. Supply a
nonempty reuse key only when reading every row at first demand and skipping
later calls preserves observable behavior, including warnings and failures.
Use the same key across aliases of a schema method only when they identify
equivalent data regardless of runtime settings. Core may then summarize
independent numeric comparisons or index a correlated nearest-row lookup
with a matching range predicate, ordering and `TAKE 1`. A new execution
opens the source again on demand.

### Enable incremental windows on uniquely ordered rows

Set `SourcePlanResult.GuaranteedOrderIsUnique` only if every complete key in
`GuaranteedOrder` identifies at most one row across all chunks. Include null
keys in that check. A unique suffix can establish uniqueness for the complete
key. It provides no such guarantee for a shorter prefix. Leave the flag false
for ties, uncertain ordering, or sources that must always be fully consumed.

For eligible windows Core can now return the first result before the next
chunk is read. Dispose resources even when enumeration stops early. Running
totals and histories start over for each execution and partition.

### Reuse validated execution plans

Providers can implement `ICompilationDependencyProvider` to skip planning on
repeated execution compilations. Return a `CompilationDependencyIdentity`
with a nonempty scope and a nonnegative revision. Instances with the same
provider type, scope and revision must agree on every schema, column, source
signature, callable binding, capability, order, replay guarantee, pushdown
decision and compilation setting. Keep the identity stable during compilation.
Advance it before changing a dependency. Never assign an old identity to a
different contract. Row data can change between calls.

Share only immutable source plans that remain valid for every instance with
that identity. Return null if a dependency cannot be versioned. Core then
validates each submission. Inspection, instrumentation, interpretation, and
sources with runtime settings still require the regular compilation path.
Each activation binds the current provider and logger and starts with its
own parameters, warning collector and reader state.

### Update window batch kernels

Rebuild plugins that implement window batches. The `FrameStarts` and
`FrameEnds` properties of `WindowBatchContext<TInput, TResult>` now return
`WindowFramePositions`. Read each endpoint by ordered row index. Positional
frames can calculate endpoints without storing two arrays. Indexing and
`Length` remain available. Replace span slicing or enumeration with indexed
access. An end before the start still represents an empty frame.

## Rebuild stored queries

Keep the original SQL, schema inputs, options and typed output contracts. Invalidate
old caches and regenerate ordinary artifacts in format 12 and typed artifacts in version 10.
This includes queries built with earlier local 18.0.0-alpha.1 binaries.
Rebuild both sets if you have format 11 or typed version 9 or earlier.
Generated code can call numeric summary helpers and positional window batch factories that older runtimes lack.
Replace generated assemblies and the execution-only host together. Test one
ordinary query and one typed query with the deployed runtime before switching
the active cache.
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
