using IntelliSched.Domain.Entities;
using IntelliSched.Domain.Enums;

namespace IntelliSched.Domain.Interfaces;

public sealed record EngineScheduleRequest(
    SchedulingAlgorithm Algorithm,
    int TimeQuantum,
    IReadOnlyList<EngineJobInput> Jobs,
    IReadOnlyList<EngineResourceInput> Resources);

public sealed record EngineJobInput(
    string Id,
    string Name,
    long ArrivalTime,
    long BurstDuration,
    int Priority,
    long Deadline,
    bool Preemptible,
    IReadOnlyList<string> RequiredCapabilities,
    IReadOnlyList<string> Dependencies);

public sealed record EngineResourceInput(
    string Id,
    string Name,
    IReadOnlyList<string> Capabilities,
    long AvailableFrom,
    long AvailableUntil);

public sealed record EngineScheduleItemOutput(
    string JobId,
    string ResourceId,
    long StartTime,
    long EndTime,
    long WaitingTime,
    long TurnaroundTime,
    long ResponseTime,
    bool DeadlineMissed);

public sealed record EngineMetricsOutput(
    int TotalJobs,
    int CompletedJobs,
    double AverageWaitingTime,
    double AverageTurnaroundTime,
    double AverageResponseTime,
    long Makespan,
    double Throughput,
    int DeadlineMisses,
    double CpuUtilization);

public sealed record EngineScheduleResponse(
    string ContractVersion,
    string Status,
    string Algorithm,
    IReadOnlyList<EngineScheduleItemOutput> Schedule,
    EngineMetricsOutput Metrics,
    IReadOnlyList<string> Warnings,
    long DurationMs);

public interface ISchedulingEngineClient
{
    Task<EngineScheduleResponse> ExecuteAsync(EngineScheduleRequest request, CancellationToken cancellationToken = default);
}

public interface ISchedulingStrategy
{
    SchedulingAlgorithm Algorithm { get; }
    Task<EngineScheduleResponse> GenerateAsync(
        IReadOnlyList<Job> jobs,
        IReadOnlyList<Resource> resources,
        int timeQuantum,
        CancellationToken cancellationToken = default);
}

public interface IJobRepository
{
    Task<Job?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Job>> GetByIdsAsync(IEnumerable<Guid> ids, CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<Job> Items, int TotalCount)> SearchAsync(
        string? search,
        JobStatus? status,
        int page,
        int pageSize,
        string? sortBy,
        bool descending,
        CancellationToken cancellationToken = default);
    Task AddAsync(Job job, CancellationToken cancellationToken = default);
    void Update(Job job);
}

public interface IResourceRepository
{
    Task<Resource?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Resource>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Resource>> GetAvailableAsync(CancellationToken cancellationToken = default);
    Task AddAsync(Resource resource, CancellationToken cancellationToken = default);
    void Update(Resource resource);
}

public interface IScheduleRepository
{
    Task<Schedule?> GetByIdWithItemsAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Schedule>> GetHistoryAsync(int limit = 50, CancellationToken cancellationToken = default);
    Task AddAsync(Schedule schedule, CancellationToken cancellationToken = default);
    Task AddRunAsync(ScheduleRun run, CancellationToken cancellationToken = default);
    void Update(Schedule schedule);
}

public interface IExecutionRepository
{
    Task<JobExecution?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<JobExecution>> GetAllAsync(int limit = 100, CancellationToken cancellationToken = default);
    Task AddAsync(JobExecution execution, CancellationToken cancellationToken = default);
    void Update(JobExecution execution);
}

public interface IUserRepository
{
    Task<User?> GetByUsernameAsync(string username, CancellationToken cancellationToken = default);
    Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<bool> ExistsByUsernameOrEmailAsync(string username, string email, CancellationToken cancellationToken = default);
    Task AddAsync(User user, CancellationToken cancellationToken = default);
}

public interface IAuditRepository
{
    Task AddAsync(AuditEvent auditEvent, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AuditEvent>> GetRecentAsync(int limit = 100, CancellationToken cancellationToken = default);
}

public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}

public interface IConcurrencySafeSchedulePublisher
{
    Task PublishWithReservationsAsync(
        Schedule schedule,
        IReadOnlyList<ResourceReservation> reservations,
        CancellationToken cancellationToken = default);
}

public interface IAnalyticsQueryService
{
    Task<SystemAnalyticsSnapshot> GetSystemAnalyticsAsync(CancellationToken cancellationToken = default);
}

public sealed record SystemAnalyticsSnapshot(
    int TotalJobs,
    int PendingJobs,
    int ScheduledJobs,
    int RunningJobs,
    int CompletedJobs,
    int FailedJobs,
    double AverageResourceUtilization,
    int TotalDeadlineMisses,
    IReadOnlyList<AlgorithmComparisonRow> AlgorithmComparisons);

public sealed record AlgorithmComparisonRow(
    string Algorithm,
    int RunCount,
    double AverageWaitingTime,
    double AverageTurnaroundTime,
    double AverageCpuUtilization,
    int TotalDeadlineMisses);
