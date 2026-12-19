# Provider compatibility for the 18.0.0-alpha.1 split

Compare the Release DLLs in the candidate packages with the net10.0 DLLs from
17.0.25, 17.1.0 and the pre-split alpha tree at `36f1296dd`. Use Microsoft
ApiCompat 11.0.101 with the baseline on the left and candidate on the right.
The counts below are CP diagnostics, which can include several members per type.

| Assembly | 17.0.25 | 17.1.0 | Pre-split alpha |
| --- | ---: | ---: | ---: |
| Plugins | 0 | 0 | 0 |
| Schema | 29 | 29 | 29 |
| Parser | 349 | 350 | 351 |
| Evaluator | 405 | 409 | 211 |
| Converter | 88 | 88 | 23 |
| Formatter | 1 | 1 | 1 |
| Benchmarks.Scenarios | 0 | 0 | 0 |
| Runtime | absent | absent | 34 |

Against the pre-split alpha, differences involve moved spans, diagnostics,
script parameter types and the SQL null type. The older lines also predate
the Runtime extraction. Abstractions has no predecessor as a standalone package.

All 29 Schema differences involve TextSpan, Diagnostic, DiagnosticCode,
DiagnosticInputLocation, IDiagnosticException, RuntimeInputFailureReason or
SourceText. A probe that reads DataSourceException.Code returned MQ7020 when
built and run against each of 17.1.0 and the candidate. Running the 17.1.0
probe DLL in the candidate application directory with the candidate dependency
manifest failed with MissingMethodException for get_Code. Rebuild consumers
that use these signatures even when source code still compiles unchanged.

The [provider check](../../scripts/compatibility/Test-IntervalProvider.ps1)
verified SHA-256 identities and 15 queries each for the rebuilt provider,
pre-split alpha and published 17.0.25 and 17.1.0 scenario DLLs. A Core-owned
legacy fixture built against 17.1.0 passed 21 checks. These paths demonstrate
compatible interval operations and provider negotiation. They do not exercise
all public diagnostics. Retain the API logs, provider hashes and mixed-binary
probe under `.artifacts/abstractions-extraction/w11` for local verification.
