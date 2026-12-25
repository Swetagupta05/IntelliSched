# Phase 3 SQL Server Verification (`PHASE_3_SQL_VERIFICATION.md`)

**Status**: **IMPLEMENTED & STATICALLY AUDITED — BLOCKED LOCALLY** (SQL Server and `sqlcmd` are not installed on this Windows host).

## Scripts & Execution Order
1. `database/migrations/001_InitialSchema.sql` — 13 normalized tables with PKs, FKs, `CHECK` constraints, `UNIQUE` constraints, filtered indexes, and `ROWVERSION` tokens.
2. `database/scripts/002_AnalyticsViewsAndProcs.sql` — `dbo.vw_AlgorithmPerformanceSummary` using CTE (`RankedRuns`) and `DENSE_RANK() OVER (...)`.
3. `database/scripts/003_SeedData.sql` — Seeds `Admin`, `Operator`, and `Viewer` roles.

## CI Verification
`.github/workflows/ci.yml` (`dotnet-backend` job) spins up `mcr.microsoft.com/mssql/server:2022-latest` and executes all three SQL scripts in order via `sqlcmd`.
