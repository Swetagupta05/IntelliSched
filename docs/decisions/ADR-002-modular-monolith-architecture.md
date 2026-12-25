# ADR-002: Modular Monolith with Clean Architecture

## Status
Accepted

## Context
The backend handles authentication, job management, resource management, scheduling orchestration, execution lifecycle, analytics, and audit logging.

## Decision
Structure the .NET backend as a Modular Monolith following Clean Architecture:
- `IntelliSched.Domain`: Pure domain entities, state machines, value objects, domain exceptions, and repository/service interfaces. Zero external dependencies.
- `IntelliSched.Application`: Use-case services, DTOs, FluentValidation validators, and scheduling orchestration.
- `IntelliSched.Infrastructure`: EF Core (`IntelliSchedDbContext`), SQL Server repositories, ADO.NET concurrency/analytics repository, `CppSchedulingEngineClient`, JWT/password services.
- `IntelliSched.Api`: Thin HTTP controllers, middleware (exception handling, correlation ID), Swagger, health checks, rate limiting.

## Consequences
- Clear dependency inversion (`Api` -> `Application` -> `Domain` <- `Infrastructure`).
- Business invariants are unit-testable without a database or HTTP host.
