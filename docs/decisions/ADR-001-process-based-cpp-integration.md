# ADR-001: Process-Based C++20 Scheduling Engine Integration

## Status
Accepted

## Context
IntelliSched requires high-performance scheduling algorithms (FCFS, SJF, Priority, Round Robin, EDF) and custom data structures implemented in Modern C++20, while the web API and persistence layer are built in ASP.NET Core / C#.

## Decision
Integrate the C++20 engine as an independent executable (`intellisched_engine`) invoked by the .NET backend via `System.Diagnostics.Process` using a versioned JSON contract (`v1.0`) over `stdin`/`stdout`.

## Alternatives Considered
1. **P/Invoke (C++/CLI or native shared library)**: Couples native memory lifecycle to the .NET CLR process; a native segfault crashes the entire web server.
2. **gRPC / Separate Daemon**: Adds network serialization, service discovery, and port management overhead for a single-host modular monolith.
3. **Rewriting algorithms in C#**: Violates the requirement to execute genuine C++20 scheduling logic.

## Consequences
- **Pros**: Process isolation (engine crash cannot bring down the API), strict timeout and output-size enforcement, zero native ABI coupling, independently testable CLI and GoogleTest suite.
- **Cons**: Per-invocation process spawn overhead (~5–15ms), mitigated by batching all jobs in a single scheduling run.
- **Security**: Arguments are never concatenated into a shell command; `UseShellExecute = false`, `CreateNoWindow = true`, and input/output streams are bounded.
