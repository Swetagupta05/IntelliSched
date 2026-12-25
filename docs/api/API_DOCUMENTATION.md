# REST API Documentation (`API_DOCUMENTATION.md`)

Base URL: `/api/v1` | Interactive Swagger UI: `/swagger` (Development) | Health Check: `/health`

## Authentication
- `POST /api/v1/auth/register` — Register a new user (`Admin`, `Operator`, `Viewer`). Returns JWT token.
- `POST /api/v1/auth/login` — Authenticate and receive JWT Bearer token.

## Jobs (`[Authorize]`)
- `GET /api/v1/jobs?search=&status=&page=1&pageSize=20&sortBy=&descending=true` — Paginated search & filter.
- `GET /api/v1/jobs/{id}` — Retrieve job details and dependencies.
- `POST /api/v1/jobs` (`Admin,Operator`) — Create job with optional `dependencyIds` and `requiredCapabilities`.
- `PUT /api/v1/jobs/{id}` (`Admin,Operator`) — Update job details (rejected if `Running` or `Completed`).
- `DELETE /api/v1/jobs/{id}` (`Admin,Operator`) — Archive job.

## Resources (`[Authorize]`)
- `GET /api/v1/resources` — List all registered resources and capabilities.
- `POST /api/v1/resources` (`Admin,Operator`) — Register a resource.
- `PATCH /api/v1/resources/{id}/maintenance?enabled=true|false` (`Admin,Operator`) — Toggle maintenance mode.

## Scheduling (`[Authorize]`)
- `GET /api/v1/schedules` — List schedule history.
- `GET /api/v1/schedules/{id}` — Get schedule items and metrics.
- `POST /api/v1/schedules/generate` (`Admin,Operator`) — Invoke C++20 engine (`FCFS`, `SJF`, `PRIORITY`, `ROUND_ROBIN`, `EDF`).
- `POST /api/v1/schedules/{id}/publish` (`Admin,Operator`) — Publish schedule with `Serializable` ADO.NET reservation conflict check.

## Executions (`[Authorize]`)
- `GET /api/v1/executions` — List job executions and attempt counts.
- `POST /api/v1/executions/{id}/start|complete|fail|retry|cancel` (`Admin,Operator`) — Manage execution lifecycle.

## Analytics & Audit (`[Authorize]`)
- `GET /api/v1/analytics` — Real-time job counts, utilization, deadline misses, and algorithm comparison.
- `GET /api/v1/analytics/audit?limit=100` — Recent audit trail events.
