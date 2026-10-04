# Activity-permission scale acceptance

This harness measures the corrected transport profile at 20, 100 and 250 above-ground floors. It is a new workload, not a rerun of the historical four-shaft before/after comparison. Historical `advanced-transport-performance-*` artifacts remain unchanged.

The fixture retains the earlier 25-business mix and 96 scheduled office workers, but uses four offices per row over three upper floors. That leaves room for four public-car shafts and two separate duty-car shafts. Both the public and housekeeping/maintenance networks require a physical transfer at the middle floor. Public banks have sixteen seats per car and duty banks have four; these are workload parameters, not reference-game claims. Every room, floor, bank and car is paid from sandbox funds; business prices, staffing, demand and patience use the current rules without overrides.

Acceptance requires observed public and duty riders in permitted banks, actual completed work in the upper tower, an exact immediate restore, and an exact continued hour at both the day boundary and a checkpoint containing a duty rider. No migration admission is allowed in this new session. Permission observations and population/queue peaks are sampled once per logical minute; shorter bursts may be missed. The focused transport tests establish the full access matrix independently.

The measurement target, declared before running, is a simulation-step p95 below 16.67 ms on this development machine. The report records whether it was met without turning machine speed into a brittle test failure. A run lasts 86,400 logical seconds per height, followed by continuation checks. Step timings cover `GameSession.Step` only; wall time and cumulative allocations also include sampled inspections and two checkpoint serializations. Renderer, audio, frame time and graphical FPS are excluded. One run per height does not establish a statistical performance regression threshold.

Use the actual verified core assembly and record its build configuration and SHA256 in the result. After the final Release test suites have built the core, this command compiles only the independent harness and does not rebuild shared game/core files:

```powershell
dotnet run --project tools/VerticalDistrict.TransportReferenceBenchmarks -c Release -p:CoreAssembly=C:/Users/alexa/Documents/the-tower/src/VerticalDistrict.Core/bin/Release/net8.0/VerticalDistrict.Core.dll -- artifacts/transport-reference-performance.json Data
```

Run measurements after other builds and measured workloads finish. The JSON records the actual environment, full transport profile, per-height timings, process/managed memory, cumulative thread allocations, sampled queues/riders, timed-boundary counters, serialization/validation times, and both continuation comparisons. Completed service totals are retained history, not an unbounded lifetime counter. Results must be reported with their actual core configuration; a Release harness using a Debug core is not a Release-game benchmark.
