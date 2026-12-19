# Abstractions extraction reference measurements

Compare the pre-extraction tree at `36f1296dd` with `159cfd33a`. Both runs
used the same Windows machine, .NET 10.0.16, SDK 10.0.405 and Local Short job.
This limited reference covers three B01_Scan cases. The initial wider run was
stopped after 14 completed cases. Only the three matching measurements were
retained for comparison. Each candidate run passed Verify.

| Case | Before | After | Time change | Allocated bytes per operation |
| --- | ---: | ---: | ---: | --- |
| Cold compilation, ContractFixture | 1,791.88 ms | 2,222.38 ms | +24.0% | unavailable |
| Table, Small | 23.292 µs | 23.742 µs | +1.9% | 68,337 both |
| Typed, Small | 20.303 µs | 20.540 µs | +1.2% | 51,576 both |

The three-sample cold means have overlapping 99.9% intervals of 1.33–2.26 s
and 1.85–2.60 s. The separate five-process probe also showed slower preparation
in the later session (2,092 to 2,299 ms for the compiling host and 81 to 96 ms
for the isolated host). To check for drift, run the two saved probe builds in
alternating order on the same machine. The medians of five fresh processes per
build and host were as follows.

| Host and metric | Before | After |
| --- | ---: | ---: |
| Compiling host preparation | 2,255.74 ms | 2,258.47 ms |
| Compiling host warm run | 108.18 µs | 110.78 µs |
| Isolated preparation | 97.55 ms | 97.19 ms |
| Isolated first run | 12.02 ms | 11.94 ms |
| Isolated warm run | 108.59 µs | 109.52 µs |
| Isolated allocated bytes per run | 60,293 | 60,293 |

The probe uses a different workload from the cold benchmark. The paired results
suggest session drift and leave the exact cold-case difference unresolved.
The measured isolated payload fell from 2,423,897 to 1,885,911 bytes (22.2%).
These measurements establish a packaging benefit and do not establish an engine-wide speedup.

Local evidence lives under `.artifacts/absbase`, `.artifacts/absc1` through
`.artifacts/absc3` and `.artifacts/abstractions-extraction/w12`. The latter
contains verification results and paired process JSON. The probe logs in w01
and w12 locate the two sets of binaries and first-pass measurements.
