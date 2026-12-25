# System Architecture (`ARCHITECTURE.md`)

## 1. Architectural Style
IntelliSched is a **Modular Monolith** with an **isolated C++20 Scheduling Engine** executed as a child process over a versioned JSON contract (`v1.0`).

## 2. Component Diagram

```mermaid
flowchart TB
    subgraph Client
        React["React 18 SPA"]
    end

    subgraph Backend ["ASP.NET Core 8 (.NET)"]
        Api["IntelliSched.Api (Controllers, Middleware, JWT, RateLimit)"]
        App["IntelliSched.Application (Services, FluentValidation, Strategies)"]
        Dom["IntelliSched.Domain (Entities, State Machines, Interfaces)"]
        Infra["IntelliSched.Infrastructure (EF Core, ADO.NET, Process Client)"]
    end

    subgraph Native ["C++20 Engine"]
        Cli["intellisched_engine"]
        Algo["FCFS | SJF | Priority | RR | EDF"]
        Dsa["BinaryHeap | RingQueue | DependencyGraph"]
    end

    subgraph Storage
        Sql[("SQL Server 2022")]
    end

    React -->|REST / JSON| Api
    Api --> App
    App --> Dom
    App --> Infra
    Infra -->|EF Core + ADO.NET| Sql
    Infra -->|stdin/stdout JSON| Cli
    Cli --> Algo --> Dsa
```

## 3. Job Lifecycle State Machine

```mermaid
stateDiagram-v2
    [*] --> Pending
    Pending --> Scheduled: Publish Schedule
    Scheduled --> Running: Start Execution
    Running --> Completed: Mark Succeeded (with Execution Record)
    Running --> Failed: Mark Failed
    Failed --> Pending: Requeue for Retry (Transient & <= MaxRetries)
    Pending --> Cancelled: Cancel
    Scheduled --> Cancelled: Cancel
    Running --> Cancelled: Cancel
```

## 4. C++ / .NET Integration Sequence

```mermaid
sequenceDiagram
    participant U as Operator
    participant API as SchedulesController
    participant Svc as ScheduleService
    participant Client as CppSchedulingEngineClient
    participant Cpp as intellisched_engine
    participant DB as SQL Server

    U->>API: POST /api/v1/schedules/generate
    API->>Svc: GenerateAsync(request)
    Svc->>DB: Load Pending Jobs & Available Resources (EF Core)
    Svc->>Client: ExecuteAsync(EngineScheduleRequest)
    Client->>Cpp: Spawn process + write JSON to stdin
    Cpp-->>Client: JSON schedule + metrics on stdout
    Client-->>Svc: EngineScheduleResponse
    Svc->>DB: Save Draft/Validated Schedule + ScheduleRun
    Svc-->>API: ScheduleDto
    API-->>U: 200 OK
```
