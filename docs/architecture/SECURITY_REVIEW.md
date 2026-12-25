# Security Review (`SECURITY_REVIEW.md`)

## Controls Implemented
1. **Authentication & Password Storage**: PBKDF2-HMAC-SHA256 (`100,000` iterations, 16-byte cryptographic random salt, constant-time `CryptographicOperations.FixedTimeEquals`) in `Pbkdf2PasswordHasher`.
2. **Authorization**: JWT Bearer tokens with explicit `Issuer`, `Audience`, `Lifetime`, and `IssuerSigningKey` validation; `[Authorize(Roles = "Admin,Operator")]` on mutating endpoints.
3. **Secret Management**: No production secrets in `appsettings.json` or source control; `.env` is gitignored; configuration reads from environment variables / `.env`.
4. **SQL Injection Prevention**: EF Core parameterized LINQ queries and ADO.NET `SqlCommand` with strongly typed `SqlParameter`s—zero string concatenation in SQL.
5. **Process Execution Safety**: `CppSchedulingEngineClient` sets `UseShellExecute = false`, passes no shell command string, streams JSON via `stdin`, enforces `TimeoutMs` (default 10s) and `MaxOutputBytes` (5 MB).
6. **API Hardening**: Global exception middleware hides internal stack traces in HTTP 500 responses, returns `X-Correlation-Id`, enforces CORS allowlist and FixedWindow rate limiting (120 req/min).

## Remaining Limitations
- JWT signing key rotation and refresh-token revocation list are not yet implemented (documented for future hardening).
- Rate limiting is per-instance in-memory; distributed deployments should back it with Redis.
