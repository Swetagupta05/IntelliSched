# IntelliSched — Implementation & Build Log

## Environment Assessment (2026-12-25)

| Component | Status | Observed Version / Detail |
|---|---|---|
| Operating System | Available | Windows 11 (Build 26100), PowerShell 5.1 |
| Git | Available | `git version 2.51.0.windows.1` |
| Node.js | Available | `v24.13.0` |
| npm | Available | `11.6.2` |
| C++ Compiler (`g++`, `clang++`, `cl`) | **Blocked / Not Installed** | Not found on `PATH` or standard Visual Studio / MSYS2 / MinGW paths |
| CMake | **Blocked / Not Installed** | Not found on `PATH` or `C:\Program Files\CMake` |
| .NET SDK (`dotnet`) | **Blocked / Not Installed** | Not found on `PATH` or `C:\Program Files\dotnet` |
| Microsoft SQL Server (`sqlcmd`) | **Blocked / Not Installed** | Not found on `PATH` or `C:\Program Files\Microsoft SQL Server` |
| Docker | **Blocked / Not Installed** | Not found on `PATH` |

### Blocker Impact & Mitigation
- **C++20 Engine (`engine/`)**: Full source code, CMakeLists.txt, GoogleTest suite, and benchmarks are implemented cleanly; compilation and CTest execution require CMake + a C++20 compiler (MSVC / GCC / Clang) or Docker.
- **ASP.NET Core Backend (`backend/`)**: Full Domain, Application, Infrastructure (EF Core + ADO.NET), API, and xUnit test projects are implemented cleanly; `dotnet build` and `dotnet test` require .NET 8 SDK.
- **SQL Server (`database/`)**: Full DDL migrations, views, stored procedures, and seed scripts are authored; live DB execution requires SQL Server 2022+ (or Docker container).
- **React Frontend (`frontend/`)**: Node.js v24.13.0 and npm 11.6.2 **are installed**, enabling live `npm install`, `npm run build`, and `npm test` (Vitest) verification in this environment.

---

## Milestone Log

### Stage 0 — Repository & Environment Foundation
- Inspected local toolchain and workspace (empty directory).
- Initialized Git repository on `main`, created `.gitignore`, `.env.example`, `docker-compose.yml`, `CONTRIBUTING.md`, `README.md`, and foundational `docs/`.

### Stage 1 & 2 — C++20 Scheduling Engine & Data Structures
- Implemented `BinaryHeap<T, Compare>`, `RingQueue<T>`, `DependencyGraph` (Kahn's algorithm), `Scheduler` (`FCFS`, `SJF`, `PRIORITY`, `ROUND_ROBIN`, `EDF`), `JsonCodec`, `main.cpp`, GoogleTest suite (`engine/tests/`), and benchmark runner (`engine/benchmarks/`).
- Local build/test blocked: CMake and C++20 compiler not installed in local environment.

### Stage 3, 4, 5 — .NET 8 Backend & SQL Server
- Implemented `IntelliSched.Domain`, `IntelliSched.Application`, `IntelliSched.Infrastructure` (EF Core + LINQ + ADO.NET `AdoNetOperationsService` + `CppSchedulingEngineClient` + PBKDF2/JWT), `IntelliSched.Api`, `IntelliSched.UnitTests`, `IntelliSched.IntegrationTests`, and SQL Server DDL/views/seed scripts (`database/`).
- Local build/test blocked: .NET 8 SDK and SQL Server not installed in local environment.

### Stage 6 & 7 — React Frontend, Verification & Documentation
- Implemented React 18 + Vite + Tailwind CSS operational dashboard (`frontend/`) and Vitest suite (`frontend/src/App.test.jsx`).
- Executed `npm install` (234 packages), `npm test` (3/3 tests passed), and `npm run build` (production bundle `dist/` built cleanly).
- Completed architecture, database, algorithm, security, API, OOP, and deployment documentation.

### Phase 2 — Verification, Defect Fixes & Hardening (2026-12-25)
- **Defects Discovered & Fixed**:
  1. `engine/src/scheduler.cpp`: Fixed non-RR algorithms with resources passing `INT64_MAX` to `push_ready` (could select unarrived jobs prematurely); fixed Round Robin resource availability window checks (`available_from`/`available_until`).
  2. `engine/src/dependency_graph.cpp`: Populated `adj_` in `add_dependency()` so `dependents_of()` returns accurate dependents.
  3. `backend/src/IntelliSched.Api/Program.cs`: Removed hardcoded JWT fallback signing key; API now fails fast if `Jwt:Key` (< 32 chars) is missing.
  4. `backend/src/IntelliSched.Application/Services/ScheduleExecutionAuthAuditServices.cs`: Normalized `TimeQuantum` >= 1 for non-RR algorithms to satisfy SQL `CHECK (TimeQuantum > 0)`.
  5. `backend/src/IntelliSched.Infrastructure/Persistence/AdoNetOperationsService.cs`: Added `AND Status IN (0, 4)` guard in `PublishWithReservationsAsync` to prevent concurrent double-scheduling of jobs.
  6. `frontend/src/api/client.js` & `frontend/src/App.jsx`: Added 15s `AbortController` timeout, automatic `401` session expiration handling, inline Schedule Items preview table, and Fail/Cancel execution controls.
  7. `.github/workflows/ci.yml`: Added benchmark execution, `IntelliSched.IntegrationTests`, and npm caching.
- **Verification Level**:
  - Frontend: **UNIT TESTED & BUILT** (`npm test` 5/5 passed, `npm run build` succeeded).
  - C++20 Engine, .NET 8 Backend, SQL Server: **IMPLEMENTED & STATICALLY AUDITED** (local compilation/execution blocked by missing CMake/C++, .NET 8 SDK, SQL Server, Docker).

### Phase 3 — Build Infrastructure, Verification Expansion & Release Prep (2026-12-25)
- Verified environment (`git 2.51.0`, `node v24.13.0`, `npm 11.6.2`; `cmake`, `g++`/`clang++`/`cl`, `dotnet`, `sqlcmd`, `docker`, and `wsl` distro are not installed).
- Expanded `engine/benchmarks/scheduler_benchmark.cpp` to benchmark `{100, 1000, 10000}` jobs across all 5 algorithms (5 repetitions each).
- Added SQL Server 2022 service container & schema/seed verification steps to `.github/workflows/ci.yml`.
- Expanded `frontend/src/App.test.jsx` to 7 passing Vitest tests (`npm test` 7/7 passed, `npm run build` succeeded in 13.15s).
- Authored `PHASE_3_SOURCE_AUDIT.md`, `PHASE_3_ENVIRONMENT.md`, `PHASE_3_CPP_VERIFICATION.md`, `PHASE_3_DOTNET_VERIFICATION.md`, `PHASE_3_SQL_VERIFICATION.md`, `PHASE_3_CROSS_LANGUAGE_INTEGRATION.md`, `PHASE_3_END_TO_END_TESTING.md`, and `PHASE_3_BENCHMARK_REPORT.md`.

### Phase 4 — CI/CD Audit, Cross-Language Integration Tests & Release Prep (2026-12-25)
- Audited `.github/workflows/ci.yml`: replaced fragile `docker ps -qf` lookup with `localhost,1433` `sqlcmd` container invocation + `set -e`; wired `cpp-engine` binary artifact upload/download into `dotnet-backend` (`needs: [cpp-engine]`).
- Added `backend/tests/IntelliSched.IntegrationTests/CrossLanguageAndSqlIntegrationTests.cs` for real C++ binary execution (all 5 algorithms, empty input, cycle error) and real SQL Server EF Core + ADO.NET verification.
- Authored `docs/PHASE_4_CI_VERIFICATION.md`.
- GitHub push/CI trigger blocked: no `git remote` configured and no stored GitHub credentials (`gh` not installed).

