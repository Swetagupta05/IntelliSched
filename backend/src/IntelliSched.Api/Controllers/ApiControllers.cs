using System.Security.Claims;
using IntelliSched.Api.Middleware;
using IntelliSched.Application.DTOs;
using IntelliSched.Application.Services;
using IntelliSched.Domain.Enums;
using IntelliSched.Domain.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IntelliSched.Api.Controllers;

public abstract class ApiControllerBase : ControllerBase
{
    protected Guid CurrentUserId =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : Guid.Empty;

    protected string? CorrelationId =>
        HttpContext.Items[CorrelationIdMiddleware.HeaderName]?.ToString();
}

[ApiController]
[Route("api/v1/auth")]
public sealed class AuthController : ApiControllerBase
{
    private readonly AuthService _auth;
    public AuthController(AuthService auth) => _auth = auth;

    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthResponse>> Register([FromBody] RegisterRequest request, CancellationToken ct)
        => Ok(await _auth.RegisterAsync(request, ct));

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthResponse>> Login([FromBody] LoginRequest request, CancellationToken ct)
        => Ok(await _auth.LoginAsync(request, ct));
}

[ApiController]
[Route("api/v1/jobs")]
[Authorize]
public sealed class JobsController : ApiControllerBase
{
    private readonly JobService _jobs;
    public JobsController(JobService jobs) => _jobs = jobs;

    [HttpGet]
    public async Task<ActionResult<PagedResult<JobDto>>> Search(
        [FromQuery] string? search,
        [FromQuery] JobStatus? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? sortBy = null,
        [FromQuery] bool descending = true,
        CancellationToken ct = default)
        => Ok(await _jobs.SearchAsync(search, status, Math.Max(1, page), Math.Clamp(pageSize, 1, 100), sortBy, descending, ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<JobDto>> GetById(Guid id, CancellationToken ct)
        => Ok(await _jobs.GetByIdAsync(id, ct));

    [HttpPost]
    [Authorize(Roles = "Admin,Operator")]
    public async Task<ActionResult<JobDto>> Create([FromBody] CreateJobRequest request, CancellationToken ct)
    {
        var created = await _jobs.CreateAsync(request, CurrentUserId, CorrelationId, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Admin,Operator")]
    public async Task<ActionResult<JobDto>> Update(Guid id, [FromBody] UpdateJobRequest request, CancellationToken ct)
        => Ok(await _jobs.UpdateAsync(id, request, CurrentUserId, CorrelationId, ct));

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "Admin,Operator")]
    public async Task<IActionResult> Archive(Guid id, CancellationToken ct)
    {
        await _jobs.ArchiveAsync(id, CurrentUserId, CorrelationId, ct);
        return NoContent();
    }
}

[ApiController]
[Route("api/v1/resources")]
[Authorize]
public sealed class ResourcesController : ApiControllerBase
{
    private readonly ResourceService _resources;
    public ResourcesController(ResourceService resources) => _resources = resources;

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ResourceDto>>> GetAll(CancellationToken ct)
        => Ok(await _resources.GetAllAsync(ct));

    [HttpPost]
    [Authorize(Roles = "Admin,Operator")]
    public async Task<ActionResult<ResourceDto>> Create([FromBody] CreateResourceRequest request, CancellationToken ct)
        => Ok(await _resources.CreateAsync(request, CurrentUserId, CorrelationId, ct));

    [HttpPatch("{id:guid}/maintenance")]
    [Authorize(Roles = "Admin,Operator")]
    public async Task<ActionResult<ResourceDto>> SetMaintenance(Guid id, [FromQuery] bool enabled, CancellationToken ct)
        => Ok(await _resources.SetMaintenanceAsync(id, enabled, CurrentUserId, CorrelationId, ct));
}

[ApiController]
[Route("api/v1/schedules")]
[Authorize]
public sealed class SchedulesController : ApiControllerBase
{
    private readonly ScheduleService _schedules;
    public SchedulesController(ScheduleService schedules) => _schedules = schedules;

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ScheduleDto>>> History(CancellationToken ct)
        => Ok(await _schedules.GetHistoryAsync(ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ScheduleDto>> GetById(Guid id, CancellationToken ct)
        => Ok(await _schedules.GetByIdAsync(id, ct));

    [HttpPost("generate")]
    [Authorize(Roles = "Admin,Operator")]
    public async Task<ActionResult<ScheduleDto>> Generate([FromBody] GenerateScheduleRequest request, CancellationToken ct)
        => Ok(await _schedules.GenerateAsync(request, CurrentUserId, CorrelationId, ct));

    [HttpPost("{id:guid}/publish")]
    [Authorize(Roles = "Admin,Operator")]
    public async Task<ActionResult<ScheduleDto>> Publish(Guid id, CancellationToken ct)
        => Ok(await _schedules.PublishAsync(id, CurrentUserId, CorrelationId, ct));
}

[ApiController]
[Route("api/v1/executions")]
[Authorize]
public sealed class ExecutionsController : ApiControllerBase
{
    private readonly ExecutionService _executions;
    public ExecutionsController(ExecutionService executions) => _executions = executions;

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ExecutionDto>>> GetAll(CancellationToken ct)
        => Ok(await _executions.GetAllAsync(ct));

    [HttpPost("{id:guid}/start")]
    [Authorize(Roles = "Admin,Operator")]
    public async Task<ActionResult<ExecutionDto>> Start(Guid id, CancellationToken ct)
        => Ok(await _executions.StartAsync(id, CurrentUserId, CorrelationId, ct));

    [HttpPost("{id:guid}/complete")]
    [Authorize(Roles = "Admin,Operator")]
    public async Task<ActionResult<ExecutionDto>> Complete(Guid id, CancellationToken ct)
        => Ok(await _executions.CompleteAsync(id, CurrentUserId, CorrelationId, ct));

    [HttpPost("{id:guid}/fail")]
    [Authorize(Roles = "Admin,Operator")]
    public async Task<ActionResult<ExecutionDto>> Fail(Guid id, [FromBody] FailExecutionRequest request, CancellationToken ct)
        => Ok(await _executions.FailAsync(id, request, CurrentUserId, CorrelationId, ct));

    [HttpPost("{id:guid}/retry")]
    [Authorize(Roles = "Admin,Operator")]
    public async Task<ActionResult<ExecutionDto>> Retry(Guid id, CancellationToken ct)
        => Ok(await _executions.RetryAsync(id, CurrentUserId, CorrelationId, ct));

    [HttpPost("{id:guid}/cancel")]
    [Authorize(Roles = "Admin,Operator")]
    public async Task<ActionResult<ExecutionDto>> Cancel(Guid id, CancellationToken ct)
        => Ok(await _executions.CancelAsync(id, CurrentUserId, CorrelationId, ct));
}

[ApiController]
[Route("api/v1/analytics")]
[Authorize]
public sealed class AnalyticsController : ApiControllerBase
{
    private readonly IAnalyticsQueryService _analytics;
    private readonly IAuditService _audit;

    public AnalyticsController(IAnalyticsQueryService analytics, IAuditService audit)
    {
        _analytics = analytics;
        _audit = audit;
    }

    [HttpGet]
    public async Task<ActionResult<SystemAnalyticsSnapshot>> GetSnapshot(CancellationToken ct)
        => Ok(await _analytics.GetSystemAnalyticsAsync(ct));

    [HttpGet("audit")]
    public async Task<IActionResult> GetAudit([FromQuery] int limit = 100, CancellationToken ct = default)
        => Ok(await _audit.GetRecentAsync(Math.Clamp(limit, 1, 500), ct));
}
