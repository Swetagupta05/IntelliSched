# Phase 3 .NET 8 Backend Verification (`PHASE_3_DOTNET_VERIFICATION.md`)

**Status**: **IMPLEMENTED & STATICALLY AUDITED — BLOCKED LOCALLY** (.NET 8 SDK is not installed on this Windows host).

## API Verification Matrix

| Method | Path | Auth / Roles | Success |
|---|---|---|---|
| `POST` | `/api/v1/auth/register` | `AllowAnonymous` | `200 OK` |
| `POST` | `/api/v1/auth/login` | `AllowAnonymous` | `200 OK` |
| `GET` | `/api/v1/jobs` | `Authorize` | `200 OK` |
| `POST` | `/api/v1/jobs` | `Admin,Operator` | `201 Created` |
| `PUT` | `/api/v1/jobs/{id}` | `Admin,Operator` | `200 OK` |
| `DELETE` | `/api/v1/jobs/{id}` | `Admin,Operator` | `204 No Content` |
| `GET` | `/api/v1/resources` | `Authorize` | `200 OK` |
| `POST` | `/api/v1/resources` | `Admin,Operator` | `200 OK` |
| `PATCH` | `/api/v1/resources/{id}/maintenance` | `Admin,Operator` | `200 OK` |
| `GET` | `/api/v1/schedules` | `Authorize` | `200 OK` |
| `POST` | `/api/v1/schedules/generate` | `Admin,Operator` | `200 OK` |
| `POST` | `/api/v1/schedules/{id}/publish` | `Admin,Operator` | `200 OK` |
| `GET` | `/api/v1/executions` | `Authorize` | `200 OK` |
| `POST` | `/api/v1/executions/{id}/start\|complete\|fail\|retry\|cancel` | `Admin,Operator` | `200 OK` |
| `GET` | `/api/v1/analytics` | `Authorize` | `200 OK` |
| `GET` | `/api/v1/analytics/audit` | `Authorize` | `200 OK` |
| `GET` | `/health` | `AllowAnonymous` | `200 OK` |
