namespace IntelliSched.Domain.Enums;

public enum JobStatus
{
    Pending = 0,
    Scheduled = 1,
    Running = 2,
    Completed = 3,
    Failed = 4,
    Cancelled = 5
}

public enum SchedulingAlgorithm
{
    Fcfs = 0,
    Sjf = 1,
    Priority = 2,
    RoundRobin = 3,
    Edf = 4
}

public enum ResourceStatus
{
    Available = 0,
    Maintenance = 1,
    Decommissioned = 2
}

public enum ScheduleStatus
{
    Draft = 0,
    Validated = 1,
    Published = 2,
    Superseded = 3
}

public enum ExecutionStatus
{
    Queued = 0,
    Running = 1,
    Succeeded = 2,
    Failed = 3,
    Cancelled = 4
}

public enum FailureClassification
{
    None = 0,
    Transient = 1,
    PermanentValidation = 2,
    Timeout = 3,
    ResourceUnavailable = 4
}
