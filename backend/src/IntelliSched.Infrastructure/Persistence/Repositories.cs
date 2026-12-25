using IntelliSched.Domain.Entities;
using IntelliSched.Domain.Enums;
using IntelliSched.Domain.Exceptions;
using IntelliSched.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace IntelliSched.Infrastructure.Persistence;

public sealed class EfUnitOfWork : IUnitOfWork
{
    private readonly IntelliSchedDbContext _db;
    public EfUnitOfWork(IntelliSchedDbContext db) => _db = db;

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            throw new ConcurrencyConflictException($"Concurrent modification detected: {ex.Message}");
        }
    }
}

public sealed class JobRepository : IJobRepository
{
    private readonly IntelliSchedDbContext _db;
    public JobRepository(IntelliSchedDbContext db) => _db = db;

    public Task<Job?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => _db.Jobs.Include(j => j.Dependencies).FirstOrDefaultAsync(j => j.Id == id && !j.IsArchived, cancellationToken);

    public async Task<IReadOnlyList<Job>> GetByIdsAsync(IEnumerable<Guid> ids, CancellationToken cancellationToken = default)
    {
        var idSet = ids.Distinct().ToList();
        return await _db.Jobs.Include(j => j.Dependencies)
            .Where(j => idSet.Contains(j.Id) && !j.IsArchived)
            .ToListAsync(cancellationToken);
    }

    public async Task<(IReadOnlyList<Job> Items, int TotalCount)> SearchAsync(
        string? search, JobStatus? status, int page, int pageSize, string? sortBy, bool descending, CancellationToken cancellationToken = default)
    {
        var query = _db.Jobs.Include(j => j.Dependencies).Where(j => !j.IsArchived);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(j => j.Name.Contains(term) || (j.Description != null && j.Description.Contains(term)));
        }
        if (status.HasValue)
        {
            query = query.Where(j => j.Status == status.Value);
        }

        query = (sortBy?.ToLowerInvariant(), descending) switch
        {
            ("priority", true) => query.OrderByDescending(j => j.Priority),
            ("priority", false) => query.OrderBy(j => j.Priority),
            ("burstduration", true) => query.OrderByDescending(j => j.BurstDuration),
            ("burstduration", false) => query.OrderBy(j => j.BurstDuration),
            ("arrivaltime", true) => query.OrderByDescending(j => j.ArrivalTime),
            ("arrivaltime", false) => query.OrderBy(j => j.ArrivalTime),
            ("name", true) => query.OrderByDescending(j => j.Name),
            ("name", false) => query.OrderBy(j => j.Name),
            _ => descending ? query.OrderByDescending(j => j.CreatedAtUtc) : query.OrderBy(j => j.CreatedAtUtc)
        };

        var total = await query.CountAsync(cancellationToken);
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        return (items, total);
    }

    public Task AddAsync(Job job, CancellationToken cancellationToken = default)
        => _db.Jobs.AddAsync(job, cancellationToken).AsTask();

    public void Update(Job job) => _db.Jobs.Update(job);
}

public sealed class ResourceRepository : IResourceRepository
{
    private readonly IntelliSchedDbContext _db;
    public ResourceRepository(IntelliSchedDbContext db) => _db = db;

    public Task<Resource?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => _db.Resources.Include(r => r.Capabilities).FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Resource>> GetAllAsync(CancellationToken cancellationToken = default)
        => await _db.Resources.Include(r => r.Capabilities).OrderBy(r => r.Name).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Resource>> GetAvailableAsync(CancellationToken cancellationToken = default)
        => await _db.Resources.Include(r => r.Capabilities)
            .Where(r => r.Status == ResourceStatus.Available)
            .OrderBy(r => r.Name)
            .ToListAsync(cancellationToken);

    public Task AddAsync(Resource resource, CancellationToken cancellationToken = default)
        => _db.Resources.AddAsync(resource, cancellationToken).AsTask();

    public void Update(Resource resource) => _db.Resources.Update(resource);
}

public sealed class ScheduleRepository : IScheduleRepository
{
    private readonly IntelliSchedDbContext _db;
    public ScheduleRepository(IntelliSchedDbContext db) => _db = db;

    public Task<Schedule?> GetByIdWithItemsAsync(Guid id, CancellationToken cancellationToken = default)
        => _db.Schedules.Include(s => s.Items).FirstOrDefaultAsync(s => s.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Schedule>> GetHistoryAsync(int limit = 50, CancellationToken cancellationToken = default)
        => await _db.Schedules.Include(s => s.Items).OrderByDescending(s => s.CreatedAtUtc).Take(limit).ToListAsync(cancellationToken);

    public Task AddAsync(Schedule schedule, CancellationToken cancellationToken = default)
        => _db.Schedules.AddAsync(schedule, cancellationToken).AsTask();

    public Task AddRunAsync(ScheduleRun run, CancellationToken cancellationToken = default)
        => _db.ScheduleRuns.AddAsync(run, cancellationToken).AsTask();

    public void Update(Schedule schedule) => _db.Schedules.Update(schedule);
}

public sealed class ExecutionRepository : IExecutionRepository
{
    private readonly IntelliSchedDbContext _db;
    public ExecutionRepository(IntelliSchedDbContext db) => _db = db;

    public Task<JobExecution?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => _db.JobExecutions.Include(e => e.Attempts).FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

    public async Task<IReadOnlyList<JobExecution>> GetAllAsync(int limit = 100, CancellationToken cancellationToken = default)
        => await _db.JobExecutions.Include(e => e.Attempts).OrderByDescending(e => e.CreatedAtUtc).Take(limit).ToListAsync(cancellationToken);

    public Task AddAsync(JobExecution execution, CancellationToken cancellationToken = default)
        => _db.JobExecutions.AddAsync(execution, cancellationToken).AsTask();

    public void Update(JobExecution execution) => _db.JobExecutions.Update(execution);
}

public sealed class UserRepository : IUserRepository
{
    private readonly IntelliSchedDbContext _db;
    public UserRepository(IntelliSchedDbContext db) => _db = db;

    public Task<User?> GetByUsernameAsync(string username, CancellationToken cancellationToken = default)
        => _db.Users.Include(u => u.Role).FirstOrDefaultAsync(u => u.Username == username, cancellationToken);

    public Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => _db.Users.Include(u => u.Role).FirstOrDefaultAsync(u => u.Id == id, cancellationToken);

    public Task<bool> ExistsByUsernameOrEmailAsync(string username, string email, CancellationToken cancellationToken = default)
        => _db.Users.AnyAsync(u => u.Username == username || u.Email == email.ToLowerInvariant(), cancellationToken);

    public Task AddAsync(User user, CancellationToken cancellationToken = default)
        => _db.Users.AddAsync(user, cancellationToken).AsTask();
}

public sealed class AuditRepository : IAuditRepository
{
    private readonly IntelliSchedDbContext _db;
    public AuditRepository(IntelliSchedDbContext db) => _db = db;

    public Task AddAsync(AuditEvent auditEvent, CancellationToken cancellationToken = default)
        => _db.AuditEvents.AddAsync(auditEvent, cancellationToken).AsTask();

    public async Task<IReadOnlyList<AuditEvent>> GetRecentAsync(int limit = 100, CancellationToken cancellationToken = default)
        => await _db.AuditEvents.OrderByDescending(a => a.OccurredAtUtc).Take(limit).ToListAsync(cancellationToken);
}
