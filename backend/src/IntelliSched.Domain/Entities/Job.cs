using IntelliSched.Domain.Enums;
using IntelliSched.Domain.Exceptions;

namespace IntelliSched.Domain.Entities;

public abstract class AuditableEntity
{
    public Guid Id { get; protected set; } = Guid.NewGuid();
    public DateTime CreatedAtUtc { get; protected set; } = DateTime.UtcNow;
    public DateTime? UpdatedAtUtc { get; protected set; }
    public byte[] RowVersion { get; protected set; } = Array.Empty<byte>();

    protected void Touch() => UpdatedAtUtc = DateTime.UtcNow;
}

public sealed class Job : AuditableEntity
{
    private readonly List<JobDependency> _dependencies = new();
    private readonly List<string> _requiredCapabilities = new();

    private Job() { }

    public Job(
        string name,
        string? description,
        long arrivalTime,
        long burstDuration,
        int priority,
        long deadline,
        bool preemptible,
        int maxRetries,
        Guid createdByUserId,
        IEnumerable<string>? requiredCapabilities = null)
    {
        UpdateDetails(name, description, arrivalTime, burstDuration, priority, deadline, preemptible, maxRetries, requiredCapabilities);
        Status = JobStatus.Pending;
        CreatedByUserId = createdByUserId;
    }

    public string Name { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public long ArrivalTime { get; private set; }
    public long BurstDuration { get; private set; }
    public int Priority { get; private set; }
    public long Deadline { get; private set; }
    public bool Preemptible { get; private set; }
    public int MaxRetries { get; private set; }
    public JobStatus Status { get; private set; }
    public bool IsArchived { get; private set; }
    public Guid CreatedByUserId { get; private set; }

    public string RequiredCapabilitiesJson
    {
        get => string.Join(",", _requiredCapabilities);
        private set
        {
            _requiredCapabilities.Clear();
            if (!string.IsNullOrWhiteSpace(value))
            {
                _requiredCapabilities.AddRange(value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
            }
        }
    }

    public IReadOnlyCollection<string> RequiredCapabilities => _requiredCapabilities.AsReadOnly();
    public IReadOnlyCollection<JobDependency> Dependencies => _dependencies.AsReadOnly();

    public void UpdateDetails(
        string name,
        string? description,
        long arrivalTime,
        long burstDuration,
        int priority,
        long deadline,
        bool preemptible,
        int maxRetries,
        IEnumerable<string>? requiredCapabilities = null)
    {
        if (Status is JobStatus.Running or JobStatus.Completed)
            throw new InvalidStateTransitionException($"Cannot modify job in '{Status}' state.");
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainValidationException("INVALID_JOB_NAME", "Job name cannot be empty.");
        if (arrivalTime < 0)
            throw new DomainValidationException("INVALID_ARRIVAL_TIME", "Arrival time must be >= 0.");
        if (burstDuration <= 0)
            throw new DomainValidationException("INVALID_BURST_DURATION", "Burst duration must be > 0.");
        if (priority < 0)
            throw new DomainValidationException("INVALID_PRIORITY", "Priority must be >= 0.");
        if (deadline > 0 && deadline < arrivalTime)
            throw new DomainValidationException("INVALID_DEADLINE", "Deadline cannot be earlier than arrival time.");
        if (maxRetries < 0)
            throw new DomainValidationException("INVALID_MAX_RETRIES", "Max retries must be >= 0.");

        Name = name.Trim();
        Description = description?.Trim();
        ArrivalTime = arrivalTime;
        BurstDuration = burstDuration;
        Priority = priority;
        Deadline = deadline;
        Preemptible = preemptible;
        MaxRetries = maxRetries;

        _requiredCapabilities.Clear();
        if (requiredCapabilities is not null)
        {
            _requiredCapabilities.AddRange(requiredCapabilities
                .Where(c => !string.IsNullOrWhiteSpace(c))
                .Select(c => c.Trim().ToLowerInvariant())
                .Distinct());
        }

        Touch();
    }

    public void AddDependency(Guid prerequisiteJobId)
    {
        if (prerequisiteJobId == Id)
            throw new DomainValidationException("SELF_DEPENDENCY", "A job cannot depend on itself.");
        if (_dependencies.Any(d => d.PrerequisiteJobId == prerequisiteJobId))
            return;
        _dependencies.Add(new JobDependency(Id, prerequisiteJobId));
        Touch();
    }

    public void RemoveDependency(Guid prerequisiteJobId)
    {
        _dependencies.RemoveAll(d => d.PrerequisiteJobId == prerequisiteJobId);
        Touch();
    }

    public void MarkScheduled()
    {
        if (Status is not (JobStatus.Pending or JobStatus.Failed))
            throw new InvalidStateTransitionException($"Cannot schedule job from '{Status}' state.");
        Status = JobStatus.Scheduled;
        Touch();
    }

    public void MarkRunning()
    {
        if (Status != JobStatus.Scheduled)
            throw new InvalidStateTransitionException($"Cannot start job from '{Status}' state; must be Scheduled.");
        Status = JobStatus.Running;
        Touch();
    }

    public void MarkCompleted(bool hasExecutionRecord)
    {
        if (!hasExecutionRecord)
            throw new InvalidStateTransitionException("Cannot mark a job as Completed without an execution record.");
        if (Status != JobStatus.Running)
            throw new InvalidStateTransitionException($"Cannot complete job from '{Status}' state; must be Running.");
        Status = JobStatus.Completed;
        Touch();
    }

    public void MarkFailed()
    {
        if (Status != JobStatus.Running)
            throw new InvalidStateTransitionException($"Cannot fail job from '{Status}' state; must be Running.");
        Status = JobStatus.Failed;
        Touch();
    }

    public void RequeueForRetry()
    {
        if (Status != JobStatus.Failed)
            throw new InvalidStateTransitionException($"Only Failed jobs can be retried (current: '{Status}').");
        Status = JobStatus.Pending;
        Touch();
    }

    public void Cancel()
    {
        if (Status is JobStatus.Completed or JobStatus.Cancelled)
            throw new InvalidStateTransitionException($"Cannot cancel job in '{Status}' state.");
        Status = JobStatus.Cancelled;
        Touch();
    }

    public void Archive()
    {
        if (Status is JobStatus.Running or JobStatus.Scheduled)
            throw new InvalidStateTransitionException("Cannot archive a Scheduled or Running job.");
        IsArchived = true;
        Touch();
    }
}

public sealed class JobDependency
{
    private JobDependency() { }

    public JobDependency(Guid jobId, Guid prerequisiteJobId)
    {
        JobId = jobId;
        PrerequisiteJobId = prerequisiteJobId;
    }

    public Guid JobId { get; private set; }
    public Guid PrerequisiteJobId { get; private set; }
}
