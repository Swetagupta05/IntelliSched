using IntelliSched.Domain.Enums;

namespace IntelliSched.Application.DTOs;

public sealed record AuthResponse(string Token, string Username, string Role, DateTime ExpiresAtUtc);
public sealed record LoginRequest(string Username, string Password);
public sealed record RegisterRequest(string Username, string Email, string Password, string? Role = "Operator");

public sealed record CreateJobRequest(
    string Name,
    string? Description,
    long ArrivalTime,
    long BurstDuration,
    int Priority,
    long Deadline,
    bool Preemptible,
    int MaxRetries,
    IReadOnlyList<string>? RequiredCapabilities,
    IReadOnlyList<Guid>? DependencyIds);

public sealed record UpdateJobRequest(
    string Name,
    string? Description,
    long ArrivalTime,
    long BurstDuration,
    int Priority,
    long Deadline,
    bool Preemptible,
    int MaxRetries,
    IReadOnlyList<string>? RequiredCapabilities);

public sealed record JobDto(
    Guid Id,
    string Name,
    string? Description,
    long ArrivalTime,
    long BurstDuration,
    int Priority,
    long Deadline,
    bool Preemptible,
    int MaxRetries,
    JobStatus Status,
    IReadOnlyList<string> RequiredCapabilities,
    IReadOnlyList<Guid> DependencyIds,
    DateTime CreatedAtUtc);

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int TotalCount, int Page, int PageSize);

public sealed record CreateResourceRequest(
    string Name,
    string? Description,
    long AvailableFrom,
    long AvailableUntil,
    IReadOnlyList<string>? Capabilities);

public sealed record ResourceDto(
    Guid Id,
    string Name,
    string? Description,
    long AvailableFrom,
    long AvailableUntil,
    ResourceStatus Status,
    IReadOnlyList<string> Capabilities);

public sealed record GenerateScheduleRequest(
    string Name,
    SchedulingAlgorithm Algorithm,
    int TimeQuantum,
    IReadOnlyList<Guid>? JobIds);

public sealed record ScheduleItemDto(
    Guid Id,
    Guid JobId,
    Guid? ResourceId,
    long StartTime,
    long EndTime,
    long WaitingTime,
    long TurnaroundTime,
    long ResponseTime,
    bool DeadlineMissed);

public sealed record ScheduleDto(
    Guid Id,
    string Name,
    SchedulingAlgorithm Algorithm,
    int TimeQuantum,
    ScheduleStatus Status,
    double AverageWaitingTime,
    double AverageTurnaroundTime,
    double AverageResponseTime,
    long Makespan,
    double Throughput,
    int DeadlineMisses,
    double CpuUtilization,
    DateTime CreatedAtUtc,
    DateTime? PublishedAtUtc,
    IReadOnlyList<ScheduleItemDto> Items);

public sealed record ExecutionDto(
    Guid Id,
    Guid JobId,
    Guid ScheduleId,
    Guid? ResourceId,
    ExecutionStatus Status,
    int AttemptCount,
    DateTime? StartedAtUtc,
    DateTime? CompletedAtUtc,
    FailureClassification LastFailureClassification,
    string? LastErrorMessage);

public sealed record FailExecutionRequest(FailureClassification Classification, string ErrorMessage);
