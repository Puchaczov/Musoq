# Tracing compiled queries

Enable the `Musoq-Execution` EventSource at Informational level in an EventListener
or EventPipe session before compiling and opening results. For dotnet-trace, use the
provider specification `Musoq-Execution:0xFFFFFFFFFFFFFFFF:5`. The source is opt-in. It
does not enable query profiling. For operator counters, compile with full
instrumentation and enumerate the rows returned by `RunWithProfile`.

## Reading version 1

Pair Start and Stop events by process, event family and header activity ID.
The same GUID appears in the first payload field. Do not pair by thread or by
proximity. Readers can overlap and change threads.

| Events | Meaning |
| --- | --- |
| 1–2 Compile | Compilation attempt. The stop includes the outcome and final cache decision. A canonical hit can follow an exact cache miss. An artifact load can be rejected. |
| 3–4 Execute | One read, starting at the first move or consumer invocation. The start links to a compilation ID. An empty compilation ID means the association is unavailable. The stop counts rows delivered. |
| 5–6 Phase | One measured compilation phase, with its own ID, compilation ID and phase name. Phases can nest. |
| 7 FirstRow | First row available in this execution. Empty executions omit this event. |
| 8 OperatorSummary | A profiled operator's plan ID, category and actual counters. Use the plan for the same compilation to interpret the ID. Hash insertion outputs and probe inputs are separate counts. |
| 9 SourceSummary | Zero-based source position in the profile, rows read, rows produced and the optional provider metric `fieldsDecoded`. |

A stop with `incomplete` indicates early disposal or a consumer that stopped.
Exceptions and observed cancellation produce `failed` and `canceled` respectively.
An unopened result has no read interval. Dispose readers even when stopping early.
Treat an interval with a missing endpoint as incomplete, including at the edges of a capture.

A count of -1 indicates unavailable data. The source recorder tracks positive
production increments only, so no increments leave that count unknown. A partial profile describes the work observed
before termination. Providers can report the aggregate count through their existing
diagnostics sink. The marker payloads exclude SQL, result values, input names, raw
exception text and arbitrary provider metric names. Other providers in the same trace
can include sensitive data.

A process sample inside the interval establishes temporal overlap. A thread-time sample
does not establish CPU use or exclusive ownership by a query. Use separate host
instrumentation for request handling, artifact fallback decisions and serialization.
