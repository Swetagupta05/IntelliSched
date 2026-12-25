using System.Net;
using System.Text.Json;
using IntelliSched.Domain.Exceptions;

namespace IntelliSched.Api.Middleware;

public sealed class CorrelationIdMiddleware
{
    public const string HeaderName = "X-Correlation-Id";
    private readonly RequestDelegate _next;

    public CorrelationIdMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = context.Request.Headers.TryGetValue(HeaderName, out var existing) && !string.IsNullOrWhiteSpace(existing)
            ? existing.ToString()
            : Guid.NewGuid().ToString("N");

        context.Items[HeaderName] = correlationId;
        context.Response.Headers[HeaderName] = correlationId;
        await _next(context);
    }
}

public sealed class GlobalExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;

    public GlobalExceptionMiddleware(RequestDelegate next, ILogger<GlobalExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            var correlationId = context.Items[CorrelationIdMiddleware.HeaderName]?.ToString();
            _logger.LogError(ex, "Unhandled exception for {Method} {Path} [CorrelationId={CorrelationId}]",
                context.Request.Method, context.Request.Path, correlationId);

            var (statusCode, code, message) = ex switch
            {
                NotFoundException nf => (HttpStatusCode.NotFound, nf.Code, nf.Message),
                ConcurrencyConflictException cc => (HttpStatusCode.Conflict, cc.Code, cc.Message),
                InvalidStateTransitionException ist => (HttpStatusCode.Conflict, ist.Code, ist.Message),
                DomainException de => (HttpStatusCode.BadRequest, de.Code, de.Message),
                _ => (HttpStatusCode.InternalServerError, "INTERNAL_ERROR", "An unexpected error occurred.")
            };

            context.Response.StatusCode = (int)statusCode;
            context.Response.ContentType = "application/json";
            var body = JsonSerializer.Serialize(new
            {
                code,
                message,
                correlationId,
                timestampUtc = DateTime.UtcNow
            });
            await context.Response.WriteAsync(body);
        }
    }
}
