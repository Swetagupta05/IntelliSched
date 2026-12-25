# IntelliSched — Intelligent Job Scheduling & Resource Allocation System

IntelliSched is a production-structured job scheduling and resource allocation platform combining a **Modern C++20** scheduling engine, an **ASP.NET Core 8** modular monolith backend, **Microsoft SQL Server** persistence (EF Core + LINQ + ADO.NET), and a **React + Vite + Tailwind CSS** operational dashboard.

## Architecture Overview

```mermaid
flowchart LR
    UI["React + Vite + Tailwind UI"] -->|HTTP / JSON + JWT| API["ASP.NET Core Web API"]
    API --> App["Application Services & Validators"]
    App --> Domain["Domain Entities & Invariants"]
    App -->|EF Core & LINQ| DB[("Microsoft SQL Server")]
    App -->|ADO.NET Serializable Tx| DB
    App -->|Process stdin/stdout JSON v1.0| Engine["C++20 Scheduling Engine"]
```

## Repository Structure

- `engine/` — C++20 scheduling engine (`FCFS`, `SJF`, `PRIORITY`, `ROUND_ROBIN`, `EDF`), custom `BinaryHeap`, `RingQueue`, `DependencyGraph` (Kahn's algorithm), GoogleTest suite, and benchmark harness.
- `backend/` — .NET 8 Clean Architecture solution (`Domain`, `Application`, `Infrastructure`, `Api`, `UnitTests`, `IntegrationTests`).
- `database/` — SQL Server DDL (`001_InitialSchema.sql`), analytical views (`002_AnalyticsViewsAndProcs.sql`), and seed scripts (`003_SeedData.sql`).
- `frontend/` — React 18 + Vite + Tailwind CSS dashboard + Vitest tests.
- `docs/` — Architecture, System Design, Database ER, API Contract, Engine Contract, Algorithm Analysis, Security Review, and ADRs.

## Quick Start

### 1. C++20 Scheduling Engine
```bash
cmake -S engine -B engine/build -DCMAKE_BUILD_TYPE=Release
cmake --build engine/build -j
ctest --test-dir engine/build --output-on-failure
```

### 2. SQL Server & .NET Backend
Copy `.env.example` to `.env` (or configure `ConnectionStrings__DefaultConnection` and `Jwt__Key`), apply `database/migrations/001_InitialSchema.sql` and `database/scripts/003_SeedData.sql`, then run:
```bash
dotnet test backend/IntelliSched.sln
dotnet run --project backend/src/IntelliSched.Api/IntelliSched.Api.csproj
```

### 3. React Frontend
```bash
cd frontend
npm install
npm test
npm run dev
```

### 4. Docker Compose (Full Stack)
```bash
docker compose up --build
```
