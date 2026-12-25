# Phase 3 Cross-Language Integration (`PHASE_3_CROSS_LANGUAGE_INTEGRATION.md`)

**Status**: **IMPLEMENTED & STATICALLY AUDITED — BLOCKED LOCALLY** (Requires compiled `intellisched_engine` binary and .NET 8 SDK).

## Contract & Safety Alignment
- `CppSchedulingEngineClient.cs` serializes `contractVersion: "1.0"`, `algorithm` (`FCFS`, `SJF`, `PRIORITY`, `ROUND_ROBIN`, `EDF`), `timeQuantum`, `jobs`, and `resources` matching `engine/src/json_codec.cpp`.
- Process safety: `UseShellExecute = false`, `CreateNoWindow = true`, bounded `stdout` reader (`MaxOutputBytes`), `TimeoutMs` cancellation with `process.Kill(entireProcessTree: true)`, and structured error mapping (`ENGINE_NOT_FOUND`, `ENGINE_TIMEOUT`, `ENGINE_MALFORMED_JSON`).
