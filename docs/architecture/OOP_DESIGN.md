# Object-Oriented & SOLID Design (`OOP_DESIGN.md`)

## 1. Encapsulation & Domain Invariants
- `Job`, `Resource`, `Schedule`, and `JobExecution` expose private setters and enforce state transitions via domain methods (`MarkScheduled()`, `MarkRunning()`, `MarkCompleted(hasExecutionRecord)`, `Publish(userId)`).
- Invalid transitions throw `InvalidStateTransitionException` (e.g., completing a `Job` without an execution record).

## 2. Polymorphism & Strategy Pattern
- `ISchedulingStrategy` defines `GenerateAsync(jobs, resources, timeQuantum, ct)`.
- `CppEngineSchedulingStrategy` implements `ISchedulingStrategy` by mapping domain entities to the versioned JSON contract (`EngineScheduleRequest`) and delegating to `ISchedulingEngineClient`.

## 3. Dependency Inversion & Interface Segregation
- `IntelliSched.Domain` defines repository and service interfaces (`IJobRepository`, `IResourceRepository`, `IScheduleRepository`, `IConcurrencySafeSchedulePublisher`, `IAnalyticsQueryService`, `ISchedulingEngineClient`).
- `IntelliSched.Application` depends solely on `IntelliSched.Domain`.
- `IntelliSched.Infrastructure` implements those interfaces using EF Core, ADO.NET, and `System.Diagnostics.Process`.
