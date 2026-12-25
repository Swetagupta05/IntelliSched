# Phase 2 Engineering Audit (`PHASE_2_ENGINEERING_AUDIT.md`)

**Baseline Commit**: `e9a78da` on `main` (83 files)

## Component Classification

| Component | Path | Status | Findings |
|---|---|---|---|
| C++20 Engine | `engine/src/scheduler.cpp` | **Broken (Logic Defects)** | 1) Non-RR algorithms with resources pass `INT64_MAX` to `push_ready`, allowing unarrived jobs to be selected prematurely. 2) Round Robin ignores resource `available_from`/`available_until`. |
| C++20 Dependency Graph | `engine/src/dependency_graph.cpp` | **Partially Broken** | `dependents_of()` reads `adj_` which is never populated in `add_dependency()`. |
| C++20 Data Structures | `engine/include/intellisched/binary_heap.hpp`, `queue.hpp` | **Implemented (Uncompiled locally)** | Code inspected; complexity & bounds checks valid. Needs GoogleTest execution in CI/local C++. |
| .NET API Security | `backend/src/IntelliSched.Api/Program.cs` | **Broken (Security Defect)** | Hardcoded JWT fallback key (`DEV_FALLBACK_KEY_...`) used in `AddJwtBearer` if `Jwt:Key` is unset. |
| .NET Scheduling | `backend/src/IntelliSched.Application/Services/ScheduleExecutionAuthAuditServices.cs` | **Broken (SQL Constraint Bug)** | `TimeQuantum` can be `0` for non-RR algorithms, violating SQL `CHECK (TimeQuantum > 0)`. |
| .NET ADO.NET Concurrency | `backend/src/IntelliSched.Infrastructure/Persistence/AdoNetOperationsService.cs` | **Partially Broken** | `PublishWithReservationsAsync` updates `Jobs.Status` without checking `Status IN (0, 4)`, risking duplicate execution records under concurrent publish. |
| SQL Schema & Views | `database/migrations/001_InitialSchema.sql`, `002_AnalyticsViewsAndProcs.sql` | **Implemented (Unverified against live SQL)** | Constraints, FKs, indexes, `ROWVERSION` present; requires SQL Server execution. |
| React Frontend | `frontend/src/App.jsx`, `frontend/src/api/client.js` | **Verified Working (Build + 3/3 Vitest) with Gaps** | Missing `401` auto-logout, request timeout, schedule item preview table, and Fail/Cancel execution controls. |
| CI/CD Workflow | `.github/workflows/ci.yml` | **Partially Implemented** | Does not run `IntelliSched.IntegrationTests` or SQL Server container tests. |
