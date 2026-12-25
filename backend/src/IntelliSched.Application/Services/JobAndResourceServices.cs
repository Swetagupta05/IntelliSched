using IntelliSched.Application.DTOs;
using IntelliSched.Domain.Entities;
using IntelliSched.Domain.Enums;
using IntelliSched.Domain.Exceptions;
using IntelliSched.Domain.Interfaces;

namespace IntelliSched.Application.Services;

public sealed class JobService
{
    private readonly IJobRepository _jobs;
    private readonly IUnitOfWork _uow;
    private readonly IAuditService _audit;

    public JobService(IJobRepository jobs, IUnitOfWork uow, IAuditService audit)
    {
        _jobs = jobs;
        _uow = uow;
        _audit = audit;
    }

    public async Task<JobDto> CreateAsync(CreateJobRequest req, Guid userId, string? correlationId, CancellationToken ct = default)
    {
        var job = new Job(
            req.Name,
            req.Description,
            req.ArrivalTime,
            req.BurstDuration,
            req.Priority,
            req.Deadline,
            req.Preemptible,
            req.MaxRetries,
            userId,
            req.RequiredCapabilities);

        if (req.DependencyIds is { Count: > 0 })
        {
            var prereqs = await _jobs.GetByIdsAsync(req.DependencyIds, ct);
            if (prereqs.Count != req.DependencyIds.Distinct().Count())
                throw new DomainValidationException("MISSING_DEPENDENCY", "One or more dependency job IDs do not exist.");
            foreach (var depId in req.DependencyIds.Distinct())
                job.AddDependency(depId);
        }

        await _jobs.AddAsync(job, ct);
        await _uow.SaveChangesAsync(ct);
        await _audit.RecordAsync("JOB_CREATED", nameof(Job), job.Id.ToString(), userId, new { job.Name }, correlationId, ct);
        return Map(job);
    }

    public async Task<JobDto> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var job = await _jobs.GetByIdAsync(id, ct) ?? throw new NotFoundException(nameof(Job), id);
        return Map(job);
    }

    public async Task<PagedResult<JobDto>> SearchAsync(
        string? search, JobStatus? status, int page, int pageSize, string? sortBy, bool descending, CancellationToken ct = default)
    {
        var (items, total) = await _jobs.SearchAsync(search, status, page, pageSize, sortBy, descending, ct);
        return new PagedResult<JobDto>(items.Select(Map).ToList(), total, page, pageSize);
    }

    public async Task<JobDto> UpdateAsync(Guid id, UpdateJobRequest req, Guid userId, string? correlationId, CancellationToken ct = default)
    {
        var job = await _jobs.GetByIdAsync(id, ct) ?? throw new NotFoundException(nameof(Job), id);
        job.UpdateDetails(req.Name, req.Description, req.ArrivalTime, req.BurstDuration, req.Priority, req.Deadline, req.Preemptible, req.MaxRetries, req.RequiredCapabilities);
        _jobs.Update(job);
        await _uow.SaveChangesAsync(ct);
        await _audit.RecordAsync("JOB_UPDATED", nameof(Job), job.Id.ToString(), userId, new { job.Name }, correlationId, ct);
        return Map(job);
    }

    public async Task ArchiveAsync(Guid id, Guid userId, string? correlationId, CancellationToken ct = default)
    {
        var job = await _jobs.GetByIdAsync(id, ct) ?? throw new NotFoundException(nameof(Job), id);
        job.Archive();
        _jobs.Update(job);
        await _uow.SaveChangesAsync(ct);
        await _audit.RecordAsync("JOB_ARCHIVED", nameof(Job), job.Id.ToString(), userId, null, correlationId, ct);
    }

    internal static JobDto Map(Job j) => new(
        j.Id, j.Name, j.Description, j.ArrivalTime, j.BurstDuration, j.Priority, j.Deadline,
        j.Preemptible, j.MaxRetries, j.Status, j.RequiredCapabilities.ToList(),
        j.Dependencies.Select(d => d.PrerequisiteJobId).ToList(), j.CreatedAtUtc);
}

public sealed class ResourceService
{
    private readonly IResourceRepository _resources;
    private readonly IUnitOfWork _uow;
    private readonly IAuditService _audit;

    public ResourceService(IResourceRepository resources, IUnitOfWork uow, IAuditService audit)
    {
        _resources = resources;
        _uow = uow;
        _audit = audit;
    }

    public async Task<ResourceDto> CreateAsync(CreateResourceRequest req, Guid userId, string? correlationId, CancellationToken ct = default)
    {
        var resource = new Resource(req.Name, req.Description, req.AvailableFrom, req.AvailableUntil, req.Capabilities);
        await _resources.AddAsync(resource, ct);
        await _uow.SaveChangesAsync(ct);
        await _audit.RecordAsync("RESOURCE_CREATED", nameof(Resource), resource.Id.ToString(), userId, new { resource.Name }, correlationId, ct);
        return Map(resource);
    }

    public async Task<IReadOnlyList<ResourceDto>> GetAllAsync(CancellationToken ct = default)
        => (await _resources.GetAllAsync(ct)).Select(Map).ToList();

    public async Task<ResourceDto> SetMaintenanceAsync(Guid id, bool inMaintenance, Guid userId, string? correlationId, CancellationToken ct = default)
    {
        var res = await _resources.GetByIdAsync(id, ct) ?? throw new NotFoundException(nameof(Resource), id);
        res.SetMaintenance(inMaintenance);
        _resources.Update(res);
        await _uow.SaveChangesAsync(ct);
        await _audit.RecordAsync("RESOURCE_MAINTENANCE_TOGGLED", nameof(Resource), res.Id.ToString(), userId, new { inMaintenance }, correlationId, ct);
        return Map(res);
    }

    internal static ResourceDto Map(Resource r) => new(
        r.Id, r.Name, r.Description, r.AvailableFrom, r.AvailableUntil, r.Status,
        r.Capabilities.Select(c => c.CapabilityName).ToList());
}
