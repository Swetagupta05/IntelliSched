using FluentValidation;
using IntelliSched.Application.DTOs;
using IntelliSched.Domain.Enums;

namespace IntelliSched.Application.Validators;

public sealed class CreateJobRequestValidator : AbstractValidator<CreateJobRequest>
{
    public CreateJobRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(150);
        RuleFor(x => x.ArrivalTime).GreaterThanOrEqualTo(0);
        RuleFor(x => x.BurstDuration).GreaterThan(0);
        RuleFor(x => x.Priority).GreaterThanOrEqualTo(0);
        RuleFor(x => x.MaxRetries).GreaterThanOrEqualTo(0).LessThanOrEqualTo(10);
        RuleFor(x => x)
            .Must(x => x.Deadline == 0 || x.Deadline >= x.ArrivalTime)
            .WithMessage("Deadline must be 0 (unbounded) or >= ArrivalTime.");
    }
}

public sealed class CreateResourceRequestValidator : AbstractValidator<CreateResourceRequest>
{
    public CreateResourceRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(120);
        RuleFor(x => x.AvailableFrom).GreaterThanOrEqualTo(0);
        RuleFor(x => x)
            .Must(x => x.AvailableUntil == 0 || x.AvailableUntil > x.AvailableFrom)
            .WithMessage("AvailableUntil must be 0 (unbounded) or > AvailableFrom.");
    }
}

public sealed class GenerateScheduleRequestValidator : AbstractValidator<GenerateScheduleRequest>
{
    public GenerateScheduleRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(150);
        RuleFor(x => x.TimeQuantum)
            .GreaterThan(0)
            .When(x => x.Algorithm == SchedulingAlgorithm.RoundRobin)
            .WithMessage("Round Robin requires TimeQuantum > 0.");
    }
}
