using System.Text.Json;
using IntelliSched.Application.DTOs;
using IntelliSched.Domain.Entities;
using IntelliSched.Domain.Enums;
using IntelliSched.Domain.Exceptions;
using IntelliSched.Domain.Interfaces;

namespace IntelliSched.Application.Services;

public sealed class ScheduleService
{
    private readonly IJobRepository _jobs;
    private readonly IResourceRepository _resources;
    private readonly IScheduleRepository _schedules;
    private readonly ISchedulingEngineClient _engineClient;
    private readonly IConcurrencySafeSchedulePublisher _publisher;
    private readonly IUnitOfWork _uow;
    private readonly IAuditService _audit;

    public ScheduleService(
        IJobRepository jobs,
        IResourceRepository resources,
        IScheduleRepository schedules,
        ISchedulingEngineClient engineClient,
        IConcurrencySafeSchedulePublisher publisher,
        IUnitOfWork uow,
        IAuditService audit)
    {
        _jobs = jobs;
        _resources = resources;
        _schedules = schedules;
        _engineClient = engineClient;
        _publisher = publisher;
        _uow = uow;
        _audit = audit;
    }

    public async Task<ScheduleDto> GenerateAsync(GenerateScheduleRequest req, Guid userId, string? correlationId, CancellationToken ct = default)
    {
        IReadOnlyList<Job> targetJobs;
        if (req.JobIds is { Count: > 0 })
        {
            targetJobs = await _jobs.GetByIdsAsync(req.JobIds, ct);
        }
        else
        {
            var (pending, _) = await _jobs.SearchAsync(null, JobStatus.Pending, 1, 500, "ArrivalTime", false, ct);
            targetJobs = pending;
        }

        if (targetJobs.Count == 0)
            throw new DomainValidationException("NO_ELIGIBLE_JOBS", "No eligible Pending jobs found for scheduling.");

        var effectiveQuantum = req.Algorithm == SchedulingAlgorithm.RoundRobin ? req.TimeQuantum : Math.Max(1, req.TimeQuantum);
        var availableResources = await _resources.GetAvailableAsync(ct);
        var strategy = new CppEngineSchedulingStrategy(req.Algorithm, _engineClient);
        var engineResult = await strategy.GenerateAsync(targetJobs, availableResources, effectiveQuantum, ct);

        var schedule = new Schedule(req.Name, req.Algorithm, effectiveQuantum, userId);
        var items = engineResult.Schedule.Select(item => new ScheduleItem(
            schedule.Id,
            Guid.Parse(item.JobId),
            Guid.TryParse(item.ResourceId, out var resGuid) ? resGuid : null,
            item.StartTime,
            item.EndTime,
            item.WaitingTime,
            item.TurnaroundTime,
            item.ResponseTime,
            item.DeadlineMissed
        )).ToList();

        schedule.PopulateItems(
            items,
            engineResult.Metrics.AverageWaitingTime,
            engineResult.Metrics.AverageTurnaroundTime,
            engineResult.Metrics.AverageResponseTime,
            engineResult.Metrics.Makespan,
            engineResult.Metrics.Throughput,
            engineResult.Metrics.DeadlineMisses,
            engineResult.Metrics.CpuUtilization);

        await _schedules.AddAsync(schedule, ct);
        await _schedules.AddRunAsync(new ScheduleRun(
            schedule.Id,
            req.Algorithm,
            engineResult.DurationMs,
            true,
            JsonSerializer.Serialize(engineResult.Warnings),
            null), ct);
        await _uow.SaveChangesAsync(ct);

        await _audit.RecordAsync("SCHEDULE_GENERATED", nameof(Schedule), schedule.Id.ToString(), userId,
            new { req.Algorithm, JobCount = targetJobs.Count, engineResult.Metrics.Makespan }, correlationId, ct);

        return Map(schedule);
    }

    public async Task<ScheduleDto> PublishAsync(Guid scheduleId, Guid userId, string? correlationId, CancellationToken ct = default)
    {
        var schedule = await _schedules.GetByIdWithItemsAsync(scheduleId, ct)
            ?? throw new NotFoundException(nameof(Schedule), scheduleId);

        schedule.Publish(userId);

        var reservations = schedule.Items
            .Where(i => i.ResourceId.HasValue)
            .Select(i => new ResourceReservation(i.ResourceId!.Value, schedule.Id, i.JobId, i.StartTime, i.EndTime))
            .ToList();

        await _publisher.PublishWithReservationsAsync(schedule, reservations, ct);

        await _audit.RecordAsync("SCHEDULE_PUBLISHED", nameof(Schedule), schedule.Id.ToString(), userId,
            new { ReservationCount = reservations.Count }, correlationId, ct);

        return Map(schedule);
    }

    public async Task<IReadOnlyList<ScheduleDto>> GetHistoryAsync(CancellationToken ct = default)
        => (await _schedules.GetHistoryAsync(50, ct)).Select(Map).ToList();

    public async Task<ScheduleDto> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var s = await _schedules.GetByIdWithItemsAsync(id, ct) ?? throw new NotFoundException(nameof(Schedule), id);
        return Map(s);
    }

    internal static ScheduleDto Map(Schedule s) => new(
        s.Id, s.Name, s.Algorithm, s.TimeQuantum, s.Status,
        s.AverageWaitingTime, s.AverageTurnaroundTime, s.AverageResponseTime,
        s.Makespan, s.Throughput, s.DeadlineMisses, s.CpuUtilization,
        s.CreatedAtUtc, s.PublishedAtUtc,
        s.Items.Select(i => new ScheduleItemDto(
            i.Id, i.JobId, i.ResourceId, i.StartTime, i.EndTime,
            i.WaitingTime, i.TurnaroundTime, i.ResponseTime, i.DeadlineMissed)).ToList());
}

public sealed class ExecutionService
{
    private readonly IExecutionRepository _executions;
    private readonly IJobRepository _jobs;
    private readonly IUnitOfWork _uow;
    private readonly IAuditService _audit;

    public ExecutionService(IExecutionRepository executions, IJobRepository jobs, IUnitOfWork uow, IAuditService audit)
    {
        _executions = executions;
        _jobs = jobs;
        _uow = uow;
        _audit = audit;
    }

    public async Task<IReadOnlyList<ExecutionDto>> GetAllAsync(CancellationToken ct = default)
        => (await _executions.GetAllAsync(100, ct)).Select(Map).ToList();

    public async Task<ExecutionDto> StartAsync(Guid executionId, Guid userId, string? correlationId, CancellationToken ct = default)
    {
        var exec = await _executions.GetByIdAsync(executionId, ct) ?? throw new NotFoundException(nameof(JobExecution), executionId);
        var job = await _jobs.GetByIdAsync(exec.JobId, ct) ?? throw new NotFoundException(nameof(Job), exec.JobId);

        exec.Start();
        job.MarkRunning();
        _executions.Update(exec);
        _jobs.Update(job);
        await _uow.SaveChangesAsync(ct);

        await _audit.RecordAsync("EXECUTION_STARTED", nameof(JobExecution), exec.Id.ToString(), userId, new { exec.AttemptCount }, correlationId, ct);
        return Map(exec);
    }

    public async Task<ExecutionDto> CompleteAsync(Guid executionId, Guid userId, string? correlationId, CancellationToken ct = default)
    {
        var exec = await _executions.GetByIdAsync(executionId, ct) ?? throw new NotFoundException(nameof(JobExecution), executionId);
        var job = await _jobs.GetByIdAsync(exec.JobId, ct) ?? throw new NotFoundException(nameof(Job), exec.JobId);

        exec.MarkSucceeded();
        job.MarkCompleted(hasExecutionRecord: true);
        _executions.Update(exec);
        _jobs.Update(job);
        await _uow.SaveChangesAsync(ct);

        await _audit.RecordAsync("EXECUTION_SUCCEEDED", nameof(JobExecution), exec.Id.ToString(), userId, null, correlationId, ct);
        return Map(exec);
    }

    public async Task<ExecutionDto> FailAsync(Guid executionId, FailExecutionRequest req, Guid userId, string? correlationId, CancellationToken ct = default)
    {
        var exec = await _executions.GetByIdAsync(executionId, ct) ?? throw new NotFoundException(nameof(JobExecution), executionId);
        var job = await _jobs.GetByIdAsync(exec.JobId, ct) ?? throw new NotFoundException(nameof(Job), exec.JobId);

        exec.MarkFailed(req.Classification, req.ErrorMessage);
        job.MarkFailed();
        _executions.Update(exec);
        _jobs.Update(job);
        await _uow.SaveChangesAsync(ct);

        await _audit.RecordAsync("EXECUTION_FAILED", nameof(JobExecution), exec.Id.ToString(), userId, new { req.Classification, req.ErrorMessage }, correlationId, ct);
        return Map(exec);
    }

    public async Task<ExecutionDto> RetryAsync(Guid executionId, Guid userId, string? correlationId, CancellationToken ct = default)
    {
        var exec = await _executions.GetByIdAsync(executionId, ct) ?? throw new NotFoundException(nameof(JobExecution), executionId);
        var job = await _jobs.GetByIdAsync(exec.JobId, ct) ?? throw new NotFoundException(nameof(Job), exec.JobId);

        if (!exec.CanRetry(job.MaxRetries))
            throw new DomainValidationException("RETRY_NOT_ELIGIBLE", "Execution is not eligible for retry (permanent failure or retry limit reached).");

        job.RequeueForRetry();
        job.MarkScheduled();
        exec.Start();
        job.MarkRunning();

        _executions.Update(exec);
        _jobs.Update(job);
        await _uow.SaveChangesAsync(ct);

        await _audit.RecordAsync("EXECUTION_RETRIED", nameof(JobExecution), exec.Id.ToString(), userId, new { exec.AttemptCount }, correlationId, ct);
        return Map(exec);
    }

    public async Task<ExecutionDto> CancelAsync(Guid executionId, Guid userId, string? correlationId, CancellationToken ct = default)
    {
        var exec = await _executions.GetByIdAsync(executionId, ct) ?? throw new NotFoundException(nameof(JobExecution), executionId);
        var job = await _jobs.GetByIdAsync(exec.JobId, ct) ?? throw new NotFoundException(nameof(Job), exec.JobId);

        exec.Cancel();
        job.Cancel();
        _executions.Update(exec);
        _jobs.Update(job);
        await _uow.SaveChangesAsync(ct);

        await _audit.RecordAsync("EXECUTION_CANCELLED", nameof(JobExecution), exec.Id.ToString(), userId, null, correlationId, ct);
        return Map(exec);
    }

    internal static ExecutionDto Map(JobExecution e) => new(
        e.Id, e.JobId, e.ScheduleId, e.ResourceId, e.Status, e.AttemptCount,
        e.StartedAtUtc, e.CompletedAtUtc, e.LastFailureClassification, e.LastErrorMessage);
}

public sealed class AuthService
{
    private readonly IUserRepository _users;
    private readonly IUnitOfWork _uow;
    private readonly IPasswordHasher _hasher;
    private readonly IJwtTokenGenerator _jwt;

    public AuthService(IUserRepository users, IUnitOfWork uow, IPasswordHasher hasher, IJwtTokenGenerator jwt)
    {
        _users = users;
        _uow = uow;
        _hasher = hasher;
        _jwt = jwt;
    }

    public async Task<AuthResponse> RegisterAsync(RegisterRequest req, CancellationToken ct = default)
    {
        if (await _users.ExistsByUsernameOrEmailAsync(req.Username, req.Email, ct))
            throw new DomainValidationException("USER_EXISTS", "Username or email is already registered.");

        var roleId = req.Role?.Equals("Admin", StringComparison.OrdinalIgnoreCase) == true ? Role.AdminId
            : req.Role?.Equals("Viewer", StringComparison.OrdinalIgnoreCase) == true ? Role.ViewerId
            : Role.OperatorId;

        var user = new User(req.Username, req.Email, _hasher.Hash(req.Password), roleId);
        await _users.AddAsync(user, ct);
        await _uow.SaveChangesAsync(ct);

        var roleName = roleId == Role.AdminId ? "Admin" : roleId == Role.ViewerId ? "Viewer" : "Operator";
        var (token, exp) = _jwt.Generate(user, roleName);
        return new AuthResponse(token, user.Username, roleName, exp);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest req, CancellationToken ct = default)
    {
        var user = await _users.GetByUsernameAsync(req.Username, ct);
        if (user is null || !user.IsActive || !_hasher.Verify(req.Password, user.PasswordHash))
            throw new DomainValidationException("INVALID_CREDENTIALS", "Invalid username or password.");

        var roleName = user.Role?.Name ?? "Operator";
        var (token, exp) = _jwt.Generate(user, roleName);
        return new AuthResponse(token, user.Username, roleName, exp);
    }
}

public sealed class AuditService : IAuditService
{
    private readonly IAuditRepository _repo;
    private readonly IUnitOfWork _uow;

    public AuditService(IAuditRepository repo, IUnitOfWork uow)
    {
        _repo = repo;
        _uow = uow;
    }

    public async Task RecordAsync(string action, string entityType, string entityId, Guid? userId, object? details, string? correlationId, CancellationToken ct = default)
    {
        var json = details is null ? null : JsonSerializer.Serialize(details);
        await _repo.AddAsync(new AuditEvent(action, entityType, entityId, userId, json, correlationId), ct);
        await _uow.SaveChangesAsync(ct);
    }

    public Task<IReadOnlyList<AuditEvent>> GetRecentAsync(int limit = 100, CancellationToken ct = default)
        => _repo.GetRecentAsync(limit, ct);
}
