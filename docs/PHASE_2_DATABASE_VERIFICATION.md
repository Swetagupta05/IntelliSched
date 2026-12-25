# Phase 2 Database Verification (`PHASE_2_DATABASE_VERIFICATION.md`)

**Status**: **Blocked locally** (Microsoft SQL Server and `sqlcmd` are not installed in the current environment).

## Static & Concurrency Audit Findings
1. **Schema (`database/migrations/001_InitialSchema.sql`)**:
   - All 13 tables define primary keys, foreign keys, `CHECK` constraints (`BurstDuration > 0`, `ArrivalTime >= 0`, `TimeQuantum > 0`), `UNIQUE` constraints, filtered indexes, and `ROWVERSION` concurrency tokens.
2. **Defect Fixed in Application/ADO.NET Layer**:
   - `ScheduleService.GenerateAsync` now normalizes `effectiveQuantum` (`Math.Max(1, req.TimeQuantum)`) for non-Round-Robin algorithms so `CHECK (TimeQuantum > 0)` is never violated.
   - `AdoNetOperationsService.PublishWithReservationsAsync` now enforces `WHERE Id = @JobId AND Status IN (0, 4)` inside `IsolationLevel.Serializable` + `UPDLOCK, HOLDLOCK`, preventing concurrent schedule publication from overwriting an already scheduled/running job.

## Required Live Verification Commands (Target SQL Server 2022)
```powershell
sqlcmd -S localhost,1433 -U sa -P $env:SQLSERVER_SA_PASSWORD -C -i database/migrations/001_InitialSchema.sql
sqlcmd -S localhost,1433 -U sa -P $env:SQLSERVER_SA_PASSWORD -C -i database/scripts/002_AnalyticsViewsAndProcs.sql
sqlcmd -S localhost,1433 -U sa -P $env:SQLSERVER_SA_PASSWORD -C -i database/scripts/003_SeedData.sql
```
