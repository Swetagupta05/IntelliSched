# Database Design (`DATABASE_DESIGN.md`)

## Entity-Relationship Diagram

```mermaid
erDiagram
    Roles ||--o{ Users : "assigned to"
    Users ||--o{ Jobs : "creates"
    Users ||--o{ Schedules : "creates / publishes"
    Jobs ||--o{ JobDependencies : "depends on"
    Jobs ||--o{ ScheduleItems : "scheduled in"
    Jobs ||--o{ JobExecutions : "executed via"
    Resources ||--o{ ResourceCapabilities : "has"
    Resources ||--o{ ResourceReservations : "reserved by"
    Schedules ||--o{ ScheduleItems : "contains"
    Schedules ||--o{ ScheduleRuns : "logged by"
    Schedules ||--o{ ResourceReservations : "locks"
    JobExecutions ||--o{ ExecutionAttempts : "tracks"
```

## Persistence Strategy: EF Core vs ADO.NET
- **EF Core + LINQ**: Used for `Jobs`, `Resources`, `Schedules`, `Users`, `AuditEvents` CRUD, search/filtering/sorting/pagination, and optimistic concurrency via `ROWVERSION`.
- **ADO.NET (`AdoNetOperationsService`)**:
  - `PublishWithReservationsAsync`: Uses `SqlTransaction(IsolationLevel.Serializable)` with `WITH (UPDLOCK, HOLDLOCK)` range checks on `dbo.ResourceReservations` to prevent two concurrent users from double-booking the same resource window, combined with `ROWVERSION` optimistic concurrency on `dbo.Schedules`.
  - `GetSystemAnalyticsAsync`: Executes multi-table joins, CTEs (`WITH SuccessfulRuns AS (...)`), and window functions (`AVG(CpuUtilization) OVER ()`) directly via `SqlCommand` and `SqlDataReader`.
