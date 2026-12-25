using IntelliSched.Domain.Exceptions;

namespace IntelliSched.Domain.Entities;

public sealed class User : AuditableEntity
{
    private User() { }

    public User(string username, string email, string passwordHash, Guid roleId)
    {
        if (string.IsNullOrWhiteSpace(username))
            throw new DomainValidationException("INVALID_USERNAME", "Username cannot be empty.");
        if (string.IsNullOrWhiteSpace(email) || !email.Contains('@'))
            throw new DomainValidationException("INVALID_EMAIL", "Valid email is required.");
        if (string.IsNullOrWhiteSpace(passwordHash))
            throw new DomainValidationException("INVALID_PASSWORD", "Password hash is required.");

        Username = username.Trim();
        Email = email.Trim().ToLowerInvariant();
        PasswordHash = passwordHash;
        RoleId = roleId;
        IsActive = true;
    }

    public string Username { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public string PasswordHash { get; private set; } = string.Empty;
    public Guid RoleId { get; private set; }
    public Role? Role { get; private set; }
    public bool IsActive { get; private set; }
}

public sealed class Role
{
    private Role() { }

    public Role(Guid id, string name, string description)
    {
        Id = id;
        Name = name;
        Description = description;
    }

    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;

    public static readonly Guid AdminId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa1");
    public static readonly Guid OperatorId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa2");
    public static readonly Guid ViewerId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa3");
}

public sealed class AuditEvent
{
    private AuditEvent() { }

    public AuditEvent(string action, string entityType, string entityId, Guid? userId, string? detailsJson, string? correlationId)
    {
        Id = Guid.NewGuid();
        OccurredAtUtc = DateTime.UtcNow;
        Action = action;
        EntityType = entityType;
        EntityId = entityId;
        UserId = userId;
        DetailsJson = detailsJson;
        CorrelationId = correlationId;
    }

    public Guid Id { get; private set; }
    public DateTime OccurredAtUtc { get; private set; }
    public string Action { get; private set; } = string.Empty;
    public string EntityType { get; private set; } = string.Empty;
    public string EntityId { get; private set; } = string.Empty;
    public Guid? UserId { get; private set; }
    public string? DetailsJson { get; private set; }
    public string? CorrelationId { get; private set; }
}
