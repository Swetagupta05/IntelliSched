using IntelliSched.Domain.Enums;
using IntelliSched.Domain.Exceptions;

namespace IntelliSched.Domain.Entities;

public sealed class JobExecution : AuditableEntity
{
    private readonly List<ExecutionAttempt> _attempts = new();

    private JobExecution() { }

    public JobExecution(Guid jobId, Guid scheduleId, Guid? resourceId)
    {
        JobId = jobId;
        ScheduleId = scheduleId;
        ResourceId = resourceId;
        Status = ExecutionStatus.Queued;
    }

    public Guid JobId { get; private set; }
    public Guid ScheduleId { get; private set; }
    public Guid? ResourceId { get; private set; }
    public ExecutionStatus Status { get; private set; }
    public int AttemptCount { get; private set; }
    public DateTime? StartedAtUtc { get; private set; }
    public DateTime? CompletedAtUtc { get; private set; }
    public FailureClassification LastFailureClassification { get; private set; } = FailureClassification.None;
    public string? LastErrorMessage { get; private set; }

    public IReadOnlyCollection<ExecutionAttempt> Attempts => _attempts.AsReadOnly();

    public void Start()
    {
        if (Status is not (ExecutionStatus.Queued or ExecutionStatus.Failed))
            throw new InvalidStateTransitionException($"Cannot start execution in '{Status}' state.");

        AttemptCount++;
        Status = ExecutionStatus.Running;
        StartedAtUtc ??= DateTime.UtcNow;
        _attempts.Add(new ExecutionAttempt(Id, AttemptCount, ExecutionStatus.Running, null, FailureClassification.None));
        Touch();
    }

    public void MarkSucceeded()
    {
        if (Status != ExecutionStatus.Running)
            throw new InvalidStateTransitionException($"Cannot mark execution Succeeded from '{Status}' state.");

        Status = ExecutionStatus.Succeeded;
        CompletedAtUtc = DateTime.UtcNow;
        LastFailureClassification = FailureClassification.None;
        LastErrorMessage = null;
        var currentAttempt = _attempts.LastOrDefault();
        currentAttempt?.Complete(ExecutionStatus.Succeeded, null, FailureClassification.None);
        Touch();
    }

    public void MarkFailed(FailureClassification classification, string errorMessage)
    {
        if (Status != ExecutionStatus.Running)
            throw new InvalidStateTransitionException($"Cannot mark execution Failed from '{Status}' state.");

        Status = ExecutionStatus.Failed;
        CompletedAtUtc = DateTime.UtcNow;
        LastFailureClassification = classification;
        LastErrorMessage = errorMessage;
        var currentAttempt = _attempts.LastOrDefault();
        currentAttempt?.Complete(ExecutionStatus.Failed, errorMessage, classification);
        Touch();
    }

    public bool CanRetry(int maxRetries)
    {
        if (Status != ExecutionStatus.Failed)
            return false;
        if (LastFailureClassification == FailureClassification.PermanentValidation)
            return false;
        return AttemptCount <= maxRetries;
    }

    public void Cancel()
    {
        if (Status is ExecutionStatus.Succeeded or ExecutionStatus.Cancelled)
            throw new InvalidStateTransitionException($"Cannot cancel execution in '{Status}' state.");
        Status = ExecutionStatus.Cancelled;
        CompletedAtUtc = DateTime.UtcNow;
        Touch();
    }
}

public sealed class ExecutionAttempt
{
    private ExecutionAttempt() { }

    public ExecutionAttempt(
        Guid jobExecutionId,
        int attemptNumber,
        ExecutionStatus status,
        string? errorMessage,
        FailureClassification failureClassification)
    {
        Id = Guid.NewGuid();
        JobExecutionId = jobExecutionId;
        AttemptNumber = attemptNumber;
        Status = status;
        StartedAtUtc = DateTime.UtcNow;
        ErrorMessage = errorMessage;
        FailureClassification = failureClassification;
    }

    public Guid Id { get; private set; }
    public Guid JobExecutionId { get; private set; }
    public int AttemptNumber { get; private set; }
    public ExecutionStatus Status { get; private set; }
    public DateTime StartedAtUtc { get; private set; }
    public DateTime? FinishedAtUtc { get; private set; }
    public FailureClassification FailureClassification { get; private set; }
    public string? ErrorMessage { get; private set; }

    public void Complete(ExecutionStatus finalStatus, string? errorMessage, FailureClassification classification)
    {
        Status = finalStatus;
        FinishedAtUtc = DateTime.UtcNow;
        ErrorMessage = errorMessage;
        FailureClassification = classification;
    }
}
