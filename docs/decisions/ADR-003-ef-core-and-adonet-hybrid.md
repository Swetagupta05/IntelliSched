# ADR-003: Hybrid EF Core and ADO.NET Persistence Strategy

## Status
Accepted

## Context
Standard CRUD and domain graph persistence benefit from EF Core's change tracking, migrations, and LINQ. However, high-concurrency schedule publication (preventing overlapping resource reservations) and complex analytical aggregations (window functions, CTEs) benefit from explicit SQL control.

## Decision
- Use **Entity Framework Core** + **LINQ** for standard entity CRUD, migrations, filtering, pagination, and optimistic concurrency (`rowversion`).
- Use **ADO.NET** (`SqlConnection`, `SqlCommand`, `SqlDataReader`, `SqlTransaction` with `IsolationLevel.Serializable`) for:
  1. Concurrency-safe schedule publication & reservation conflict verification.
  2. Multi-table analytical queries using SQL Server CTEs and window functions (`RANK()`, `AVG() OVER()`).

## Consequences
- Demonstrates mastery of both ORM productivity and low-level ADO.NET transaction/query control without duplicating standard CRUD logic.
