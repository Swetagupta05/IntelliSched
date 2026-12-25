namespace IntelliSched.Domain.Exceptions;

public abstract class DomainException : Exception
{
    public string Code { get; }

    protected DomainException(string code, string message) : base(message)
    {
        Code = code;
    }
}

public sealed class InvalidStateTransitionException : DomainException
{
    public InvalidStateTransitionException(string message)
        : base("INVALID_STATE_TRANSITION", message) { }
}

public sealed class DomainValidationException : DomainException
{
    public DomainValidationException(string code, string message)
        : base(code, message) { }
}

public sealed class ConcurrencyConflictException : DomainException
{
    public ConcurrencyConflictException(string message)
        : base("CONCURRENCY_CONFLICT", message) { }
}

public sealed class NotFoundException : DomainException
{
    public NotFoundException(string entityName, object key)
        : base("NOT_FOUND", $"{entityName} with key '{key}' was not found.") { }
}
