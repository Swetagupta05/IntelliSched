using IntelliSched.Domain.Entities;
using IntelliSched.Domain.Enums;
using IntelliSched.Domain.Interfaces;

namespace IntelliSched.Application.Services;

public sealed class CppEngineSchedulingStrategy : ISchedulingStrategy
{
    private readonly ISchedulingEngineClient _engineClient;

    public CppEngineSchedulingStrategy(SchedulingAlgorithm algorithm, ISchedulingEngineClient engineClient)
    {
        Algorithm = algorithm;
        _engineClient = engineClient;
    }

    public SchedulingAlgorithm Algorithm { get; }

    public Task<EngineScheduleResponse> GenerateAsync(
        IReadOnlyList<Job> jobs,
        IReadOnlyList<Resource> resources,
        int timeQuantum,
        CancellationToken cancellationToken = default)
    {
        var jobInputs = jobs.Select(j => new EngineJobInput(
            Id: j.Id.ToString(),
            Name: j.Name,
            ArrivalTime: j.ArrivalTime,
            BurstDuration: j.BurstDuration,
            Priority: j.Priority,
            Deadline: j.Deadline,
            Preemptible: j.Preemptible,
            RequiredCapabilities: j.RequiredCapabilities.ToList(),
            Dependencies: j.Dependencies.Select(d => d.PrerequisiteJobId.ToString()).ToList()
        )).ToList();

        var resourceInputs = resources.Select(r => new EngineResourceInput(
            Id: r.Id.ToString(),
            Name: r.Name,
            Capabilities: r.Capabilities.Select(c => c.CapabilityName).ToList(),
            AvailableFrom: r.AvailableFrom,
            AvailableUntil: r.AvailableUntil
        )).ToList();

        var request = new EngineScheduleRequest(Algorithm, timeQuantum, jobInputs, resourceInputs);
        return _engineClient.ExecuteAsync(request, cancellationToken);
    }
}

public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string password, string hash);
}

public interface IJwtTokenGenerator
{
    (string Token, DateTime ExpiresAtUtc) Generate(User user, string roleName);
}

public interface IAuditService
{
    Task RecordAsync(string action, string entityType, string entityId, Guid? userId, object? details, string? correlationId, CancellationToken ct = default);
    Task<IReadOnlyList<AuditEvent>> GetRecentAsync(int limit = 100, CancellationToken ct = default);
}
