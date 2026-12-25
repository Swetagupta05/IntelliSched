using IntelliSched.Domain.Enums;
using IntelliSched.Domain.Exceptions;

namespace IntelliSched.Domain.Entities;

public sealed class Resource : AuditableEntity
{
    private readonly List<ResourceCapability> _capabilities = new();

    private Resource() { }

    public Resource(string name, string? description, long availableFrom, long availableUntil, IEnumerable<string>? capabilities = null)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainValidationException("INVALID_RESOURCE_NAME", "Resource name cannot be empty.");
        if (availableFrom < 0)
            throw new DomainValidationException("INVALID_AVAILABILITY", "AvailableFrom must be >= 0.");
        if (availableUntil > 0 && availableUntil <= availableFrom)
            throw new DomainValidationException("INVALID_AVAILABILITY", "AvailableUntil must be > AvailableFrom.");

        Name = name.Trim();
        Description = description?.Trim();
        AvailableFrom = availableFrom;
        AvailableUntil = availableUntil;
        Status = ResourceStatus.Available;

        if (capabilities is not null)
        {
            foreach (var cap in capabilities.Where(c => !string.IsNullOrWhiteSpace(c)).Select(c => c.Trim().ToLowerInvariant()).Distinct())
            {
                _capabilities.Add(new ResourceCapability(Id, cap));
            }
        }
    }

    public string Name { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public long AvailableFrom { get; private set; }
    public long AvailableUntil { get; private set; }
    public ResourceStatus Status { get; private set; }
    public IReadOnlyCollection<ResourceCapability> Capabilities => _capabilities.AsReadOnly();

    public bool IsEligibleFor(IEnumerable<string> requiredCapabilities)
    {
        if (Status != ResourceStatus.Available)
            return false;
        var owned = _capabilities.Select(c => c.CapabilityName).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return requiredCapabilities.All(req => owned.Contains(req));
    }

    public void SetMaintenance(bool inMaintenance)
    {
        if (Status == ResourceStatus.Decommissioned)
            throw new InvalidStateTransitionException("Cannot change maintenance status of a decommissioned resource.");
        Status = inMaintenance ? ResourceStatus.Maintenance : ResourceStatus.Available;
        Touch();
    }

    public void UpdateCapabilities(IEnumerable<string> capabilities)
    {
        _capabilities.Clear();
        foreach (var cap in capabilities.Where(c => !string.IsNullOrWhiteSpace(c)).Select(c => c.Trim().ToLowerInvariant()).Distinct())
        {
            _capabilities.Add(new ResourceCapability(Id, cap));
        }
        Touch();
    }
}

public sealed class ResourceCapability
{
    private ResourceCapability() { }

    public ResourceCapability(Guid resourceId, string capabilityName)
    {
        Id = Guid.NewGuid();
        ResourceId = resourceId;
        CapabilityName = capabilityName;
    }

    public Guid Id { get; private set; }
    public Guid ResourceId { get; private set; }
    public string CapabilityName { get; private set; } = string.Empty;
}

public sealed class ResourceReservation : AuditableEntity
{
    private ResourceReservation() { }

    public ResourceReservation(Guid resourceId, Guid scheduleId, Guid jobId, long startTime, long endTime)
    {
        if (endTime <= startTime)
            throw new DomainValidationException("INVALID_RESERVATION_WINDOW", "Reservation end time must be > start time.");
        ResourceId = resourceId;
        ScheduleId = scheduleId;
        JobId = jobId;
        StartTime = startTime;
        EndTime = endTime;
        IsActive = true;
    }

    public Guid ResourceId { get; private set; }
    public Guid ScheduleId { get; private set; }
    public Guid JobId { get; private set; }
    public long StartTime { get; private set; }
    public long EndTime { get; private set; }
    public bool IsActive { get; private set; }

    public void Release()
    {
        IsActive = false;
        Touch();
    }
}
