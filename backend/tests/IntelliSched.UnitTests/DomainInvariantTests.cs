using IntelliSched.Application.DTOs;
using IntelliSched.Application.Validators;
using IntelliSched.Domain.Entities;
using IntelliSched.Domain.Enums;
using IntelliSched.Domain.Exceptions;
using Xunit;

namespace IntelliSched.UnitTests;

public sealed class DomainInvariantTests
{
    [Fact]
    public void Job_CannotBeCompletedWithoutExecutionRecord()
    {
        var job = new Job("ETL", null, 0, 10, 1, 20, false, 3, Guid.NewGuid());
        job.MarkScheduled();
        job.MarkRunning();

        Assert.Throws<InvalidStateTransitionException>(() => job.MarkCompleted(hasExecutionRecord: false));
    }

    [Fact]
    public void Job_ValidLifecycleTransitions_Succeed()
    {
        var job = new Job("ETL", null, 0, 10, 1, 20, false, 3, Guid.NewGuid());
        Assert.Equal(JobStatus.Pending, job.Status);

        job.MarkScheduled();
        Assert.Equal(JobStatus.Scheduled, job.Status);

        job.MarkRunning();
        Assert.Equal(JobStatus.Running, job.Status);

        job.MarkCompleted(hasExecutionRecord: true);
        Assert.Equal(JobStatus.Completed, job.Status);
    }

    [Fact]
    public void Execution_PermanentFailure_IsNotRetryEligible()
    {
        var exec = new JobExecution(Guid.NewGuid(), Guid.NewGuid(), null);
        exec.Start();
        exec.MarkFailed(FailureClassification.PermanentValidation, "Bad input");

        Assert.False(exec.CanRetry(maxRetries: 5));
    }

    [Fact]
    public void Execution_TransientFailure_WithinLimit_IsRetryEligible()
    {
        var exec = new JobExecution(Guid.NewGuid(), Guid.NewGuid(), null);
        exec.Start();
        exec.MarkFailed(FailureClassification.Transient, "Temporary timeout");

        Assert.True(exec.CanRetry(maxRetries: 3));
    }

    [Fact]
    public void Resource_CapabilityMatching_EnforcesMaintenanceAndCapabilities()
    {
        var res = new Resource("GPU-01", null, 0, 1000, new[] { "gpu", "nvme" });
        Assert.True(res.IsEligibleFor(new[] { "gpu" }));
        Assert.False(res.IsEligibleFor(new[] { "gpu", "tpu" }));

        res.SetMaintenance(true);
        Assert.False(res.IsEligibleFor(new[] { "gpu" }));
    }

    [Fact]
    public void Validator_RoundRobinRequiresPositiveQuantum()
    {
        var validator = new GenerateScheduleRequestValidator();
        var invalid = validator.Validate(new GenerateScheduleRequest("Test", SchedulingAlgorithm.RoundRobin, 0, null));
        Assert.False(invalid.IsValid);

        var valid = validator.Validate(new GenerateScheduleRequest("Test", SchedulingAlgorithm.RoundRobin, 4, null));
        Assert.True(valid.IsValid);
    }

    [Fact]
    public void Schedule_CannotPublishWithoutValidationOrItems()
    {
        var schedule = new Schedule("DraftRun", SchedulingAlgorithm.Fcfs, 4, Guid.NewGuid());
        Assert.Throws<InvalidStateTransitionException>(() => schedule.Publish(Guid.NewGuid()));
    }

    [Fact]
    public void Job_CannotBeModifiedWhenRunning()
    {
        var job = new Job("ETL", null, 0, 10, 1, 20, false, 3, Guid.NewGuid());
        job.MarkScheduled();
        job.MarkRunning();
        Assert.Throws<InvalidStateTransitionException>(() =>
            job.UpdateDetails("ETL-2", null, 0, 15, 1, 25, false, 3));
    }
}
