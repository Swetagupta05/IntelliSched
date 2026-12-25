using IntelliSched.Domain.Enums;
using IntelliSched.Domain.Exceptions;

namespace IntelliSched.Domain.Entities;

public sealed class Schedule : AuditableEntity
{
    private readonly List<ScheduleItem> _items = new();

    private Schedule() { }

    public Schedule(string name, SchedulingAlgorithm algorithm, int timeQuantum, Guid createdByUserId)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainValidationException("INVALID_SCHEDULE_NAME", "Schedule name cannot be empty.");
        Name = name.Trim();
        Algorithm = algorithm;
        TimeQuantum = timeQuantum;
        Status = ScheduleStatus.Draft;
        CreatedByUserId = createdByUserId;
    }

    public string Name { get; private set; } = string.Empty;
    public SchedulingAlgorithm Algorithm { get; private set; }
    public int TimeQuantum { get; private set; }
    public ScheduleStatus Status { get; private set; }
    public Guid CreatedByUserId { get; private set; }
    public DateTime? PublishedAtUtc { get; private set; }
    public Guid? PublishedByUserId { get; private set; }
    public double AverageWaitingTime { get; private set; }
    public double AverageTurnaroundTime { get; private set; }
    public double AverageResponseTime { get; private set; }
    public long Makespan { get; private set; }
    public double Throughput { get; private set; }
    public int DeadlineMisses { get; private set; }
    public double CpuUtilization { get; private set; }

    public IReadOnlyCollection<ScheduleItem> Items => _items.AsReadOnly();

    public void PopulateItems(
        IEnumerable<ScheduleItem> items,
        double avgWait,
        double avgTurnaround,
        double avgResponse,
        long makespan,
        double throughput,
        int deadlineMisses,
        double cpuUtilization)
    {
        _items.Clear();
        _items.AddRange(items);
        AverageWaitingTime = avgWait;
        AverageTurnaroundTime = avgTurnaround;
        AverageResponseTime = avgResponse;
        Makespan = makespan;
        Throughput = throughput;
        DeadlineMisses = deadlineMisses;
        CpuUtilization = cpuUtilization;
        Status = ScheduleStatus.Validated;
        Touch();
    }

    public void Publish(Guid publishedByUserId)
    {
        if (Status != ScheduleStatus.Validated)
            throw new InvalidStateTransitionException($"Schedule must be Validated before publishing (current: '{Status}').");
        if (_items.Count == 0)
            throw new DomainValidationException("EMPTY_SCHEDULE", "Cannot publish an empty schedule.");

        Status = ScheduleStatus.Published;
        PublishedAtUtc = DateTime.UtcNow;
        PublishedByUserId = publishedByUserId;
        Touch();
    }

    public void Supersede()
    {
        if (Status != ScheduleStatus.Published)
            throw new InvalidStateTransitionException("Only Published schedules can be superseded.");
        Status = ScheduleStatus.Superseded;
        Touch();
    }
}

public sealed class ScheduleItem
{
    private ScheduleItem() { }

    public ScheduleItem(
        Guid scheduleId,
        Guid jobId,
        Guid? resourceId,
        long startTime,
        long endTime,
        long waitingTime,
        long turnaroundTime,
        long responseTime,
        bool deadlineMissed)
    {
        Id = Guid.NewGuid();
        ScheduleId = scheduleId;
        JobId = jobId;
        ResourceId = resourceId;
        StartTime = startTime;
        EndTime = endTime;
        WaitingTime = waitingTime;
        TurnaroundTime = turnaroundTime;
        ResponseTime = responseTime;
        DeadlineMissed = deadlineMissed;
    }

    public Guid Id { get; private set; }
    public Guid ScheduleId { get; private set; }
    public Guid JobId { get; private set; }
    public Guid? ResourceId { get; private set; }
    public long StartTime { get; private set; }
    public long EndTime { get; private set; }
    public long WaitingTime { get; private set; }
    public long TurnaroundTime { get; private set; }
    public long ResponseTime { get; private set; }
    public bool DeadlineMissed { get; private set; }
}

public sealed class ScheduleRun : AuditableEntity
{
    private ScheduleRun() { }

    public ScheduleRun(
        Guid scheduleId,
        SchedulingAlgorithm algorithm,
        long engineDurationMs,
        bool succeeded,
        string? warningsJson,
        string? errorMessage)
    {
        ScheduleId = scheduleId;
        Algorithm = algorithm;
        EngineDurationMs = engineDurationMs;
        Succeeded = succeeded;
        WarningsJson = warningsJson;
        ErrorMessage = errorMessage;
    }

    public Guid ScheduleId { get; private set; }
    public SchedulingAlgorithm Algorithm { get; private set; }
    public long EngineDurationMs { get; private set; }
    public bool Succeeded { get; private set; }
    public string? WarningsJson { get; private set; }
    public string? ErrorMessage { get; private set; }
}
