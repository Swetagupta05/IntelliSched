# Testing & Benchmark Report (`TESTING_REPORT.md`)

## 1. Automated Test Suites

| Layer | Framework | Location | Verification Status in Current Environment |
|---|---|---|---|
| C++20 Engine & DSA | GoogleTest | `engine/tests/` | Implemented; **Blocked locally** (CMake / C++20 compiler not installed) |
| C# Domain & Application | xUnit | `backend/tests/IntelliSched.UnitTests/` | Implemented; **Blocked locally** (.NET 8 SDK not installed) |
| C# Integration | xUnit | `backend/tests/IntelliSched.IntegrationTests/` | Implemented; **Blocked locally** (.NET 8 SDK / SQL Server not installed) |
| React Frontend | Vitest + RTL | `frontend/src/App.test.jsx` | **Passed locally** (3/3 tests passed; `vite build` succeeded) |

## 2. Benchmark Harness (`engine/benchmarks/scheduler_benchmark.cpp`)
A deterministic 1,000-job workload generator (`std::mt19937` seed `42`, 5 repetitions per algorithm) is implemented in `engine/benchmarks/scheduler_benchmark.cpp`. No benchmark numbers are fabricated here; run the compiled `intellisched_benchmarks` binary on target hardware to collect actual timings.
